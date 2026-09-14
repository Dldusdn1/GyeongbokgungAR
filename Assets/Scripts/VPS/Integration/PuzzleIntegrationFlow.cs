using System.Collections;
using TMPro;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARSubsystems;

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
    DevelopmentMock = 1,
    DevelopmentHomeTerrainTest = 2,
    DevelopmentFieldSeedWgs84 = 3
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

    [Header("Local AR Fallback")]
    [SerializeField, Min(1f)] private float localFallbackDeadlineSeconds = 9f;

    [Header("Existing UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private Button returnToCameraButton;
    [SerializeField] private Button developmentExitButton;
    [SerializeField] private TMP_Text statusText;

    private IntegrationPlaceDefinition selectedPlace;
    private bool encounterActive;
    private bool returningToCamera;
    private EncounterDefinition activeEncounter;
    private bool localFallbackActive;
    private Coroutine localFallbackDeadlineCoroutine;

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
    private bool IsDevelopmentHomeTerrainTest =>
        localizationMode == PuzzleIntegrationLocalizationMode.DevelopmentHomeTerrainTest;
    private bool IsDevelopmentFieldSeedWgs84 =>
        localizationMode == PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84;
    private VpsLocalizationProvider ActiveProvider => IsDevelopmentMock ? developmentMockProvider : vpsProvider;

    public bool SetDevelopmentMockLocalization(bool enabled)
    {
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
        localizationMode = PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84;
        DebugFlow("[FIELD SEED FULL FLOW] Real/Mock toggle ignored; forced DevelopmentFieldSeedWgs84.");
        return !enabled;
#else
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
#endif
    }

    public bool SetDevelopmentFieldSeedWgs84(bool enabled)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (State == PuzzleIntegrationState.VpsScanning || encounterActive) return false;
        VpsLocalizationProvider before = ActiveProvider;
        localizationMode = enabled
            ? PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84
            : PuzzleIntegrationLocalizationMode.Real;
        if (isActiveAndEnabled)
        {
            if (before != null) before.StateChanged -= HandleVpsStateChanged;
            if (ActiveProvider != null) ActiveProvider.StateChanged += HandleVpsStateChanged;
        }
        DebugFlow($"[FIELD SEED FULL FLOW] mode={(enabled ? "DevelopmentFieldSeedWgs84" : "Real")}");
        return true;
#else
        localizationMode = PuzzleIntegrationLocalizationMode.Real;
        return !enabled;
#endif
    }

    private void Awake()
    {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        localizationMode = PuzzleIntegrationLocalizationMode.Real;
#endif
#if DEVELOPMENT_BUILD && GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW
        localizationMode = PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84;
        Debug.Log("[FIELD SEED FULL FLOW] build marker=FULL_FLOW_SEED_V1", this);
        Debug.Log("[FIELD SEED FULL FLOW] forced mode=DevelopmentFieldSeedWgs84", this);
        Debug.Log("[FIELD SEED FULL FLOW] provider=ArCoreVpsLocalizer", this);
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
        StopLocalFallbackDeadline();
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
        string rejectCondition = IsDevelopmentHomeTerrainTest
            ? GetHomeTerrainPrepareRejectCondition()
            : GetPrepareAndStartRejectCondition();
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

        bool scanStarted = IsDevelopmentHomeTerrainTest
            ? BeginHomeTerrainEncounter()
            : BeginVpsScan();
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
        StopLocalFallbackDeadline();
        localFallbackActive = false;
        DebugFlow($"Selected placeId={place.PlaceId}, mode={localizationMode}");
        DestroyRuntimeDevelopmentEncounter();
        activeEncounter = IsDevelopmentHomeTerrainTest || IsDevelopmentFieldSeedWgs84
            ? null
            : CreateActiveEncounter(place);
        if (!IsDevelopmentHomeTerrainTest && !IsDevelopmentFieldSeedWgs84 && activeEncounter == null) return false;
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
            StopLocalFallbackDeadline();
        }

        State = PuzzleIntegrationState.SearchingPlace;
        SetScanButtonVisible(false, false);
        SetStatus($"You left the {place.DisplayName} area.");
    }

    public void RetryVpsScan()
    {
        DebugFlow($"Retry requested, state={State}, selected={selectedPlace?.PlaceId}");
        if (IsDevelopmentHomeTerrainTest)
        {
            BeginHomeTerrainEncounter();
            return;
        }

        if (!IsDevelopmentHomeTerrainTest && selectedPlace != null && activeEncounter == null)
        {
            activeEncounter = CreateActiveEncounter(selectedPlace);
            if (activeEncounter == null) return;
            encounterController.SetEncounter(activeEncounter);
        }
        BeginVpsScan();
    }

    private bool BeginHomeTerrainEncounter()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (selectedPlace == null)
        {
            DebugFlow("[HOME Terrain] Start rejected: selected place is null.");
            return false;
        }

        if (encounterActive || State == PuzzleIntegrationState.EncounterPlaying)
        {
            DebugFlow("[HOME Terrain] Start rejected: an encounter is already active.");
            return false;
        }

        if (State == PuzzleIntegrationState.VpsScanning)
        {
            DebugFlow("[HOME Terrain] Start rejected: Terrain resolve is already in progress.");
            return false;
        }

        State = PuzzleIntegrationState.VpsScanning;
        SetScanButtonVisible(true, false);
        SetStatus("HOME Terrain: Earth Tracking 및 정확도 확인 중");
        DebugFlow(
            $"[HOME Terrain] Begin current-pose Terrain encounter. " +
            $"placeId={selectedPlace.PlaceId}, mode={localizationMode}, " +
            "source=AREarthManager.CameraGeospatialPose");
        ScanStarted?.Invoke();

        if (!TryCreateHomeTerrainEncounter())
        {
            State = PuzzleIntegrationState.Arrived;
            SetScanButtonVisible(true, true);
            SetStatus("HOME Terrain: Earth Tracking/정확도 조건을 충족하지 못했습니다.");
            DebugFlow("[HOME Terrain] Runtime EncounterDefinition creation failed; no Terrain resolve requested.");
            LocalizationFailed?.Invoke();
            return false;
        }

        encounterController.SetEncounter(activeEncounter);
        DebugFlow(
            $"[HOME Terrain] EncounterController.StartEncounter requested. " +
            $"placementMode={activeEncounter.PlacementMode}, " +
            $"anchorType={activeEncounter.GeospatialAnchorType}, " +
            $"lat={activeEncounter.Latitude:F7}, lon={activeEncounter.Longitude:F7}, " +
            $"altitudeAboveSurface={activeEncounter.AltitudeAboveSurface:F2}");
        encounterController.StartEncounter();
        return true;
