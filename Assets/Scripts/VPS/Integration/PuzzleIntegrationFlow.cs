using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public enum PuzzleIntegrationState
{
    SearchingPlace,
    Arrived,
    VpsScanning,
    EncounterPlaying,
    EncounterPaused,
    EncounterCompleted
}

public enum PuzzleIntegrationExecutionMode
{
    SeparateVpsScene = 0,
    EmbeddedInTestArUi = 1
}

public enum PuzzleIntegrationLocalizationMode
{
    Real = 0,
    DevelopmentMock = 1
}

public sealed class PuzzleIntegrationFlow : MonoBehaviour
{
    [Header("Execution")]
    [SerializeField] private PuzzleIntegrationExecutionMode executionMode =
        PuzzleIntegrationExecutionMode.SeparateVpsScene;

    [Header("Data")]
    [SerializeField] private PlaceCatalog catalog;

    [Header("Runtime Services")]
    [SerializeField] private PlaceCatalogLocationSelector locationSelector;
    [SerializeField] private VpsLocalizationProvider vpsProvider;
    [SerializeField] private DevelopmentMockVpsLocalizer developmentMockProvider;
    [SerializeField] private PuzzleIntegrationLocalizationMode localizationMode =
        PuzzleIntegrationLocalizationMode.Real;
    [SerializeField] private EncounterController encounterController;
    [SerializeField] private PuzzleIntegrationProgress progress;
    [SerializeField] private Transform puzzleRoot;

    [Header("Existing UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private Button returnToCameraButton;
    [SerializeField] private Button developmentExitButton;
    [SerializeField] private TMP_Text statusText;

    private IntegrationPlaceDefinition selectedPlace;
    private bool encounterActive;
    private bool returningToCamera;
    private EncounterDefinition activeEncounter;

    public event System.Action ScanStarted;
    public event System.Action LocalizationFailed;
    public event System.Action ReturnRequested;
    public event System.Action EncounterFlowCompleted;

    public PuzzleIntegrationState State { get; private set; } =
        PuzzleIntegrationState.SearchingPlace;

    // Development calibration reads the already-loaded catalog only. It does not
    // modify selection, progress, or the normal encounter flow.
    public PlaceCatalog Catalog => catalog;
    public PuzzleIntegrationLocalizationMode LocalizationMode => localizationMode;
    private bool IsDevelopmentMock => localizationMode == PuzzleIntegrationLocalizationMode.DevelopmentMock;
    private VpsLocalizationProvider ActiveProvider => IsDevelopmentMock ? developmentMockProvider : vpsProvider;

    public bool SetDevelopmentMockLocalization(bool enabled)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (State == PuzzleIntegrationState.VpsScanning || encounterActive) return false;
        VpsLocalizationProvider before = ActiveProvider;
        localizationMode = enabled ? PuzzleIntegrationLocalizationMode.DevelopmentMock : PuzzleIntegrationLocalizationMode.Real;
        if (enabled && developmentMockProvider == null) { localizationMode = PuzzleIntegrationLocalizationMode.Real; return false; }
        if (isActiveAndEnabled)
        {
            if (before != null) before.StateChanged -= HandleVpsStateChanged;
            if (ActiveProvider != null) ActiveProvider.StateChanged += HandleVpsStateChanged;
        }
        return true;
#else
        localizationMode = PuzzleIntegrationLocalizationMode.Real;
        Debug.LogWarning("[Puzzle Integration] Development Mock is unavailable in release builds.", this);
        return !enabled;
#endif
    }

    private void Awake()
    {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        localizationMode = PuzzleIntegrationLocalizationMode.Real;
#endif
        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(false);
            if (executionMode == PuzzleIntegrationExecutionMode.SeparateVpsScene)
            {
                scanButton.onClick.AddListener(RetryVpsScan);
            }
        }

        if (returnToCameraButton != null)
        {
            returnToCameraButton.gameObject.SetActive(true);
            returnToCameraButton.interactable = true;
        }
        SetDevelopmentExitVisible(false);

        SetStatus("VPS scan 준비 중입니다.");
    }

    private void OnEnable()
    {
        if (locationSelector != null)
        {
            locationSelector.PlaceEntered += HandlePlaceEntered;
            locationSelector.PlaceExited += HandlePlaceExited;
        }

        if (ActiveProvider != null) ActiveProvider.StateChanged += HandleVpsStateChanged;

        if (encounterController != null)
        {
            encounterController.EncounterCompleted += HandleEncounterCompleted;
            encounterController.EncounterStarted += HandleEncounterStarted;
            encounterController.EncounterStartFailed += HandleEncounterStartFailed;
        }
    }

