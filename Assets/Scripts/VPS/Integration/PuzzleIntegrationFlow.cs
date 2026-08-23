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
    [SerializeField] private EncounterController encounterController;
    [SerializeField] private PuzzleIntegrationProgress progress;
    [SerializeField] private Transform puzzleRoot;

    [Header("Existing UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private Button returnToCameraButton;
    [SerializeField] private TMP_Text statusText;

    private IntegrationPlaceDefinition selectedPlace;
    private bool encounterActive;
    private bool returningToCamera;

    public event System.Action ScanStarted;
    public event System.Action LocalizationFailed;
    public event System.Action ReturnRequested;
    public event System.Action EncounterFlowCompleted;

    public PuzzleIntegrationState State { get; private set; } =
        PuzzleIntegrationState.SearchingPlace;

    // Development calibration reads the already-loaded catalog only. It does not
    // modify selection, progress, or the normal encounter flow.
    public PlaceCatalog Catalog => catalog;

    private void Awake()
    {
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

        SetStatus("VPS scan 준비 중입니다.");
    }

    private void OnEnable()
    {
        if (locationSelector != null)
        {
            locationSelector.PlaceEntered += HandlePlaceEntered;
            locationSelector.PlaceExited += HandlePlaceExited;
        }

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged += HandleVpsStateChanged;
        }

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

        if (vpsProvider != null)
        {
            vpsProvider.StateChanged -= HandleVpsStateChanged;
        }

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
        if (State == PuzzleIntegrationState.VpsScanning ||
            State == PuzzleIntegrationState.EncounterPlaying ||
            State == PuzzleIntegrationState.EncounterPaused ||
            State == PuzzleIntegrationState.EncounterCompleted ||
            encounterActive ||
            vpsProvider == null ||
            vpsProvider.IsLocalized)
        {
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
            return false;
        }

        if (progress != null && progress.IsCompleted(place.PlaceId))
        {
            return false;
        }

        selectedPlace = place;
        encounterController.SetEncounter(place.Encounter);
        State = PuzzleIntegrationState.Arrived;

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
        BeginVpsScan();
    }

    private bool BeginVpsScan()
    {
        if (selectedPlace == null ||
            vpsProvider == null ||
            encounterActive ||
            State != PuzzleIntegrationState.Arrived)
        {
            return false;
        }

        State = PuzzleIntegrationState.VpsScanning;
        SetScanButtonVisible(true, false);
        SetStatus("VPS 위치 확인 중");
        DebugFlow(
            $"BeginVpsScan called. provider={vpsProvider.GetType().Name}, " +
            $"state={State}, selected={selectedPlace.PlaceId}"
        );
        DebugFlow("Localizer start requested.");
        ScanStarted?.Invoke();
        vpsProvider.StartLocalization();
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
            encounterController.ClearEncounter();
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

        // Detach before toggling the provider. ArCoreVpsLocalizer cancels its
        // pending promise and coroutine from OnDisable. Re-enable immediately
        // so an embedded flow can be started again without creating a service.
        if (vpsProvider != null)
        {
            if (vpsProvider.enabled)
            {
                vpsProvider.enabled = false;
                vpsProvider.enabled = true;
            }
        }

        encounterController?.ClearEncounter();
        selectedPlace = null;
        encounterActive = false;
        ExplorationSession session = FindFirstObjectByType<ExplorationSession>();
        if (session != null)
        {
            // This only clears the transient destination; it does not write
            // PuzzleIntegrationProgress or invoke any completion lifecycle.
            session.CompleteSelectedPlace(session.SelectedPlaceId);
        }

        if (executionMode == PuzzleIntegrationExecutionMode.EmbeddedInTestArUi)
        {
            State = PuzzleIntegrationState.SearchingPlace;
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
        SetScanButtonVisible(false, false);
        SetReturnButtonVisible(false, false);
        SetStatus($"{selectedPlace.DisplayName} puzzle started.");
    }

    private void HandleEncounterStartFailed(string reason)
    {
        if (encounterActive || selectedPlace == null)
        {
            return;
        }

        State = PuzzleIntegrationState.Arrived;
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
    }

    private void HandleEncounterCompleted(EncounterDefinition completedEncounter)
    {
        if (!encounterActive || selectedPlace == null ||
            completedEncounter != selectedPlace.Encounter)
        {
            return;
        }

        State = PuzzleIntegrationState.EncounterCompleted;
        progress?.MarkCompleted(selectedPlace.PlaceId);
        encounterController.ClearEncounter();
        encounterActive = false;
        locationSelector?.ReleaseCurrentPlace();

        IntegrationPlaceDefinition completedPlace = selectedPlace;
        selectedPlace = null;
        SetScanButtonVisible(false, false);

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
            EncounterFlowCompleted?.Invoke();
        }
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

    private void OnDestroy()
    {
        if (scanButton != null)
        {
            scanButton.onClick.RemoveListener(RetryVpsScan);
        }
    }
}