#else
        return false;
#endif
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
        if (localizationMode == PuzzleIntegrationLocalizationMode.Real &&
            selectedPlace.Encounter.HasLocalFallbackPlacement)
        {
            localFallbackDeadlineCoroutine = StartCoroutine(WaitForLocalFallbackDeadline());
        }
        ActiveProvider.StartLocalization();
        return true;
    }

    private void HandleVpsStateChanged(VpsLocalizationState state)
    {
        DebugFlow($"Localizer state changed: {state}, flow state={State}.");

        if (IsDevelopmentHomeTerrainTest)
        {
            DebugFlow($"[HOME Terrain] Provider state ignored; HOME mode does not start VPS localization. state={state}");
            return;
        }

        switch (state)
        {
            case VpsLocalizationState.Localized:
                StopLocalFallbackDeadline();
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
                if (!encounterActive && TryStartLocalFallback("VPS localization failed"))
                {
                    break;
                }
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

        if (IsDevelopmentHomeTerrainTest)
        {
            if (!TryCreateHomeTerrainEncounter())
            {
                State = PuzzleIntegrationState.Arrived;
                SetScanButtonVisible(true, true);
                SetStatus("HOME Terrain resolve 준비 실패. 상태를 확인하고 다시 시도하세요.");
                LocalizationFailed?.Invoke();
                return;
            }

            encounterController.SetEncounter(activeEncounter);
        }

        if (IsDevelopmentFieldSeedWgs84)
        {
            if (!TryCreateDevelopmentFieldSeedEncounter())
            {
                State = PuzzleIntegrationState.Arrived;
                SetScanButtonVisible(true, true);
                SetStatus("FIELD SEED: runtime EncounterDefinition 생성 실패");
                LocalizationFailed?.Invoke();
                return;
            }

            encounterController.SetEncounter(activeEncounter);
            DebugFlow(
                $"[FIELD SEED FULL FLOW] build marker=FULL_FLOW_SEED_V1, " +
                $"placeId={selectedPlace.PlaceId}, VPS Localized=true, " +
                $"seedLat={activeEncounter.Latitude:F7}, seedLon={activeEncounter.Longitude:F7}, " +
                $"anchorAltitude={activeEncounter.Altitude:F3}, " +
                $"altitudeAboveSurface={activeEncounter.AltitudeAboveSurface:F3}, " +
                $"scale={activeEncounter.ScaleMultiplier}, " +
                $"placementMode={activeEncounter.PlacementMode}, anchorType={activeEncounter.GeospatialAnchorType}");
        }

        encounterController.StartEncounter();
    }

    private bool TryCreateDevelopmentFieldSeedEncounter()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (selectedPlace?.Encounter == null) return false;
        AREarthManager earthManager = FindFirstObjectByType<AREarthManager>();
        if (earthManager == null || earthManager.EarthState != EarthState.Enabled ||
            earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            DebugFlow("[FIELD SEED FULL FLOW] Earth tracking is not ready.");
            return false;
        }

        if (!TryGetDevelopmentSeed(selectedPlace.PlaceId, out double latitude, out double longitude, out float yaw))
        {
            DebugFlow($"[FIELD SEED FULL FLOW] Seed is missing for placeId={selectedPlace.PlaceId}");
            return false;
        }

        GeospatialPose pose = earthManager.CameraGeospatialPose;
        Quaternion seedRotation = Quaternion.Euler(0f, yaw, 0f);
        bool isGeunjeongjeon = selectedPlace.PlaceId == "GEUNJEONGJEON";
        activeEncounter = isGeunjeongjeon
            ? selectedPlace.Encounter.CreateDevelopmentFieldSeedTerrainCopy(
                latitude,
                longitude,
                seedRotation,
                Vector3.one)
            : selectedPlace.Encounter.CreateDevelopmentFieldSeedWgs84Copy(
                latitude,
                longitude,
                pose.Altitude,
                seedRotation);
        return activeEncounter != null;
#else
        return false;
#endif
    }

    private static bool TryGetDevelopmentSeed(string placeId, out double latitude, out double longitude, out float yaw)
    {
        latitude = longitude = 0d;
        yaw = 0f;
        switch (placeId)
        {
            case "GEUNJEONGJEON": latitude = 37.578396d; longitude = 126.976990d; yaw = 62.9f; return true;
            case "SAJEONGJEON": latitude = 37.579002d; longitude = 126.977020d; yaw = 6.7f; return true;
            case "GYEONGHOERU": latitude = 37.579151d; longitude = 126.976074d; yaw = 357.4f; return true;
            default: return false;
        }
    }

    private bool TryCreateHomeTerrainEncounter()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (selectedPlace?.Encounter == null)
        {
            DebugFlow("HOME Terrain runtime copy rejected: selected EncounterDefinition is null.");
            SetStatus("[HOME Terrain] EncounterDefinition을 찾을 수 없습니다.");
            return false;
        }

        AREarthManager earthManager = FindFirstObjectByType<AREarthManager>();
        if (earthManager == null)
        {
            DebugFlow("HOME Terrain runtime copy rejected: AREarthManager is missing.");
            SetStatus("[HOME Terrain] AREarthManager가 없습니다.");
            return false;
        }

        if (earthManager.EarthState != EarthState.Enabled ||
            earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            DebugFlow(
                $"HOME Terrain runtime copy rejected: EarthState={earthManager.EarthState}, " +
                $"EarthTrackingState={earthManager.EarthTrackingState}.");
            SetStatus(
                $"[HOME Terrain] EarthState={earthManager.EarthState}, " +
                $"EarthTrackingState={earthManager.EarthTrackingState}");
            return false;
        }

        GeospatialPose pose = earthManager.CameraGeospatialPose;
        if (double.IsNaN(pose.Latitude) || double.IsNaN(pose.Longitude) ||
            double.IsInfinity(pose.Latitude) || double.IsInfinity(pose.Longitude))
        {
            DebugFlow("HOME Terrain runtime copy rejected: CameraGeospatialPose coordinates are invalid.");
            SetStatus("[HOME Terrain] CameraGeospatialPose 좌표가 유효하지 않습니다.");
            return false;
        }

        activeEncounter = selectedPlace.Encounter.CreateDevelopmentHomeTerrainCopy(pose);
        if (activeEncounter == null)
        {
            DebugFlow("HOME Terrain runtime copy creation returned null.");
            return false;
        }

        DebugFlow(
            $"HOME_TERRAIN_TEST runtime definition created from CameraGeospatialPose. " +
            $"placeId={selectedPlace.PlaceId}, source=AREarthManager.CameraGeospatialPose, " +
            $"latitude={pose.Latitude:F7}, longitude={pose.Longitude:F7}, " +
            $"altitudeAboveSurface=0, eunYaw={pose.EunRotation.eulerAngles.y:F2}, " +
            $"placementMode={activeEncounter.PlacementMode}, anchorType={activeEncounter.GeospatialAnchorType}");
        SetStatus(
            $"[HOME Terrain] 현재 위치 Anchor 요청 준비 완료\n" +
            $"Lat {pose.Latitude:F7}, Lon {pose.Longitude:F7}, " +
            $"Earth {earthManager.EarthState}/{earthManager.EarthTrackingState}");
        return true;