    private void OnDisable()
    {
        if (locationSelector != null)
        {
            locationSelector.PlaceEntered -= HandlePlaceEntered;
            locationSelector.PlaceExited -= HandlePlaceExited;
        }

        if (vpsProvider != null) vpsProvider.StateChanged -= HandleVpsStateChanged;
        if (developmentMockProvider != null) developmentMockProvider.StateChanged -= HandleVpsStateChanged;

        if (encounterController != null)
        {
            encounterController.EncounterCompleted -= HandleEncounterCompleted;
            encounterController.EncounterStarted -= HandleEncounterStarted;
            encounterController.EncounterStartFailed -= HandleEncounterStartFailed;
        }
    }

    private void HandlePlaceEntered(IntegrationPlaceDefinition place)
    {
        PreparePlace(place);
    }

    /// <summary>
    /// Prepares an existing catalog place for VPS scanning without spawning its
    /// encounter. This is the explicit entry point used by compass navigation.
    /// </summary>
    public bool PreparePlace(string placeId)
    {
        if (catalog?.Places == null || string.IsNullOrWhiteSpace(placeId))
        {
            return false;
        }

        foreach (IntegrationPlaceDefinition place in catalog.Places)
        {
            if (place != null && place.PlaceId == placeId)
            {
                return PreparePlace(place);
            }
        }

        Debug.LogWarning($"[Puzzle Integration] Unknown place id: {placeId}", this);
        return false;
    }

    /// <summary>
    /// Compass-navigation entry point. It prepares the selected catalog place,
    /// then starts the same VPS scan path used by the retry button.
    /// </summary>
    public bool PrepareAndStartVpsScan(string placeId)
    {
        string rejectCondition = GetPrepareAndStartRejectCondition();
        if (rejectCondition != null)
        {
            LogScanRejected(placeId, rejectCondition);
            return false;
        }

        returningToCamera = false;
        SetReturnButtonVisible(true, true);

        bool prepared = PreparePlace(placeId);
        DebugFlow(
            $"PreparePlace placeId={placeId}, result={prepared}, " +
            $"state={State}, encounter={selectedPlace?.Encounter?.SiteId}"
        );
        if (!prepared)
        {
            SetStatus("Unable to prepare the selected place for VPS scanning.");
            return false;
        }

        bool scanStarted = BeginVpsScan();
        DebugFlow($"Automatic VPS scan request result={scanStarted}, state={State}");
        return scanStarted;
    }

    private bool PreparePlace(IntegrationPlaceDefinition place)
    {
        if (place == null || place.Encounter == null || encounterActive)
        {
            LogScanRejected(place?.PlaceId, place == null
                ? "place definition is null"
                : place.Encounter == null
                    ? "place encounter definition is null"
                    : "encounterActive is true");
            return false;
        }

        if (progress != null && progress.IsCompleted(place.PlaceId))
        {
            LogScanRejected(place.PlaceId, "place progress is already completed");
            return false;
        }

        selectedPlace = place;
        DebugFlow($"Selected placeId={place.PlaceId}, mock={IsDevelopmentMock}");
        DestroyRuntimeDevelopmentEncounter();
        activeEncounter = CreateActiveEncounter(place);
        if (activeEncounter == null) return false;
        encounterController.SetEncounter(activeEncounter);
        State = PuzzleIntegrationState.Arrived;
        DebugFlow($"Flow state -> {State}");

        DebugFlow(
            $"PreparePlace result=true, encounter={place.Encounter.SiteId}, state={State}"
        );
        SetStatus($"Arrived at {place.DisplayName}. Scan the surrounding area.");
        SetScanButtonVisible(true, true);
        return true;
    }

    private void HandlePlaceExited(IntegrationPlaceDefinition place)
    {
        if (encounterActive)
        {
            return;
        }

        if (selectedPlace == place)
        {
            selectedPlace = null;
        }

        State = PuzzleIntegrationState.SearchingPlace;
        SetScanButtonVisible(false, false);
        SetStatus($"You left the {place.DisplayName} area.");
    }

    public void RetryVpsScan()
    {
        DebugFlow($"Retry requested, state={State}, selected={selectedPlace?.PlaceId}");
        if (selectedPlace != null && activeEncounter == null)
        {
            activeEncounter = CreateActiveEncounter(selectedPlace);
            if (activeEncounter == null) return;
            encounterController.SetEncounter(activeEncounter);
        }
        BeginVpsScan();
    }

    private bool BeginVpsScan()
    {
        string rejectCondition = GetScanStartRejectCondition();
        if (rejectCondition != null)
        {
            LogScanRejected(selectedPlace?.PlaceId, rejectCondition);
            return false;
        }

        State = PuzzleIntegrationState.VpsScanning;
        DebugFlow($"Flow state -> {State}");
        SetScanButtonVisible(true, false);
        SetStatus("VPS 위치 확인 중");
        DebugFlow(
            $"BeginVpsScan called. provider={ActiveProvider.GetType().Name}, " +
            $"state={State}, selected={selectedPlace.PlaceId}"
        );
        DebugFlow("Localizer start requested.");
        ScanStarted?.Invoke();
        ActiveProvider.StartLocalization();
        return true;
    }

    private void HandleVpsStateChanged(VpsLocalizationState state)
    {
        DebugFlow($"Localizer state changed: {state}, flow state={State}.");

        switch (state)
        {
            case VpsLocalizationState.Localized:
                DebugFlow($"Localized, selected={selectedPlace?.PlaceId}");
                HandleLocalized();
                if (IsDevelopmentMock)
                {
                    // The mock signal is one-shot. Encounter placement has already
                    // received it, so leave the provider reusable immediately.
                    developmentMockProvider?.CancelAndReset("Mock localization signal consumed.");
                }
                break;

            case VpsLocalizationState.Failed:
                DebugFlow(
                    $"Localization failed: VPS localization failed. Please scan again. " +
                    $"selected={selectedPlace?.PlaceId}"
                );
                if (!encounterActive)
                {
                    State = PuzzleIntegrationState.Arrived;
                    SetStatus("VPS localization failed. Please scan again.");
                    SetScanButtonVisible(true, true);
                    if (IsDevelopmentMock)
                    {
                        DebugFlow("Development Mock failed; clearing the unsaved runtime EncounterDefinition copy.");
                        ClearEncounter("Development Mock localization failed");
                        ReleaseEncounterDefinition("Development Mock localization failed");
                        DestroyRuntimeDevelopmentEncounter();
                        developmentMockProvider?.CancelAndReset("Localization failed.");
                    }
                    LocalizationFailed?.Invoke();
                }
                break;

            case VpsLocalizationState.TrackingLost:
                if (encounterActive)
                {
                    State = PuzzleIntegrationState.EncounterPaused;
                    SetStatus("Tracking is temporarily unavailable. The puzzle is preserved.");
                }
                break;
        }
    }

    private void HandleLocalized()
    {
        if (encounterActive)
        {
            State = PuzzleIntegrationState.EncounterPlaying;
            SetStatus($"Continue the {selectedPlace?.DisplayName} puzzle.");
            return;
        }

        if (selectedPlace == null ||
            encounterController == null ||
            (progress != null && progress.IsCompleted(selectedPlace.PlaceId)))
        {
            return;
        }

        if (puzzleRoot != null && puzzleRoot.childCount > 0)
        {
            DebugFlow("ClearEncounter requested before starting a new localized encounter; stale puzzle content was found.");
            ClearEncounter("Stale puzzle content before localized encounter start");
        }

        encounterController.StartEncounter();
    }

    /// <summary>
    /// Cancels the current VPS attempt and returns to the camera/navigation scene
    /// without completing an encounter or altering progress.
    /// </summary>
    public void ReturnToCameraScreen()
    {
        if (returningToCamera)
        {
            return;
        }

        returningToCamera = true;
        DebugFlow($"Development test exit requested. mock={IsDevelopmentMock}, state={State}");
        DebugFlow($"Return requested, state={State}, selected={selectedPlace?.PlaceId}");

        if (returnToCameraButton != null)
        {
            returnToCameraButton.interactable = false;
        }

        if (scanButton != null)
        {
            scanButton.interactable = false;
            scanButton.gameObject.SetActive(false);
        }

        ResetToIdle("ReturnToCameraScreen");
        ExplorationSession session = FindFirstObjectByType<ExplorationSession>();
        if (session != null)
        {
            // This only clears the transient destination; it does not write
            // PuzzleIntegrationProgress or invoke any completion lifecycle.
            session.CompleteSelectedPlace(session.SelectedPlaceId);
        }

        if (executionMode == PuzzleIntegrationExecutionMode.EmbeddedInTestArUi)
        {
            SetDevelopmentExitVisible(false);
            ReturnRequested?.Invoke();
            return;
        }

        SceneManager.LoadScene("Test_AR_UI", LoadSceneMode.Single);
    }