#else
        return false;
#endif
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
        if (IsDevelopmentFieldSeedWgs84)
        {
            DebugFlow($"[FIELD SEED FULL FLOW] content 생성; placeId={selectedPlace.PlaceId}, " +
                $"runtimePlacement={activeEncounter?.PlacementMode}, anchorType={activeEncounter?.GeospatialAnchorType}");
            SetDevelopmentExitVisible(true);
        }
        SetStatus($"{selectedPlace.DisplayName} puzzle started.");
    }

    private void HandleEncounterStartFailed(string reason)
    {
        if (encounterActive || selectedPlace == null)
        {
            return;
        }

        if (!localFallbackActive && TryStartLocalFallback($"Geospatial placement failed: {reason}"))
        {
            return;
        }

        State = PuzzleIntegrationState.Arrived;
        DebugFlow($"Flow state -> {State}; encounter start failed: {reason}");
        SetScanButtonVisible(true, true);
        if (IsDevelopmentHomeTerrainTest)
        {
            SetStatus($"[HOME Terrain] Terrain resolve 실패: {reason}");
            DebugFlow($"[HOME Terrain] Terrain resolve failed; anchor/content cleanup requested. reason={reason}");
        }
        else if (reason.Contains("Camera-relative placement is unavailable"))
        {
            SetStatus("이 장소의 고정 AR 배치 좌표가 아직 설정되지 않았습니다.");
        }
        else
        {
            SetStatus($"Unable to place {selectedPlace.DisplayName}. {reason}");
        }

        LocalizationFailed?.Invoke();
        if (localFallbackActive)
        {
            localFallbackActive = false;
            ClearEncounter("Local AR fallback placement failed");
            ReleaseEncounterDefinition("Local AR fallback placement failed");
            DestroyRuntimeDevelopmentEncounter();
            activeEncounter = selectedPlace.Encounter;
            encounterController.SetEncounter(activeEncounter);
        }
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
        if (IsDevelopmentMock || IsDevelopmentFieldSeedWgs84)
        {
            DebugFlow($"[FIELD SEED FULL FLOW] lifecycle 완료; MarkCompleted skipped. placeId={selectedPlace.PlaceId}");
        }
        else
        {
            progress?.MarkCompleted(selectedPlace.PlaceId);
        }
        ClearEncounter("Lifecycle Completed received");
        ReleaseEncounterDefinition("Lifecycle Completed received");
        encounterActive = false;
        localFallbackActive = false;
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
            DebugFlow("[FIELD SEED FULL FLOW] 지도 복귀; ClearEncounter reason=Lifecycle Completed received");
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

    private string GetHomeTerrainPrepareRejectCondition()
    {
        if (State == PuzzleIntegrationState.VpsScanning) return "flow is already VpsScanning";
        if (State == PuzzleIntegrationState.EncounterPlaying) return "flow is EncounterPlaying";
        if (State == PuzzleIntegrationState.EncounterPaused) return "flow is EncounterPaused";
        if (State == PuzzleIntegrationState.EncounterCompleted) return "flow is EncounterCompleted";
        if (encounterActive) return "encounterActive is true";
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
        if (IsDevelopmentFieldSeedWgs84)
        {
            DebugFlow($"[FIELD SEED FULL FLOW] ClearEncounter reason={reason}");
        }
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
        localFallbackActive = false;
        StopLocalFallbackDeadline();
        returningToCamera = false;
        State = PuzzleIntegrationState.SearchingPlace;
        SetScanButtonVisible(false, false);
        SetDevelopmentExitVisible(false);
        developmentMockProvider?.CancelAndReset(reason);
        if (IsDevelopmentFieldSeedWgs84)
        {
            ActiveProvider?.ResetToIdle();
        }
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
        bool fieldSeed = localizationMode == PuzzleIntegrationLocalizationMode.DevelopmentFieldSeedWgs84;
        developmentExitButton.gameObject.SetActive(visible && (IsDevelopmentMock || fieldSeed));
        developmentExitButton.interactable = visible && (IsDevelopmentMock || fieldSeed);
#else
        developmentExitButton.gameObject.SetActive(false);
#endif
    }

    public void EndDevelopmentTest()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!IsDevelopmentMock && !IsDevelopmentFieldSeedWgs84)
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

    private bool TryStartLocalFallback(string reason)
    {
        if (localFallbackActive || localizationMode != PuzzleIntegrationLocalizationMode.Real ||
            selectedPlace?.Encounter == null || encounterController == null ||
            !selectedPlace.Encounter.HasLocalFallbackPlacement)
        {
            return false;
        }

        StopLocalFallbackDeadline();
        EncounterDefinition fallbackEncounter = selectedPlace.Encounter.CreateLocalFallbackCopy();
        if (fallbackEncounter == null)
        {
            return false;
        }

        DebugFlow($"Starting Local AR fallback. placeId={selectedPlace.PlaceId}, reason={reason}");
        vpsProvider?.ResetToIdle();
        ClearEncounter("Switching from VPS/geospatial placement to Local AR fallback");
        ReleaseEncounterDefinition("Switching to Local AR fallback");
        DestroyRuntimeDevelopmentEncounter();

        activeEncounter = fallbackEncounter;
        localFallbackActive = true;
        State = PuzzleIntegrationState.VpsScanning;
        SetScanButtonVisible(true, false);
        encounterController.SetEncounter(activeEncounter);
        encounterController.StartEncounter();
        return true;
    }

    private IEnumerator WaitForLocalFallbackDeadline()
    {
        yield return new WaitForSecondsRealtime(localFallbackDeadlineSeconds);
        localFallbackDeadlineCoroutine = null;

        if (State == PuzzleIntegrationState.VpsScanning && !encounterActive && !localFallbackActive)
        {
            TryStartLocalFallback(
                $"VPS/geospatial hard deadline reached ({localFallbackDeadlineSeconds:F1}s)");
        }
    }

    private void StopLocalFallbackDeadline()
    {
        if (localFallbackDeadlineCoroutine == null) return;
        StopCoroutine(localFallbackDeadlineCoroutine);
        localFallbackDeadlineCoroutine = null;
    }

    private void OnDestroy()
    {
        StopLocalFallbackDeadline();
        DestroyRuntimeDevelopmentEncounter();
        if (scanButton != null)
        {
            scanButton.onClick.RemoveListener(RetryVpsScan);
        }
    }
}