    private void HandleEncounterStarted()
    {
        if (selectedPlace == null)
        {
            return;
        }

        encounterActive = true;
        State = PuzzleIntegrationState.EncounterPlaying;
        DebugFlow($"Flow state -> {State}; Encounter prefab is active.");
        SetScanButtonVisible(false, false);
        SetReturnButtonVisible(false, false);
        SetDevelopmentExitVisible(IsDevelopmentMock);
        SetStatus($"{selectedPlace.DisplayName} puzzle started.");
    }

    private void HandleEncounterStartFailed(string reason)
    {
        if (encounterActive || selectedPlace == null)
        {
            return;
        }

        State = PuzzleIntegrationState.Arrived;
        DebugFlow($"Flow state -> {State}; encounter start failed: {reason}");
        SetScanButtonVisible(true, true);
        if (reason.Contains("Camera-relative placement is unavailable"))
        {
            SetStatus("이 장소의 고정 AR 배치 좌표가 아직 설정되지 않았습니다.");
        }
        else
        {
            SetStatus($"Unable to place {selectedPlace.DisplayName}. {reason}");
        }

        LocalizationFailed?.Invoke();
        DestroyRuntimeDevelopmentEncounter();
    }

    private void HandleEncounterCompleted(EncounterDefinition completedEncounter)
    {
        if (!encounterActive || selectedPlace == null ||
            completedEncounter != activeEncounter)
        {
            DebugFlow(
                $"Lifecycle Completed ignored. encounterActive={encounterActive}, " +
                $"selected={selectedPlace?.PlaceId}, activeEncounter={activeEncounter?.SiteId}, " +
                $"completedEncounter={completedEncounter?.SiteId}");
            return;
        }

        State = PuzzleIntegrationState.EncounterCompleted;
        DebugFlow($"Flow state -> {State}; lifecycle Completed received.");
        if (IsDevelopmentMock)
        {
            DebugFlow($"Development Mock completed {selectedPlace.PlaceId}; MarkCompleted skipped.");
        }
        else
        {
            progress?.MarkCompleted(selectedPlace.PlaceId);
        }
        ClearEncounter("Lifecycle Completed received");
        ReleaseEncounterDefinition("Lifecycle Completed received");
        encounterActive = false;
        locationSelector?.ReleaseCurrentPlace();

        IntegrationPlaceDefinition completedPlace = selectedPlace;
        selectedPlace = null;
        DestroyRuntimeDevelopmentEncounter();
        SetScanButtonVisible(false, false);
        SetDevelopmentExitVisible(false);

        IntegrationPlaceDefinition nextPlace = catalog?.FindNextAfter(completedPlace.PlaceId);

        if (nextPlace == null)
        {
            SetStatus($"{completedPlace.DisplayName} completed.");
        }
        else if (!nextPlace.LocationEnabled)
        {
            SetStatus(
                $"{completedPlace.DisplayName} completed. Next: {nextPlace.DisplayName} " +
                "(location configuration pending)."
            );
        }
        else
        {
            SetStatus($"{completedPlace.DisplayName} completed. Next: {nextPlace.DisplayName}.");
        }

        if (executionMode == PuzzleIntegrationExecutionMode.EmbeddedInTestArUi)
        {
            // Subscribers synchronously restore the Test_AR_UI. Reset only after
            // that handoff so the next destination starts from a clean state.
            EncounterFlowCompleted?.Invoke();
            ResetToIdle("Embedded encounter completed and UI return finished");
        }
        else if (IsDevelopmentMock)
        {
            // Preserve SeparateVpsScene's existing EncounterCompleted state and
            // scene-load path while releasing the mock provider for later use.
            developmentMockProvider?.CancelAndReset("Separate scene encounter completed.");
        }
    }

    private string GetScanStartRejectCondition()
    {
        if (State == PuzzleIntegrationState.VpsScanning) return "flow is already VpsScanning";
        if (State == PuzzleIntegrationState.EncounterPlaying) return "flow is EncounterPlaying";
        if (State == PuzzleIntegrationState.EncounterPaused) return "flow is EncounterPaused";
        if (State == PuzzleIntegrationState.EncounterCompleted) return "flow is EncounterCompleted";
        if (selectedPlace == null) return "selectedPlace is null";
        if (ActiveProvider == null) return "ActiveProvider is null";
        if (encounterActive) return "encounterActive is true";
        if (ActiveProvider.IsLocalized) return "ActiveProvider.IsLocalized is true";
        if (State != PuzzleIntegrationState.Arrived) return "flow is not Arrived";
        return null;
    }

    private string GetPrepareAndStartRejectCondition()
    {
        if (State == PuzzleIntegrationState.VpsScanning) return "flow is already VpsScanning";
        if (State == PuzzleIntegrationState.EncounterPlaying) return "flow is EncounterPlaying";
        if (State == PuzzleIntegrationState.EncounterPaused) return "flow is EncounterPaused";
        if (State == PuzzleIntegrationState.EncounterCompleted) return "flow is EncounterCompleted";
        if (ActiveProvider == null) return "ActiveProvider is null";
        if (encounterActive) return "encounterActive is true";
        if (ActiveProvider.IsLocalized) return "ActiveProvider.IsLocalized is true";
        return null;
    }

    private void LogScanRejected(string placeId, string condition)
    {
        DebugFlow(
            $"VPS scan rejected. Flow State={State}, provider State={ActiveProvider?.State.ToString() ?? "null"}, " +
            $"encounterActive={encounterActive}, placeId={placeId ?? "null"}, " +
            $"runtime copy={(activeEncounter != null && activeEncounter != selectedPlace?.Encounter)}, " +
            $"condition={condition}");
    }

    private void ClearEncounter(string reason)
    {
        DebugFlow($"ClearEncounter requested. reason={reason}");
        encounterController?.ClearEncounter();
    }

    private void ReleaseEncounterDefinition(string reason)
    {
        DebugFlow($"EncounterDefinition reference cleared. reason={reason}");
        encounterController?.SetEncounter(null);
    }

    /// <summary>Clears one embedded/development run so another place can start cleanly.</summary>
    private void ResetToIdle(string reason)
    {
        ClearEncounter(reason);
        ReleaseEncounterDefinition(reason);
        DestroyRuntimeDevelopmentEncounter();
        selectedPlace = null;
        encounterActive = false;
        returningToCamera = false;
        State = PuzzleIntegrationState.SearchingPlace;
        SetScanButtonVisible(false, false);
        SetDevelopmentExitVisible(false);
        developmentMockProvider?.CancelAndReset(reason);
        DebugFlow(
            $"Flow reset to idle. reason={reason}, provider State={ActiveProvider?.State.ToString() ?? "null"}, " +
            "selectedPlace=null, activeEncounter=null, encounterActive=false");
    }

    private void SetScanButtonVisible(bool visible, bool interactable)
    {
        if (scanButton == null)
        {
            return;
        }

        scanButton.gameObject.SetActive(visible);
        scanButton.interactable = interactable;
    }

    private void SetReturnButtonVisible(bool visible, bool interactable)
    {
        if (returnToCameraButton == null)
        {
            return;
        }

        returnToCameraButton.gameObject.SetActive(visible);
        returnToCameraButton.interactable = interactable;
    }

    private void SetDevelopmentExitVisible(bool visible)
    {
        if (developmentExitButton == null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        developmentExitButton.gameObject.SetActive(visible && IsDevelopmentMock);
        developmentExitButton.interactable = visible && IsDevelopmentMock;
#else
        developmentExitButton.gameObject.SetActive(false);
#endif
    }

    public void EndDevelopmentTest()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!IsDevelopmentMock)
        {
            DebugFlow("Development test exit ignored because localization mode is Real.");
            return;
        }
        ReturnToCameraScreen();
#endif
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void DebugFlow(string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[Puzzle Integration] {message}", this);
#endif
    }

    private void DestroyRuntimeDevelopmentEncounter()
    {
        if (activeEncounter != null && activeEncounter != selectedPlace?.Encounter)
        {
            Destroy(activeEncounter);
        }
        activeEncounter = null;
    }

    private EncounterDefinition CreateActiveEncounter(IntegrationPlaceDefinition place) =>
        IsDevelopmentMock ? place.Encounter.CreateDevelopmentCameraRelativeCopy() : place.Encounter;

    private void OnDestroy()
    {
        DestroyRuntimeDevelopmentEncounter();
        if (scanButton != null)
        {
            scanButton.onClick.RemoveListener(RetryVpsScan);
        }
    }
}
