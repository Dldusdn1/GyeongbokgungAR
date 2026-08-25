using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

/// <summary>
/// Development-only, runtime-only calibration for terrain-anchored encounter placement.
/// It deliberately bypasses EncounterController and never calls EncounterLifecycle.Begin.
/// </summary>
public sealed class VpsPuzzleCalibrationController : MonoBehaviour
{
    private enum CalibrationValidationMode
    {
        HomeTerrainTest,
        HomeWgs84TechTest,
        FieldVpsVerified
    }

    private readonly struct CanvasState
    {
        public CanvasState(Canvas canvas, bool enabled)
        {
            Canvas = canvas;
            Enabled = enabled;
        }

        public Canvas Canvas { get; }
        public bool Enabled { get; }
    }

    private const string PuzzleSceneName = "VpsPuzzleIntegration";
    private const float PreviewDistance = 2f;
    private const float PreviewVerticalOffset = -0.25f;

    private static readonly StepPreset[] StepPresets =
    {
        new("Fine", 0.01f, 0.5f),
        new("Normal", 0.05f, 1f),
        new("Coarse", 0.25f, 5f)
    };

    private PuzzleIntegrationFlow flow;
    private VpsLocalizationProvider vpsProvider;
    private AREarthManager earthManager;
    private ARSession arSession;
    private ARCameraManager arCameraManager;
    private ARCameraBackground arCameraBackground;
    private ARCoreExtensions arCoreExtensions;
    private ARAnchorManager anchorManager;
    private Transform puzzleRoot;
    private Camera arCamera;
    private ArCoreVpsLocalizer arCoreVpsLocalizer;
    private IntegrationPlaceDefinition[] places = Array.Empty<IntegrationPlaceDefinition>();
    private int selectedIndex;
    private int stepIndex = 1;
    private GameObject previewContainer;
    private GameObject preview;
    private GameObject calibrationMarker;
    private Material calibrationMarkerMaterial;
    private Vector3 markerWorldPosition;
    private float markerCameraDistance;
    private bool markerVisible;
    private ARGeospatialAnchor verificationAnchor;
    private ResolveAnchorOnTerrainPromise terrainPromise;
    private Coroutine verificationCoroutine;
    private Coroutine seedCheckCoroutine;
    private ResolveAnchorOnTerrainPromise seedCheckPromise;
    private int seedCheckGeneration;
    private Coroutine seedVpsCheckCoroutine;
    private VpsAvailabilityPromise seedVpsCheckPromise;
    private int seedVpsCheckGeneration;
    private int operationGeneration;
    private bool previewVisible = true;
    private bool panelVisible;
    private bool hasUndo;
    private PreviewTransform undoTransform;
    private CalibrationRecord record;

    private Button createButton;
    private TMP_Text createButtonLabel;
    private Button copyButton;
    private Button copyCurrentButton;
    private Button verifyButton;
    private Button seedCheckButton;
    private Button seedVpsCheckButton;
    private Button startVpsButton;
    private TMP_Text startVpsButtonLabel;
    private Button validationModeButton;
    private TMP_Text validationModeButtonLabel;
    private TMP_Text infoText;
    private TMP_Text noticeText;
    private TMP_Text currentJsonOffsetText;
    private GameObject panel;
    private Canvas runtimeCanvas;
    private string lastDevelopmentDiagnostics;
    private bool localizationStartInProgress;
    private int localizationGeneration;
    private Action<VpsLocalizationState> localizationListener;
    private Coroutine localizationReadinessCoroutine;
    private string localizationStatus = "VPS tracking has not been started.";
    private CalibrationValidationMode validationMode = CalibrationValidationMode.FieldVpsVerified;
    private readonly List<CanvasState> suppressedSceneCanvases = new();
    private bool sceneCanvasesSuppressed;
    private bool puzzleRootOriginalActiveSelf;
    private bool puzzleRootStateCaptured;
    private string lastArCoreDiagnostic = "No ARCore VPS diagnostic received.";
    private string lastVpsAvailability = "Unknown";
    private string lastFailureReason = "None";
    private string lastRenderedSummary;
    private float nextUiRefreshTime;
    private bool uiRefreshRequested = true;
    private int previewRendererCount;
    private Bounds previewCombinedBounds;
    private bool hasPreviewCombinedBounds;
    private string previewVisualization = "None";
    private string lastJsonPositionOffset = "None";
    private string lastJsonRotationOffset = "None";
    private PreviewTransform previewBaselineTransform;
    private bool previewBaselineCaptured;
    private bool seedCheckVisibilityLogged;

    private const float UiRefreshIntervalSeconds = 0.25f;
    private const int MaxStatusFieldLength = 120;
    private const int MaxSummaryLength = 1600;
    private const float LocalizationReadinessTimeoutSeconds = 30f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForPuzzleScene()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (SceneManager.GetActiveScene().name != PuzzleSceneName ||
            FindFirstObjectByType<VpsPuzzleCalibrationController>() != null)
        {
            return;
        }

        new GameObject(nameof(VpsPuzzleCalibrationController))
            .AddComponent<VpsPuzzleCalibrationController>();
#endif
    }

    private IEnumerator Start()
    {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        Destroy(gameObject);
        yield break;
#endif
        yield return null;

        flow = FindFirstObjectByType<PuzzleIntegrationFlow>();
        arCoreVpsLocalizer = FindFirstObjectByType<ArCoreVpsLocalizer>();
        vpsProvider = arCoreVpsLocalizer;
        earthManager = FindFirstObjectByType<AREarthManager>();
        arSession = FindFirstObjectByType<ARSession>();
        arCameraManager = FindFirstObjectByType<ARCameraManager>();
        arCameraBackground = FindFirstObjectByType<ARCameraBackground>();
        arCoreExtensions = FindFirstObjectByType<ARCoreExtensions>();
        puzzleRoot = FindTransformNamed("PuzzleRoot");
        if (puzzleRoot != null)
        {
            puzzleRootOriginalActiveSelf = puzzleRoot.gameObject.activeSelf;
            puzzleRootStateCaptured = true;
            puzzleRoot.gameObject.SetActive(true);
        }
        arCamera = Camera.main;
        if (arCamera == null)
        {
            arCamera = FindFirstObjectByType<ARCameraManager>()?.GetComponent<Camera>();
        }

        if (flow?.Catalog?.Places != null)
        {
            var available = new System.Collections.Generic.List<IntegrationPlaceDefinition>();
            foreach (IntegrationPlaceDefinition place in flow.Catalog.Places)
            {
                if (place?.Encounter != null && place.Encounter.ContentPrefab != null)
                {
                    available.Add(place);
                }
            }

            places = available.ToArray();
        }

        Application.logMessageReceived += HandleDevelopmentLog;
        BuildUi();
        Debug.Log("[Calibration DEV] controller started; seedCheckUi=true; buildMarker=SEED_CHECK_V1", this);
        RefreshUi(true);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != PuzzleSceneName)
        {
            Destroy(gameObject);
            return;
        }

        RefreshUi();
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= HandleDevelopmentLog;
        StopLocalizationAndUnsubscribe();
        CancelVerification();
        CancelTerrainSeedCheck();
        CancelSeedVpsCheck();
        RemovePreview();
        RestorePuzzleRoot();
        RestoreSceneCanvases();
        if (runtimeCanvas != null)
        {
            Destroy(runtimeCanvas.gameObject);
            runtimeCanvas = null;
        }
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleDevelopmentLog;
        StopLocalizationAndUnsubscribe();
        CancelTerrainSeedCheck();
        CancelSeedVpsCheck();
        RestoreSceneCanvases();
        RestorePuzzleRoot();
    }

    private void OnEnable()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (runtimeCanvas != null)
        {
            Application.logMessageReceived -= HandleDevelopmentLog;
            Application.logMessageReceived += HandleDevelopmentLog;
            SuppressSceneCanvases(runtimeCanvas);
        }
#endif
    }

    private void HandleDevelopmentLog(string condition, string stackTrace, LogType type)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (condition == null || !condition.Contains("[ARCore VPS]"))
        {
            return;
        }

        if (condition.StartsWith("[Calibration DEV]", StringComparison.Ordinal) ||
            condition.StartsWith("[Calibration]", StringComparison.Ordinal))
        {
            return;
        }

        lastArCoreDiagnostic = LimitStatusField(condition);
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Warning)
        {
            lastFailureReason = lastArCoreDiagnostic;
        }
        if (condition.Contains("VPS availability"))
        {
            lastVpsAvailability = LimitStatusField(condition);
        }
        RequestUiRefresh();
#endif
    }

    private bool IsLocalizedAndAccurate(out GeospatialPose pose, out string reason)
    {
        pose = default;
        if (validationMode == CalibrationValidationMode.FieldVpsVerified &&
            (arCoreVpsLocalizer == null || !arCoreVpsLocalizer.IsLocalized))
        {
            reason = "VPS localization has not succeeded yet.";
            return false;
        }

        if (earthManager == null || earthManager.EarthState != EarthState.Enabled ||
            earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            reason = "VPS/Geospatial tracking is not ready.";
            return false;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            reason = $"Location service is not running ({Input.location.status}).";
            return false;
        }

        pose = earthManager.CameraGeospatialPose;
        if (pose.HorizontalAccuracy > 5d || pose.OrientationYawAccuracy > 10d)
        {
            reason = $"Accuracy threshold not met (H {pose.HorizontalAccuracy:F1}m, Yaw {pose.OrientationYawAccuracy:F1}°).";
            return false;
        }

        reason = null;
        return true;
    }

    private void ToggleValidationMode()
    {
        validationMode = validationMode switch
        {
            CalibrationValidationMode.FieldVpsVerified => CalibrationValidationMode.HomeWgs84TechTest,
            CalibrationValidationMode.HomeWgs84TechTest => CalibrationValidationMode.HomeTerrainTest,
            _ => CalibrationValidationMode.FieldVpsVerified
        };
        record = default;
        SetNotice($"Validation mode: {GetValidationModeName()}.");
        RequestUiRefresh();
    }

    private string GetValidationModeName() => validationMode switch
    {
        CalibrationValidationMode.HomeTerrainTest => "HOME_TERRAIN_TEST / Unverified",
        CalibrationValidationMode.HomeWgs84TechTest => "HOME_WGS84_TECH_TEST / Unverified",
        _ => "FIELD_VPS_VERIFIED / Verified candidate"
    };

    private void StartVpsTracking()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (localizationStartInProgress)
        {
            return;
        }

        if (arCoreVpsLocalizer == null)
        {
            localizationStatus = "ArCoreVpsLocalizer is missing.";
            SetNotice(localizationStatus);
            return;
        }

        localizationGeneration++;
        int generation = localizationGeneration;
        localizationStartInProgress = true;
        localizationStatus = "Waiting for AR Session tracking...";
        arCoreVpsLocalizer.enabled = true;
        if (localizationListener != null)
        {
            arCoreVpsLocalizer.StateChanged -= localizationListener;
            localizationListener = null;
        }
        if (localizationReadinessCoroutine != null)
        {
            StopCoroutine(localizationReadinessCoroutine);
        }
        localizationReadinessCoroutine = StartCoroutine(WaitForArSessionAndStartLocalization(generation));
        SetNotice(localizationStatus);
        RequestUiRefresh();
#endif
    }

    private IEnumerator WaitForArSessionAndStartLocalization(int generation)
    {
        float elapsed = 0f;
        while (elapsed < LocalizationReadinessTimeoutSeconds)
        {
            if (generation != localizationGeneration)
            {
                yield break;
            }

            if (arSession != null && ARSession.state == ARSessionState.SessionTracking)
            {
                if (arCoreExtensions == null || !arCoreExtensions.enabled ||
                    !arCoreExtensions.gameObject.activeInHierarchy)
                {
                    localizationStartInProgress = false;
                    localizationStatus = $"AR Session tracking ready, but ARCoreExtensions is not enabled/active " +
                                         $"(active={arCoreExtensions != null && arCoreExtensions.gameObject.activeInHierarchy}, " +
                                         $"enabled={arCoreExtensions != null && arCoreExtensions.enabled}).";
                    lastFailureReason = localizationStatus;
                    localizationReadinessCoroutine = null;
                    SetNotice(localizationStatus);
                    RequestUiRefresh();
                    yield break;
                }

                if (earthManager == null || !earthManager.enabled || !earthManager.gameObject.activeInHierarchy)
                {
                    localizationStartInProgress = false;
                    localizationStatus = $"AR Session tracking ready, but AREarthManager is not enabled/active " +
                                         $"(active={earthManager != null && earthManager.gameObject.activeInHierarchy}, " +
                                         $"enabled={earthManager != null && earthManager.enabled}).";
                    lastFailureReason = localizationStatus;
                    localizationReadinessCoroutine = null;
                    SetNotice(localizationStatus);
                    RequestUiRefresh();
                    yield break;
                }

                localizationListener = state => HandleVpsStateChanged(generation, state);
                arCoreVpsLocalizer.StateChanged += localizationListener;
                localizationStatus = "AR Session tracking ready. Starting VPS localization...";
                SetNotice(localizationStatus);
                RequestUiRefresh();
                arCoreVpsLocalizer.StartLocalization();
                localizationReadinessCoroutine = null;
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        localizationStartInProgress = false;
        localizationStatus = $"AR Session tracking timeout; localization was not started " +
                             $"(state={ARSession.state}, session={(arSession != null ? arSession.gameObject.activeInHierarchy.ToString() : "Missing")}/" +
                             $"{(arSession != null ? arSession.enabled.ToString() : "Missing")}).";
        lastFailureReason = localizationStatus;
        localizationReadinessCoroutine = null;
        SetNotice(localizationStatus);
        RequestUiRefresh();
    }

    private void HandleVpsStateChanged(int generation, VpsLocalizationState state)
    {
        if (generation != localizationGeneration)
        {
            return;
        }

        if (!localizationStartInProgress && state == VpsLocalizationState.Scanning)
        {
            return;
        }

        switch (state)
        {
            case VpsLocalizationState.Scanning:
                localizationStatus = "VPS / Earth tracking in progress...";
                break;
            case VpsLocalizationState.Localized:
                localizationStartInProgress = false;
                localizationStatus = IsLocalizedAndAccurate(out _, out string localizedReason)
                    ? "Localized. Earth tracking and accuracy conditions are ready."
                    : $"Localized, but verification is waiting: {localizedReason}";
                break;
            case VpsLocalizationState.Failed:
                localizationStartInProgress = false;
                localizationStatus = $"VPS Failed: {lastArCoreDiagnostic}. Retry is available; Preview was kept.";
                break;
        }

        RequestUiRefresh();
    }

    private void StopLocalizationAndUnsubscribe()
    {
        localizationGeneration++;
        localizationStartInProgress = false;
        if (localizationReadinessCoroutine != null)
        {
            StopCoroutine(localizationReadinessCoroutine);
            localizationReadinessCoroutine = null;
        }
        if (arCoreVpsLocalizer == null)
        {
            return;
        }

        if (localizationListener != null)
        {
            arCoreVpsLocalizer.StateChanged -= localizationListener;
            localizationListener = null;
        }
        if (arCoreVpsLocalizer.enabled)
        {
            arCoreVpsLocalizer.enabled = false;
        }
    }

    private void RestorePuzzleRoot()
    {
        if (!puzzleRootStateCaptured || puzzleRoot == null)
        {
            return;
        }

        puzzleRoot.gameObject.SetActive(puzzleRootOriginalActiveSelf);
        puzzleRootStateCaptured = false;
    }

    private bool HasExistingOperationalContent()
    {
        if (puzzleRoot == null)
        {
            return false;
        }

        foreach (Transform child in puzzleRoot)
        {
            if (child.gameObject != previewContainer)
            {
                return true;
            }
        }

        return false;
    }

    private void CreatePreview()
    {
        string createReason = GetCreatePreviewBlockReason();
        if (createReason != null)
        {
            SetNotice($"Preview unavailable: {createReason}");
            return;
        }

        if (HasExistingOperationalContent())
        {
            SetNotice("An operational encounter is present. Clear it before calibration.");
            return;
        }

        if (validationMode != CalibrationValidationMode.HomeTerrainTest)
        {
            CreateWgs84Preview();
            return;
        }

        ClearPreviewAndVerification();
        previewContainer = new GameObject("CalibrationPreviewRoot");
        previewContainer.transform.SetParent(puzzleRoot, false);

        EncounterDefinition encounter = places[selectedIndex].Encounter;
        try
        {
            preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        }
        catch (Exception exception)
        {
            Destroy(previewContainer);
            previewContainer = null;
            preview = null;
            SetNotice($"Preview failed. placeId={places[selectedIndex].PlaceId}, ContentPrefab={encounter.ContentPrefab.name}, error={exception.Message}");
            return;
        }
        preview.SetActive(false);
        DisablePreviewGameplay(preview);

        Transform cameraTransform = arCamera.transform;
        Vector3 horizontalForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
        if (horizontalForward.sqrMagnitude < 0.0001f)
        {
            horizontalForward = Vector3.forward;
        }

        horizontalForward.Normalize();
        preview.transform.localScale = encounter.ContentPrefab.transform.localScale;
        preview.SetActive(true);
        PlacePreviewByRendererBounds(cameraTransform, horizontalForward);
        previewBaselineTransform = new PreviewTransform(preview.transform);
        previewBaselineCaptured = true;
        previewVisible = true;
        hasUndo = false;
        record = default;
        lastJsonPositionOffset = "None";
        lastJsonRotationOffset = "None";
        float cameraDistance = hasPreviewCombinedBounds
            ? Vector3.Distance(cameraTransform.position, previewCombinedBounds.center)
            : Vector3.Distance(cameraTransform.position, preview.transform.position);
        string inactiveParentPath = preview.activeInHierarchy ? "None" : GetFirstInactiveParentPath(preview.transform);
        SetNotice(
            $"Preview created. placeId={places[selectedIndex].PlaceId}, ContentPrefab={encounter.ContentPrefab.name}, " +
            $"worldPosition={preview.transform.position}, activeSelf={preview.activeSelf}, " +
            $"activeInHierarchy={preview.activeInHierarchy}, cameraDistance={cameraDistance:F3}m, " +
            $"localScale={preview.transform.localScale}, worldScale={preview.transform.lossyScale}, " +
            $"firstInactiveParent={inactiveParentPath}, rendererCount={previewRendererCount}, " +
            $"combinedBoundsCenter={(hasPreviewCombinedBounds ? previewCombinedBounds.center.ToString() : "None")}, " +
            $"combinedBoundsSize={(hasPreviewCombinedBounds ? previewCombinedBounds.size.ToString() : "None")}, " +
            $"visualization={previewVisualization}, jsonOffset={lastJsonPositionOffset}.");
    }

    private void CreateWgs84Preview()
    {
        if (!TryGetAnchorManager(out ARAnchorManager manager))
        {
            SetNotice("WGS84 Preview unavailable: ARAnchorManager is missing.");
            return;
        }

        if (earthManager == null || earthManager.EarthState != EarthState.Enabled ||
            earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            SetNotice("WGS84 Preview unavailable: EarthState Enabled/Tracking is required.");
            return;
        }

        if (validationMode == CalibrationValidationMode.FieldVpsVerified &&
            !IsLocalizedAndAccurate(out _, out string localizationReason))
        {
            SetNotice($"FIELD_VPS_VERIFIED Preview unavailable: {localizationReason}");
            return;
        }

        GeospatialPose pose = earthManager.CameraGeospatialPose;
        double latitude = pose.Latitude;
        double longitude = pose.Longitude;
        Quaternion eunRotation = pose.EunRotation;
        if (validationMode == CalibrationValidationMode.FieldVpsVerified)
        {
            if (!TryGetSeedForPlace(places[selectedIndex].PlaceId, out SeedEntry seed))
            {
                SetNotice("FIELD_VPS_VERIFIED: 선택 장소 Seed 좌표가 없습니다.");
                return;
            }

            latitude = seed.latitude;
            longitude = seed.longitude;
            eunRotation = Quaternion.Euler(0f, seed.initialYawDegrees, 0f);
        }

        ClearPreviewAndVerification();
        EncounterDefinition encounter = places[selectedIndex].Encounter;
        verificationAnchor = manager.AddAnchor(latitude, longitude, pose.Altitude, eunRotation);
        if (verificationAnchor == null)
        {
            SetNotice($"WGS84 Anchor 생성 실패. placeId={places[selectedIndex].PlaceId}");
            return;
        }

        previewContainer = new GameObject("CalibrationWgs84PreviewRoot");
        previewContainer.transform.SetParent(verificationAnchor.transform, false);
        try
        {
            preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        }
        catch (Exception exception)
        {
            DestroyAnchor(verificationAnchor);
            verificationAnchor = null;
            Destroy(previewContainer);
            previewContainer = null;
            SetNotice($"WGS84 Preview failed: {exception.Message}");
            return;
        }

        preview.SetActive(false);
        DisablePreviewGameplay(preview);
        preview.transform.localPosition = Vector3.zero;
        preview.transform.localRotation = Quaternion.identity;
        preview.transform.localScale = encounter.ContentPrefab.transform.localScale;
        preview.SetActive(true);
        previewBaselineTransform = new PreviewTransform(preview.transform);
        previewBaselineCaptured = true;
        previewVisible = true;
        hasUndo = false;
        record = default;
        UpdatePreviewRendererDiagnostics();
        lastJsonPositionOffset = "(0,0,0)";
        lastJsonRotationOffset = "(0,0,0)";
        SetNotice(
            $"{GetValidationModeName()} WGS84 Anchor created. placeId={places[selectedIndex].PlaceId}, " +
            $"lat={latitude:F7}, lon={longitude:F7}, altitude={pose.Altitude:F3}, " +
            $"accuracyH={pose.HorizontalAccuracy:F2}, yaw={pose.OrientationYawAccuracy:F2}, anchor=true");
    }

    private void PlacePreviewByRendererBounds(Transform cameraTransform, Vector3 horizontalForward)
    {
        previewRendererCount = 0;
        hasPreviewCombinedBounds = false;
        previewVisualization = "None";

        preview.transform.position = cameraTransform.position + horizontalForward * PreviewDistance +
                                     Vector3.up * PreviewVerticalOffset;
        // Content authored with positive local Z must remain in front of the camera.
        preview.transform.rotation = Quaternion.LookRotation(horizontalForward, Vector3.up);

        Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!hasPreviewCombinedBounds)
            {
                previewCombinedBounds = renderer.bounds;
                hasPreviewCombinedBounds = true;
            }
            else
            {
                previewCombinedBounds.Encapsulate(renderer.bounds);
            }

            previewRendererCount++;
        }

        if (hasPreviewCombinedBounds)
        {
            Vector3 targetCenter = cameraTransform.position + horizontalForward * PreviewDistance +
                                   Vector3.up * PreviewVerticalOffset;
            preview.transform.position += targetCenter - previewCombinedBounds.center;
            previewCombinedBounds.center += targetCenter - previewCombinedBounds.center;
            previewVisualization = "Actual Content";
            return;
        }

        previewVisualization = "Calibration Marker";
        CreateCalibrationMarker();
    }

    private void CreateCalibrationMarker()
    {
        if (calibrationMarker != null || preview == null)
        {
            return;
        }

        calibrationMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        calibrationMarker.name = "GYEONGHOERU Preview Root";
        calibrationMarker.transform.SetParent(preview.transform, false);
        Vector3 markerPosition = preview.transform.position;
        if (arCamera != null)
        {
            Vector3 horizontalForward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up);
            if (horizontalForward.sqrMagnitude < 0.0001f)
            {
                horizontalForward = arCamera.transform.forward;
            }

            horizontalForward.Normalize();
            markerPosition = arCamera.transform.position + horizontalForward * PreviewDistance;
        }

        calibrationMarker.transform.position = markerPosition;
        calibrationMarker.transform.localRotation = Quaternion.identity;
        calibrationMarker.transform.localScale = Vector3.one * 0.4f;
        Renderer markerRenderer = calibrationMarker.GetComponent<Renderer>();
        if (markerRenderer != null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            if (unlitShader != null)
            {
                calibrationMarkerMaterial = new Material(unlitShader)
                {
                    color = new Color(0.1f, 1f, 1f, 1f),
                    name = "Calibration Marker Unlit Material"
                };
                markerRenderer.sharedMaterial = calibrationMarkerMaterial;
            }
        }
        Collider markerCollider = calibrationMarker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }

        markerWorldPosition = calibrationMarker.transform.position;
        markerCameraDistance = arCamera != null
            ? Vector3.Distance(arCamera.transform.position, markerWorldPosition)
            : -1f;
        markerVisible = calibrationMarker.activeInHierarchy &&
                        (arCamera == null || markerCameraDistance > arCamera.nearClipPlane);
        SetNotice(
            $"Calibration Marker created. worldPosition={markerWorldPosition}, " +
            $"cameraDistance={markerCameraDistance:F3}m, activeInHierarchy={calibrationMarker.activeInHierarchy}, " +
            $"visibleBeyondNearClip={markerVisible}");
    }

    private static string GetFirstInactiveParentPath(Transform target)
    {
        Transform current = target != null ? target.parent : null;
        while (current != null)
        {
            if (!current.gameObject.activeSelf || !current.gameObject.activeInHierarchy)
            {
                return GetHierarchyPath(current);
            }
            current = current.parent;
        }

        return "Unknown";
    }

    private static string GetHierarchyPath(Transform target)
    {
        var names = new List<string>();
        for (Transform current = target; current != null; current = current.parent)
        {
            names.Add(current.name);
        }
        names.Reverse();
        return string.Join("/", names);
    }

    // Only components proven to start puzzle input/completion are disabled. Rendering remains active.
    private static void DisablePreviewGameplay(GameObject instance)
    {
        foreach (EncounterLifecycle lifecycle in instance.GetComponentsInChildren<EncounterLifecycle>(true))
        {
            lifecycle.enabled = false;
        }

        foreach (GeunjeongjeonIntegrationAdapter adapter in instance.GetComponentsInChildren<GeunjeongjeonIntegrationAdapter>(true))
        {
            adapter.enabled = false;
        }

        foreach (GyeonghoeruIntegrationAdapter adapter in instance.GetComponentsInChildren<GyeonghoeruIntegrationAdapter>(true))
        {
            adapter.enabled = false;
        }

        foreach (SajeongjeonIntegrationAdapter adapter in instance.GetComponentsInChildren<SajeongjeonIntegrationAdapter>(true))
        {
            adapter.enabled = false;
        }

        foreach (ViewpointPuzzleController controller in instance.GetComponentsInChildren<ViewpointPuzzleController>(true))
        {
            controller.enabled = false;
        }

        foreach (GyeonghoeruPuzzleManager manager in instance.GetComponentsInChildren<GyeonghoeruPuzzleManager>(true))
        {
            manager.enabled = false;
        }

        foreach (SajeongjeonManager manager in instance.GetComponentsInChildren<SajeongjeonManager>(true))
        {
            manager.enabled = false;
        }

        foreach (Canvas canvas in instance.GetComponentsInChildren<Canvas>(true))
        {
            canvas.enabled = false;
        }
    }

    private void RemovePreview()
    {
        if (previewContainer != null)
        {
            Destroy(previewContainer);
        }

        if (calibrationMarkerMaterial != null)
        {
            Destroy(calibrationMarkerMaterial);
            calibrationMarkerMaterial = null;
        }

        preview = null;
        previewContainer = null;
        calibrationMarker = null;
        previewVisible = false;
        previewBaselineCaptured = false;
        previewRendererCount = 0;
        hasPreviewCombinedBounds = false;
        previewVisualization = "None";
        markerWorldPosition = Vector3.zero;
        markerCameraDistance = 0f;
        markerVisible = false;
    }

    private void ClearPreviewAndVerification()
    {
        CancelVerification();
        RemovePreview();
        record = default;
        hasUndo = false;
    }

    private void ChangePlace(int delta)
    {
        if (places.Length == 0)
        {
            return;
        }

        ClearPreviewAndVerification();
        selectedIndex = (selectedIndex + delta + places.Length) % places.Length;
        record = default;
        SetNotice("Encounter changed. Create a new preview.");
    }

    private void AdjustPosition(Vector3 delta)
    {
        if (preview == null) return;
        SaveUndo();
        preview.transform.position += delta * StepPresets[stepIndex].PositionMeters;
        record = default;
    }

    private void AdjustYaw(float sign)
    {
        if (preview == null) return;
        SaveUndo();
        preview.transform.Rotate(Vector3.up, sign * StepPresets[stepIndex].RotationDegrees, Space.World);
        record = default;
    }

    private void AdjustScale(float sign)
    {
        if (preview == null) return;
        SaveUndo();
        float factor = 1f + sign * StepPresets[stepIndex].PositionMeters;
        preview.transform.localScale *= Mathf.Max(0.01f, factor);
        record = default;
    }

    private void SaveUndo()
    {
        undoTransform = new PreviewTransform(preview.transform);
        hasUndo = true;
    }

    private void Undo()
    {
        if (preview == null || !hasUndo) return;
        undoTransform.Apply(preview.transform);
        hasUndo = false;
        record = default;
    }

    private void ResetPreview()
    {
        CreatePreview();
    }

    private void TogglePreviewVisibility()
    {
        if (preview == null) return;
        previewVisible = !previewVisible;
        preview.SetActive(previewVisible);
    }

    private void VerifyTerrainRecreation()
    {
        if (preview == null || verificationCoroutine != null)
        {
            return;
        }

        if (!IsLocalizedAndAccurate(out _, out string reason))
        {
            SetNotice($"Verification unavailable: {reason}");
            return;
        }

        if (!TryGetAnchorManager(out ARAnchorManager manager))
        {
            SetNotice("ARAnchorManager is unavailable.");
            return;
        }

        if (validationMode != CalibrationValidationMode.HomeTerrainTest)
        {
            VerifyWgs84(manager);
            return;
        }

        Pose capturedPreviewPose = new(preview.transform.position, preview.transform.rotation);
        Vector3 capturedScale = preview.transform.localScale;
        GetCurrentJsonOffset(out Vector3 manualPositionOffsetWorld,
            out Vector3 manualRotationOffsetEuler,
            out Vector3 capturedScaleMultiplier);
        Quaternion manualRotationOffset = Quaternion.Euler(manualRotationOffsetEuler);
        GeospatialPose geospatialPose = validationMode == CalibrationValidationMode.HomeTerrainTest
            ? earthManager.CameraGeospatialPose
            : earthManager.Convert(capturedPreviewPose);
        int generation = ++operationGeneration;
        RemovePreview();
        DestroyAnchor(verificationAnchor);
        verificationAnchor = null;
        terrainPromise = manager.ResolveAnchorOnTerrainAsync(
            geospatialPose.Latitude, geospatialPose.Longitude, 0d, geospatialPose.EunRotation);
        verificationCoroutine = StartCoroutine(ResolveTerrainVerification(
            generation, terrainPromise, manualPositionOffsetWorld, manualRotationOffset,
            capturedScale, capturedScaleMultiplier, geospatialPose));
        SetNotice("Resolving Terrain Anchor for recreation verification...");
    }

    private void VerifyWgs84(ARAnchorManager manager)
    {
        GeospatialPose currentPose = earthManager.CameraGeospatialPose;
        double latitude = currentPose.Latitude;
        double longitude = currentPose.Longitude;
        Quaternion eunRotation = currentPose.EunRotation;
        SeedEntry seed = null;
        if (validationMode == CalibrationValidationMode.FieldVpsVerified &&
            !TryGetSeedForPlace(places[selectedIndex].PlaceId, out seed))
        {
            SetNotice("FIELD_VPS_VERIFIED: 선택 장소의 고정 Seed 좌표가 없습니다.");
            return;
        }

        if (validationMode == CalibrationValidationMode.FieldVpsVerified)
        {
            latitude = seed.latitude;
            longitude = seed.longitude;
            eunRotation = Quaternion.Euler(0f, seed.initialYawDegrees, 0f);
        }
        Vector3 capturedScale = preview.transform.localScale;
        GetCurrentJsonOffset(out Vector3 manualPositionOffsetWorld,
            out Vector3 manualRotationOffsetEuler,
            out Vector3 capturedScaleMultiplier);
        Quaternion manualRotationOffset = Quaternion.Euler(manualRotationOffsetEuler);

        int generation = ++operationGeneration;
        RemovePreview();
        DestroyAnchor(verificationAnchor);
        verificationAnchor = manager.AddAnchor(
            latitude,
            longitude,
            currentPose.Altitude,
            eunRotation);

        if (verificationAnchor == null)
        {
            SetNotice("FIELD_VPS_VERIFIED: WGS84 Anchor 생성 실패(null).");
            Debug.LogError(
                $"[Calibration DEV] WGS84 AddAnchor failed. placeId={seed.encounterId}, " +
                $"lat={latitude:F7}, lon={longitude:F7}, altitude={currentPose.Altitude:F3}", this);
            return;
        }

        CreateVerifiedPreview(
            verificationAnchor,
            manualPositionOffsetWorld,
            manualRotationOffset,
            capturedScale,
            capturedScaleMultiplier,
            currentPose,
            latitude,
            longitude,
            currentPose.Altitude,
            eunRotation,
            nameof(GeospatialAnchorType.Wgs84),
            generation);
        SetNotice(
            $"WGS84 verified candidate ready. lat={latitude:F7}, lon={longitude:F7}, " +
            $"altitude={currentPose.Altitude:F3}m");
    }

    private void CreateVerifiedPreview(
        ARGeospatialAnchor anchor,
        Vector3 manualPositionOffsetWorld,
        Quaternion manualRotationOffset,
        Vector3 capturedScale,
        Vector3 capturedScaleMultiplier,
        GeospatialPose capturedPose,
        double latitude,
        double longitude,
        double altitude,
        Quaternion eunRotation,
        string anchorType,
        int generation)
    {
        if (generation != operationGeneration || anchor == null)
        {
            DestroyAnchor(anchor);
            return;
        }

        verificationAnchor = anchor;
        previewContainer = new GameObject("CalibrationVerifiedWgs84Anchor");
        previewContainer.transform.SetParent(anchor.transform, false);
        EncounterDefinition encounter = places[selectedIndex].Encounter;
        preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        preview.SetActive(false);
        DisablePreviewGameplay(preview);

        Vector3 positionOffset = anchor.transform.InverseTransformVector(manualPositionOffsetWorld);
        preview.transform.localPosition = positionOffset;
        preview.transform.localRotation = manualRotationOffset;
        preview.transform.localScale = capturedScale;
        preview.SetActive(true);
        previewBaselineTransform = new PreviewTransform(preview.transform);
        previewBaselineCaptured = true;
        UpdatePreviewRendererDiagnostics();
        previewVisible = true;

        float positionError = manualPositionOffsetWorld.magnitude;
        float yawError = Mathf.Abs(Mathf.DeltaAngle(0f, manualRotationOffset.eulerAngles.y));
        record = new CalibrationRecord(
            places[selectedIndex].PlaceId,
            capturedPose,
            positionOffset,
            manualRotationOffset.eulerAngles,
            capturedScaleMultiplier,
            positionError,
            yawError,
            GetValidationModeName(),
            DateTimeOffset.UtcNow,
            latitude,
            longitude,
            altitude,
            eunRotation,
            anchorType);
        lastJsonPositionOffset = positionOffset.ToString("F3");
        lastJsonRotationOffset = manualRotationOffset.eulerAngles.ToString("F3");
    }

    private bool TryGetSeedForPlace(string placeId, out SeedEntry seed)
    {
        SeedFile seedFile = LoadUnverifiedSeedFile();
        if (seedFile?.seeds != null)
        {
            foreach (SeedEntry candidate in seedFile.seeds)
            {
                if (candidate != null && candidate.encounterId == placeId)
                {
                    seed = candidate;
                    return true;
                }
            }
        }

        seed = null;
        return false;
    }

    private void BeginTerrainSeedCheck()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (seedCheckCoroutine != null || verificationCoroutine != null)
        {
            SetNotice("[Terrain Seed Check] 이미 다른 Terrain 작업이 진행 중입니다.");
            return;
        }

        if (!TryGetAnchorManager(out ARAnchorManager manager))
        {
            SetNotice("[Terrain Seed Check] ARAnchorManager가 없습니다.");
            return;
        }

        SeedFile seedFile = LoadUnverifiedSeedFile();
        if (seedFile == null || seedFile.seeds == null || seedFile.seeds.Length == 0)
        {
            SetNotice("[Terrain Seed Check] UnverifiedPlaceSeeds.json을 읽을 수 없습니다.");
            return;
        }

        if (!HasExpectedSeedCoordinates(seedFile.seeds))
        {
            SetNotice("[Terrain Seed Check] Seed 좌표가 승인된 경복궁 좌표와 일치하지 않습니다.");
            Debug.LogError("[Terrain Seed Check] coordinate validation failed; no Resolve request was made.", this);
            return;
        }

        int generation = ++seedCheckGeneration;
        seedCheckCoroutine = StartCoroutine(RunTerrainSeedCheck(generation, manager, seedFile.seeds));
#endif
    }

    private void OnSeedVpsCheckButtonClicked()
    {
        Debug.Log("[Seed VPS Check] button clicked", this);
        BeginSeedVpsCheck();
    }

    private void BeginSeedVpsCheck()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (seedVpsCheckCoroutine != null || seedCheckCoroutine != null || verificationCoroutine != null)
        {
            SetNotice("[Seed VPS Check] 이미 다른 검사가 진행 중입니다.");
            return;
        }

        SeedFile seedFile = LoadUnverifiedSeedFile();
        if (seedFile == null || seedFile.seeds == null || !HasExpectedSeedCoordinates(seedFile.seeds))
        {
            SetNotice("[Seed VPS Check] 승인된 경복궁 Seed 좌표를 읽지 못했습니다.");
            return;
        }

        int generation = ++seedVpsCheckGeneration;
        seedVpsCheckCoroutine = StartCoroutine(RunSeedVpsCheck(generation, seedFile.seeds));
#endif
    }

    private IEnumerator RunSeedVpsCheck(int generation, SeedEntry[] seeds)
    {
        SetNotice("[Seed VPS Check] 1/3 시작");
        for (int index = 0; index < seeds.Length; index++)
        {
            if (generation != seedVpsCheckGeneration)
            {
                yield break;
            }

            SeedEntry seed = seeds[index];
            Debug.Log(
                $"[Seed VPS Check] placeId={seed.encounterId}, " +
                $"latitude={seed.latitude:F7}, longitude={seed.longitude:F7}", this);
            SetNotice($"[Seed VPS Check] {seed.encounterId} ({index + 1}/{seeds.Length}) checking...");

            seedVpsCheckPromise = AREarthManager.CheckVpsAvailabilityAsync(
                seed.latitude, seed.longitude);
            while (seedVpsCheckPromise != null &&
                   seedVpsCheckPromise.State == PromiseState.Pending)
            {
                if (generation != seedVpsCheckGeneration)
                {
                    seedVpsCheckPromise.Cancel();
                    seedVpsCheckPromise = null;
                    yield break;
                }

                yield return null;
            }

            bool promiseCompleted = seedVpsCheckPromise != null &&
                                    seedVpsCheckPromise.State != PromiseState.Pending;
            string availability = seedVpsCheckPromise == null
                ? "No promise"
                : seedVpsCheckPromise.State == PromiseState.Cancelled
                    ? "Cancelled"
                    : seedVpsCheckPromise.Result.ToString();
            Debug.Log(
                $"[Seed VPS Check] placeId={seed.encounterId}, " +
                $"latitude={seed.latitude:F7}, longitude={seed.longitude:F7}, " +
                $"availability={availability}, promiseCompleted={promiseCompleted}", this);
            SetNotice(
                $"[Seed VPS Check] {seed.encounterId}: " +
                $"availability={availability}, completed={promiseCompleted}");

            seedVpsCheckPromise = null;
            yield return null;
        }

        seedVpsCheckCoroutine = null;
        SetNotice("[Seed VPS Check] 3/3 완료");
        Debug.Log("[Seed VPS Check] all seeds completed; no content, Encounter, Progress, or Lifecycle was started.", this);
        RequestUiRefresh();
    }

    private void CancelSeedVpsCheck()
    {
        seedVpsCheckGeneration++;
        if (seedVpsCheckCoroutine != null)
        {
            StopCoroutine(seedVpsCheckCoroutine);
            seedVpsCheckCoroutine = null;
        }

        if (seedVpsCheckPromise != null && seedVpsCheckPromise.State == PromiseState.Pending)
        {
            seedVpsCheckPromise.Cancel();
        }

        seedVpsCheckPromise = null;
    }

    private static bool HasExpectedSeedCoordinates(SeedEntry[] seeds)
    {
        if (seeds.Length < 3) return false;
        return seeds[0].encounterId == "GEUNJEONGJEON" &&
               Math.Abs(seeds[0].latitude - 37.578396d) < 0.0000005d &&
               Math.Abs(seeds[0].longitude - 126.976990d) < 0.0000005d &&
               seeds[1].encounterId == "SAJEONGJEON" &&
               Math.Abs(seeds[1].latitude - 37.579002d) < 0.0000005d &&
               Math.Abs(seeds[1].longitude - 126.977020d) < 0.0000005d &&
               seeds[2].encounterId == "GYEONGHOERU" &&
               Math.Abs(seeds[2].latitude - 37.579151d) < 0.0000005d &&
               Math.Abs(seeds[2].longitude - 126.976074d) < 0.0000005d;
    }

    private void OnTerrainSeedCheckButtonClicked()
    {
        Debug.Log("[Terrain Seed Check] button clicked", this);
        BeginTerrainSeedCheck();
    }

    private IEnumerator RunTerrainSeedCheck(int generation, ARAnchorManager manager, SeedEntry[] seeds)
    {
        SetNotice("[Terrain Seed Check] 1/3 시작");
        for (int index = 0; index < seeds.Length; index++)
        {
            if (generation != seedCheckGeneration)
            {
                yield break;
            }

            SeedEntry seed = seeds[index];
            Quaternion rotation = Quaternion.Euler(0f, seed.initialYawDegrees, 0f);
            Debug.Log(
                $"[Terrain Seed Check] placeId={seed.encounterId}, " +
                $"latitude={seed.latitude:F7}, longitude={seed.longitude:F7}, " +
                $"rotationYaw={seed.initialYawDegrees:F2}", this);
            SetNotice($"[Terrain Seed Check] {seed.encounterId} ({index + 1}/{seeds.Length}) resolving...");

            seedCheckPromise = manager.ResolveAnchorOnTerrainAsync(
                seed.latitude, seed.longitude, 0d, rotation);
            while (seedCheckPromise != null &&
                   seedCheckPromise.State == PromiseState.Pending)
            {
                if (generation != seedCheckGeneration)
                {
                    seedCheckPromise.Cancel();
                    seedCheckPromise = null;
                    yield break;
                }

                yield return null;
            }

            ResolveAnchorOnTerrainResult result = seedCheckPromise?.Result;
            bool promiseCompleted = seedCheckPromise != null &&
                                    seedCheckPromise.State != PromiseState.Pending;
            string state = result != null
                ? result.TerrainAnchorState.ToString()
                : "No result";
            ARGeospatialAnchor anchor = result?.Anchor;
            Debug.Log(
                $"[Terrain Seed Check] placeId={seed.encounterId}, " +
                $"promiseCompleted={promiseCompleted}, TerrainAnchorState={state}, " +
                $"anchorNull={anchor == null}", this);
            SetNotice(
                $"[Terrain Seed Check] {seed.encounterId}: " +
                $"completed={promiseCompleted}, state={state}, anchorNull={anchor == null}");

            if (anchor != null)
            {
                DestroyAnchor(anchor);
            }

            seedCheckPromise = null;
            yield return null;
        }

        seedCheckCoroutine = null;
        SetNotice("[Terrain Seed Check] 3/3 완료. Anchor는 모두 제거되었습니다.");
        Debug.Log("[Terrain Seed Check] all seeds completed; no content, Progress, or Lifecycle was started.", this);
        RequestUiRefresh();
    }

    private void CancelTerrainSeedCheck()
    {
        seedCheckGeneration++;
        if (seedCheckCoroutine != null)
        {
            StopCoroutine(seedCheckCoroutine);
            seedCheckCoroutine = null;
        }

        if (seedCheckPromise != null && seedCheckPromise.State == PromiseState.Pending)
        {
            seedCheckPromise.Cancel();
        }

        seedCheckPromise = null;
        SetNotice("[Terrain Seed Check] 취소됨. pending promise와 Anchor를 정리했습니다.");
    }

    private SeedFile LoadUnverifiedSeedFile()
    {
#if UNITY_EDITOR
        UnityEngine.Object asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(
            "Assets/VpsPuzzleIntegration/Calibration/UnverifiedPlaceSeeds.json");
        if (asset is TextAsset editorText)
        {
            return JsonUtility.FromJson<SeedFile>(editorText.text);
        }
#endif

        TextAsset resourceText = Resources.Load<TextAsset>("UnverifiedPlaceSeeds");
        if (resourceText != null)
        {
            return JsonUtility.FromJson<SeedFile>(resourceText.text);
        }

        // Development APK fallback mirrors the committed Unverified seed file.
        return new SeedFile
        {
            status = "Unverified",
            anchorType = "Terrain",
            seeds = new[]
            {
                new SeedEntry { encounterId = "GEUNJEONGJEON", latitude = 37.578396, longitude = 126.976990, initialYawDegrees = 62.9f },
                new SeedEntry { encounterId = "SAJEONGJEON", latitude = 37.579002, longitude = 126.977020, initialYawDegrees = 6.7f },
                new SeedEntry { encounterId = "GYEONGHOERU", latitude = 37.579151, longitude = 126.976074, initialYawDegrees = 357.4f }
            }
        };
    }

    private IEnumerator ResolveTerrainVerification(
        int generation,
        ResolveAnchorOnTerrainPromise promise,
        Vector3 manualPositionOffsetWorld,
        Quaternion manualRotationOffset,
        Vector3 capturedScale,
        Vector3 capturedScaleMultiplier,
        GeospatialPose capturedGeospatialPose)
    {
        float elapsed = 0f;
        while (promise != null && promise.State == PromiseState.Pending && elapsed < LocalizationReadinessTimeoutSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (promise == null || promise.State == PromiseState.Pending)
        {
            if (promise != null)
            {
                promise.Cancel();
            }

            if (generation == operationGeneration)
            {
                terrainPromise = null;
                verificationCoroutine = null;
                SetNotice("Terrain anchor resolve timed out. Preview was cleared; create it again to retry.");
            }
            yield break;
        }

        ResolveAnchorOnTerrainResult result = promise.Result;
        if (generation != operationGeneration)
        {
            DestroyAnchor(result?.Anchor);
            yield break;
        }

        terrainPromise = null;
        verificationCoroutine = null;
        if (result == null || result.TerrainAnchorState != TerrainAnchorState.Success || result.Anchor == null)
        {
            SetNotice($"Terrain resolve failed: {(result == null ? "No result" : result.TerrainAnchorState.ToString())}. " +
                      "Preview was cleared; create it again to retry.");
            yield break;
        }

        verificationAnchor = result.Anchor;
        previewContainer = new GameObject("CalibrationVerifiedTerrainAnchor");
        previewContainer.transform.SetParent(verificationAnchor.transform, false);
        EncounterDefinition encounter = places[selectedIndex].Encounter;
        preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        preview.SetActive(false);
        DisablePreviewGameplay(preview);

        Vector3 positionOffset = verificationAnchor.transform.InverseTransformVector(manualPositionOffsetWorld);
        Quaternion rotationOffset = manualRotationOffset;
        preview.transform.localPosition = positionOffset;
        preview.transform.localRotation = rotationOffset;
        preview.transform.localScale = capturedScale;
        preview.SetActive(true);
        previewBaselineTransform = new PreviewTransform(preview.transform);
        previewBaselineCaptured = true;
        UpdatePreviewRendererDiagnostics();
        previewVisible = true;

        float positionError = manualPositionOffsetWorld.magnitude;
        float yawError = Mathf.Abs(Mathf.DeltaAngle(0f, rotationOffset.eulerAngles.y));
        record = new CalibrationRecord(
            places[selectedIndex].PlaceId,
            capturedGeospatialPose,
            positionOffset,
            rotationOffset.eulerAngles,
            capturedScaleMultiplier,
            positionError,
            yawError,
            GetValidationModeName(),
            DateTimeOffset.UtcNow);
        lastJsonPositionOffset = positionOffset.ToString("F3");
        lastJsonRotationOffset = rotationOffset.eulerAngles.ToString("F3");
        SetNotice($"Terrain verified. Position error {positionError:F3}m, yaw error {yawError:F2}°. JSON is ready to copy.");
    }

    private void UpdatePreviewRendererDiagnostics()
    {
        previewRendererCount = 0;
        hasPreviewCombinedBounds = false;
        if (preview == null)
        {
            previewVisualization = "None";
            return;
        }

        foreach (Renderer renderer in preview.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || renderer.gameObject == calibrationMarker ||
                !renderer.enabled || !renderer.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!hasPreviewCombinedBounds)
            {
                previewCombinedBounds = renderer.bounds;
                hasPreviewCombinedBounds = true;
            }
            else
            {
                previewCombinedBounds.Encapsulate(renderer.bounds);
            }
            previewRendererCount++;
        }

        if (previewRendererCount == 0)
        {
            previewVisualization = "Calibration Marker";
            CreateCalibrationMarker();
        }
        else
        {
            previewVisualization = "Actual Content";
        }
    }

    private void CopyJson()
    {
        if (!record.IsVerified)
        {
            SetNotice("Run Terrain recreation verification before copying JSON.");
            return;
        }

        GUIUtility.systemCopyBuffer = JsonUtility.ToJson(record.ToSerializable(), true);
        if (!IsLocalizedAndAccurate(out _, out string warning))
        {
            SetNotice($"Verified snapshot JSON copied. Current accuracy warning: {warning}");
            return;
        }

        SetNotice("Verified Terrain Anchor JSON copied to the clipboard.");
    }

    private void CopyCurrentJson()
    {
        if (preview == null || !previewBaselineCaptured)
        {
            SetNotice("Create a Preview before copying the current JSON offset.");
            return;
        }

        GetCurrentJsonOffset(out Vector3 positionOffset, out Vector3 rotationOffset, out Vector3 scaleMultiplier);
        if (validationMode != CalibrationValidationMode.HomeTerrainTest)
        {
            CalibrationJson wgs84Json = BuildCurrentWgs84Json(positionOffset, rotationOffset, scaleMultiplier);
            GUIUtility.systemCopyBuffer = JsonUtility.ToJson(wgs84Json, true);
            SetNotice(
                $"{GetValidationModeName()} WGS84 JSON copied. " +
                "Automatic camera/bounds placement is excluded from positionOffset.");
            return;
        }

        CurrentOffsetJson current = new()
        {
            encounterId = places.Length > 0 ? places[selectedIndex].PlaceId : string.Empty,
            status = "Current",
            positionOffset = positionOffset,
            rotationOffset = rotationOffset,
            scaleMultiplier = scaleMultiplier
        };
        GUIUtility.systemCopyBuffer = JsonUtility.ToJson(current, true);
        SetNotice("Current JSON offset copied. Automatic camera/bounds placement is excluded.");
    }

    private CalibrationJson BuildCurrentWgs84Json(
        Vector3 positionOffset,
        Vector3 rotationOffset,
        Vector3 scaleMultiplier)
    {
        GeospatialPose pose = earthManager != null ? earthManager.CameraGeospatialPose : default;
        double latitude = pose.Latitude;
        double longitude = pose.Longitude;
        Quaternion eunRotation = pose.EunRotation;
        if (validationMode == CalibrationValidationMode.FieldVpsVerified &&
            TryGetSeedForPlace(places[selectedIndex].PlaceId, out SeedEntry seed))
        {
            latitude = seed.latitude;
            longitude = seed.longitude;
            eunRotation = Quaternion.Euler(0f, seed.initialYawDegrees, 0f);
        }

        string status = validationMode == CalibrationValidationMode.HomeWgs84TechTest
            ? "HOME_WGS84_TECH_TEST"
            : "FIELD_VPS_VERIFIED";
        return new CalibrationJson
        {
            encounterId = places.Length > 0 ? places[selectedIndex].PlaceId : string.Empty,
            status = status,
            verificationStatus = validationMode == CalibrationValidationMode.HomeWgs84TechTest
                ? "Unverified"
                : "Verified",
            validationMode = status,
            placementMode = nameof(EncounterPlacementMode.GeospatialFixed),
            anchorType = nameof(GeospatialAnchorType.Wgs84),
            latitude = latitude,
            longitude = longitude,
            altitude = pose.Altitude,
            altitudeAboveSurface = 0d,
            eunRotationEuler = eunRotation.eulerAngles,
            positionOffset = positionOffset,
            rotationOffset = rotationOffset,
            scaleMultiplier = scaleMultiplier,
            horizontalAccuracy = pose.HorizontalAccuracy,
            verticalAccuracy = pose.VerticalAccuracy,
            orientationYawAccuracy = pose.OrientationYawAccuracy,
            capturedAtUtc = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            verificationPositionErrorMeters = positionOffset.magnitude,
            verificationYawErrorDegrees = Mathf.Abs(Mathf.DeltaAngle(0f, rotationOffset.y))
        };
    }

    private void GetCurrentJsonOffset(out Vector3 positionOffset, out Vector3 rotationOffset, out Vector3 scaleMultiplier)
    {
        positionOffset = Vector3.zero;
        rotationOffset = Vector3.zero;
        scaleMultiplier = Vector3.one;
        if (preview == null || !previewBaselineCaptured)
        {
            return;
        }

        positionOffset = preview.transform.position - previewBaselineTransform.Position;
        Quaternion deltaRotation = Quaternion.Inverse(previewBaselineTransform.Rotation) * preview.transform.rotation;
        Vector3 euler = deltaRotation.eulerAngles;
        rotationOffset = new Vector3(Mathf.DeltaAngle(0f, euler.x), Mathf.DeltaAngle(0f, euler.y), Mathf.DeltaAngle(0f, euler.z));
        scaleMultiplier = ComputeScaleMultiplier(previewBaselineTransform.Scale, preview.transform.localScale);
    }

    private void CancelVerification()
    {
        operationGeneration++;
        if (verificationCoroutine != null)
        {
            StopCoroutine(verificationCoroutine);
            verificationCoroutine = null;
        }

        if (terrainPromise != null && terrainPromise.State == PromiseState.Pending)
        {
            terrainPromise.Cancel();
        }

        terrainPromise = null;
        DestroyAnchor(verificationAnchor);
        verificationAnchor = null;
    }

    private bool TryGetAnchorManager(out ARAnchorManager manager)
    {
        anchorManager ??= FindFirstObjectByType<ARAnchorManager>();
        Transform xrOrigin = FindFirstObjectByType<XROrigin>()?.transform;
        if (anchorManager == null && xrOrigin != null)
        {
            anchorManager = xrOrigin.GetComponent<ARAnchorManager>() ??
                            xrOrigin.gameObject.AddComponent<ARAnchorManager>();
        }

        manager = anchorManager;
        return manager != null;
    }

    private static void DestroyAnchor(ARGeospatialAnchor anchor)
    {
        if (anchor != null)
        {
            UnityEngine.Object.Destroy(anchor.gameObject);
        }
    }

    private static Vector3 ComputeScaleMultiplier(Vector3 baseScale, Vector3 adjustedScale)
    {
        return new Vector3(
            SafeRatio(adjustedScale.x, baseScale.x),
            SafeRatio(adjustedScale.y, baseScale.y),
            SafeRatio(adjustedScale.z, baseScale.z));
    }

    private static float SafeRatio(float value, float baseValue) =>
        Mathf.Abs(baseValue) < 0.00001f ? 1f : value / baseValue;

    private Transform FindTransformNamed(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == name) return candidate;
            }
        }

        return null;
    }

    private void BuildUi()
    {
        Canvas canvas = CreateRuntimeCanvas();
        SuppressSceneCanvases(canvas);

        var toggle = CreateButton(canvas.transform, "Calibration Toggle", "Calibration", TogglePanel, new Vector2(150f, 46f));
        SetTopRight(toggle.GetComponent<RectTransform>(), 18f, 92f);

        panel = new GameObject("Calibration Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.025f, 0.05f, 0.09f, 0.92f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.sizeDelta = new Vector2(360f, 720f);
        panelRect.anchoredPosition = new Vector2(-18f, -148f);

        var layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.spacing = 7;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        CreateText(panel.transform, "TERRAIN CALIBRATION (DEV)", 20, FontStyles.Bold, Color.cyan, 30);
        infoText = CreateStatusScrollText(panel.transform, 148f);
        noticeText = CreateText(panel.transform, string.Empty, 13, FontStyles.Normal, new Color(1f, 0.82f, 0.35f), 54);
        currentJsonOffsetText = CreateText(panel.transform, string.Empty, 12, FontStyles.Normal, Color.white, 64);
        noticeText.raycastTarget = false;
        currentJsonOffsetText.raycastTarget = false;

        startVpsButton = CreateButton(panel.transform, "Start VPS / Tracking", "Start VPS / Tracking",
            StartVpsTracking, new Vector2(0f, 38f));
        startVpsButtonLabel = startVpsButton.GetComponentInChildren<TMP_Text>(true);

        validationModeButton = CreateButton(panel.transform, "Validation Mode", "Mode: FIELD_VPS_VERIFIED",
            ToggleValidationMode, new Vector2(0f, 34f));
        validationModeButtonLabel = validationModeButton.GetComponentInChildren<TMP_Text>(true);
        seedCheckButton = CreateButton(panel.transform, "Terrain Seed Check",
            "Check Gyeongbokgung Terrain Seeds", OnTerrainSeedCheckButtonClicked, new Vector2(0f, 38f));
        Debug.Log(
            $"[Calibration DEV] seed check button created; activeSelf={seedCheckButton.gameObject.activeSelf}; " +
            $"activeInHierarchy={seedCheckButton.gameObject.activeInHierarchy}", this);
        seedVpsCheckButton = CreateButton(panel.transform, "Seed VPS Check",
            "Check Gyeongbokgung VPS Coverage", OnSeedVpsCheckButtonClicked, new Vector2(0f, 38f));

        CreateButtonRow(panel.transform, ("Previous", () => ChangePlace(-1)), ("Next", () => ChangePlace(1)));
        createButton = CreateButton(panel.transform, "Create Preview", "Create WGS84 Anchor & Preview", CreatePreview, new Vector2(0f, 38f));
        createButtonLabel = createButton.GetComponentInChildren<TMP_Text>(true);
        CreateButtonRow(panel.transform, ("X-", () => AdjustPosition(Vector3.left)), ("X+", () => AdjustPosition(Vector3.right)),
            ("Y-", () => AdjustPosition(Vector3.down)), ("Y+", () => AdjustPosition(Vector3.up)));
        CreateButtonRow(panel.transform, ("Z-", () => AdjustPosition(Vector3.back)), ("Z+", () => AdjustPosition(Vector3.forward)),
            ("Yaw-", () => AdjustYaw(-1f)), ("Yaw+", () => AdjustYaw(1f)));
        CreateButtonRow(panel.transform, ("Scale-", () => AdjustScale(-1f)), ("Scale+", () => AdjustScale(1f)),
            ("Fine", () => stepIndex = 0), ("Normal", () => stepIndex = 1), ("Coarse", () => stepIndex = 2));
        CreateButtonRow(panel.transform, ("Undo", Undo), ("Reset", ResetPreview), ("Show / Hide", TogglePreviewVisibility));
        CreateButton(panel.transform, "Remove Preview", "Remove Preview", ClearPreviewAndVerification, new Vector2(0f, 32f));
        verifyButton = CreateButton(panel.transform, "Terrain Recreate & Verify", "Terrain Diagnostics: Recreate & Verify", VerifyTerrainRecreation, new Vector2(0f, 38f));
        copyButton = CreateButton(panel.transform, "Copy Verified JSON", "Copy Verified JSON", CopyJson, new Vector2(0f, 38f));
        copyCurrentButton = CreateButton(panel.transform, "Copy Current JSON", "Copy Current JSON", CopyCurrentJson, new Vector2(0f, 38f));
        panel.SetActive(false);
    }

    private void SuppressSceneCanvases(Canvas calibrationCanvas)
    {
        if (sceneCanvasesSuppressed)
        {
            return;
        }

        suppressedSceneCanvases.Clear();
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == calibrationCanvas)
            {
                continue;
            }

            suppressedSceneCanvases.Add(new CanvasState(canvas, canvas.enabled));
            canvas.enabled = false;
        }

        sceneCanvasesSuppressed = true;
    }

    private void RestoreSceneCanvases()
    {
        if (!sceneCanvasesSuppressed)
        {
            return;
        }

        foreach (CanvasState state in suppressedSceneCanvases)
        {
            if (state.Canvas != null)
            {
                state.Canvas.enabled = state.Enabled;
            }
        }

        suppressedSceneCanvases.Clear();
        sceneCanvasesSuppressed = false;
    }

    private Canvas CreateRuntimeCanvas()
    {
        GameObject canvasObject = new("Calibration Runtime Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.localScale = Vector3.one;

        runtimeCanvas = canvasObject.GetComponent<Canvas>();
        runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        runtimeCanvas.overrideSorting = true;
        runtimeCanvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        return runtimeCanvas;
    }

    private void RequestUiRefresh()
    {
        uiRefreshRequested = true;
    }

    private void RefreshUi(bool force = false)
    {
        if (infoText == null) return;
        if (!force && !uiRefreshRequested && Time.unscaledTime < nextUiRefreshTime)
        {
            return;
        }

        if (!force && Time.unscaledTime < nextUiRefreshTime)
        {
            return;
        }

        nextUiRefreshTime = Time.unscaledTime + UiRefreshIntervalSeconds;
        uiRefreshRequested = false;
        bool ready = IsLocalizedAndAccurate(out _, out string verifyReason);
        string place = places.Length > 0 ? places[selectedIndex].PlaceId : "<none>";
        string createReason = GetCreatePreviewBlockReason();
        string summary = $"Mode: {GetValidationModeName()}\n" +
                        $"Place: {place}\n" +
                        $"ARSession: {(arSession != null ? ARSession.state.ToString() : "Missing")} / " +
                        $"active={ (arSession != null ? arSession.gameObject.activeInHierarchy.ToString() : "Missing") } / " +
                        $"enabled={ (arSession != null ? arSession.enabled.ToString() : "Missing") }\n" +
                        $"Main Camera: active={ (arCamera != null ? arCamera.gameObject.activeInHierarchy.ToString() : "Missing") } / " +
                        $"enabled={ (arCamera != null ? arCamera.enabled.ToString() : "Missing") }\n" +
                        $"ARCameraManager: {(arCameraManager != null ? arCameraManager.enabled.ToString() : "Missing")}\n" +
                        $"ARCameraBackground: {(arCameraBackground != null ? arCameraBackground.enabled.ToString() : "Missing")}\n" +
                        $"ARCoreExtensions: active={ (arCoreExtensions != null ? arCoreExtensions.gameObject.activeInHierarchy.ToString() : "Missing") } / " +
                        $"enabled={ (arCoreExtensions != null ? arCoreExtensions.enabled.ToString() : "Missing") }\n" +
                        $"AREarthManager: active={ (earthManager != null ? earthManager.gameObject.activeInHierarchy.ToString() : "Missing") } / " +
                        $"enabled={ (earthManager != null ? earthManager.enabled.ToString() : "Missing") }\n" +
                        $"PuzzleRoot: self={ (puzzleRoot != null ? puzzleRoot.gameObject.activeSelf.ToString() : "Missing") } / " +
                        $"hierarchy={ (puzzleRoot != null ? puzzleRoot.gameObject.activeInHierarchy.ToString() : "Missing") }\n" +
                        $"Earth: {(earthManager != null ? earthManager.EarthState.ToString() : "Missing")} / " +
                        $"{(earthManager != null ? earthManager.EarthTrackingState.ToString() : "Missing")}\n" +
                        $"Location: {Input.location.status}\n" +
                        $"Accuracy H/Yaw: {(earthManager != null ? earthManager.CameraGeospatialPose.HorizontalAccuracy.ToString("F2") : "-")}m / " +
                        $"{(earthManager != null ? earthManager.CameraGeospatialPose.OrientationYawAccuracy.ToString("F2") : "-")}°\n" +
                        $"VPS: {LimitStatusField(localizationStatus)}\n" +
                        $"Availability: {LimitStatusField(lastVpsAvailability)}\n" +
                        $"Preview: {(preview == null ? "None" : (preview.activeInHierarchy ? "Visible" : "Hidden"))}\n" +
                        $"Preview renderers: {previewRendererCount}, visualization={previewVisualization}\n" +
                        $"Marker: worldPosition={markerWorldPosition}, cameraDistance={markerCameraDistance:F3}m, " +
                        $"activeInHierarchy={markerVisible && calibrationMarker != null && calibrationMarker.activeInHierarchy}\n" +
                        $"Bounds: center={(hasPreviewCombinedBounds ? previewCombinedBounds.center.ToString() : "None")}, " +
                        $"size={(hasPreviewCombinedBounds ? previewCombinedBounds.size.ToString() : "None")}, " +
                        $"cameraDistance={(hasPreviewCombinedBounds && arCamera != null ? Vector3.Distance(arCamera.transform.position, previewCombinedBounds.center).ToString("F3") : "None")}\n" +
                        $"Terrain Verify: {LimitStatusField(verifyReason ?? "Ready")}\n" +
                        $"JSON offset: position={lastJsonPositionOffset}, rotation={lastJsonRotationOffset}\n" +
                        $"Last failure: {LimitStatusField(lastFailureReason)}";
        summary = LimitSummary(summary);
        if (summary != lastRenderedSummary)
        {
            lastRenderedSummary = summary;
            infoText.text = summary;
        }

        /* Keep control state current without rebuilding TMP content. */
        if (startVpsButton != null)
        {
            bool vpsRequired = validationMode == CalibrationValidationMode.FieldVpsVerified;
            startVpsButton.gameObject.SetActive(vpsRequired);
            startVpsButton.interactable = vpsRequired && !localizationStartInProgress && arCoreVpsLocalizer != null;
            if (startVpsButtonLabel != null)
            {
                startVpsButtonLabel.text = arCoreVpsLocalizer != null &&
                                           arCoreVpsLocalizer.State == VpsLocalizationState.Failed
                    ? "Retry VPS / Tracking"
                    : "Start VPS / Tracking";
            }
        }
        if (validationModeButtonLabel != null)
        {
            validationModeButtonLabel.text = validationMode switch
            {
                CalibrationValidationMode.HomeTerrainTest => "Mode: HOME_TERRAIN_TEST",
                CalibrationValidationMode.HomeWgs84TechTest => "Mode: HOME_WGS84_TECH_TEST",
                _ => "Mode: FIELD_VPS_VERIFIED"
            };
        }
        if (createButtonLabel != null)
        {
            createButtonLabel.text = validationMode == CalibrationValidationMode.HomeTerrainTest
                ? "Create Preview"
                : "Create WGS84 Anchor & Preview";
        }
        if (createButton != null) createButton.interactable = createReason == null;
        if (verifyButton != null)
        {
            bool terrainDiagnosticsVisible = validationMode != CalibrationValidationMode.FieldVpsVerified;
            verifyButton.gameObject.SetActive(terrainDiagnosticsVisible);
            verifyButton.interactable = terrainDiagnosticsVisible && ready && preview != null && verificationCoroutine == null;
        }
        if (seedCheckButton != null)
        {
            bool terrainDiagnosticsVisible = validationMode != CalibrationValidationMode.FieldVpsVerified;
            seedCheckButton.gameObject.SetActive(terrainDiagnosticsVisible);
            seedCheckButton.interactable = terrainDiagnosticsVisible && seedCheckCoroutine == null && verificationCoroutine == null;
        }
        if (seedVpsCheckButton != null)
        {
            bool terrainDiagnosticsVisible = validationMode != CalibrationValidationMode.FieldVpsVerified;
            seedVpsCheckButton.gameObject.SetActive(terrainDiagnosticsVisible);
            seedVpsCheckButton.interactable = terrainDiagnosticsVisible && seedVpsCheckCoroutine == null &&
                                              seedCheckCoroutine == null &&
                                              verificationCoroutine == null;
        }
        if (copyButton != null) copyButton.interactable = record.IsVerified;
        if (copyCurrentButton != null) copyCurrentButton.interactable = preview != null && previewBaselineCaptured;
        if (currentJsonOffsetText != null)
        {
            GetCurrentJsonOffset(out Vector3 currentPosition, out Vector3 currentRotation, out Vector3 currentScale);
            string currentText = $"Current JSON Offset\npositionOffset={currentPosition}\nrotationOffset={currentRotation}\nscaleMultiplier={currentScale}";
            if (currentJsonOffsetText.text != currentText)
            {
                currentJsonOffsetText.text = currentText;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        string diagnostics = summary + $"\nCreate={LimitStatusField(createReason ?? "Ready")}, " +
                              $"Verify={LimitStatusField(verifyReason ?? "Ready")}, verifyInProgress={verificationCoroutine != null}";
        if (lastVpsAvailability == "Unknown")
        {
            diagnostics = diagnostics.Replace($"Availability: {lastVpsAvailability}\n", string.Empty);
        }
        if (diagnostics != lastDevelopmentDiagnostics)
        {
            lastDevelopmentDiagnostics = diagnostics;
            Debug.Log("[Calibration DEV] " + diagnostics, this);
        }
#endif
    }

    private static string LimitStatusField(string value)
    {
        if (string.IsNullOrEmpty(value)) return "None";
        return value.Length <= MaxStatusFieldLength
            ? value
            : value.Substring(0, MaxStatusFieldLength - 1) + "…";
    }

    private static string LimitSummary(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= MaxSummaryLength)
        {
            return value;
        }

        return value.Substring(0, MaxSummaryLength - 1) + "…";
    }

    private EncounterDefinition GetSelectedEncounter()
    {
        return places.Length > 0 && selectedIndex >= 0 && selectedIndex < places.Length
            ? places[selectedIndex]?.Encounter
            : null;
    }

    private string GetCreatePreviewBlockReason()
    {
        if (places.Length == 0) return "No catalog places are available.";
        if (GetSelectedEncounter() == null) return "Selected place has no EncounterDefinition.";
        if (GetSelectedEncounter().ContentPrefab == null) return "Selected encounter has no ContentPrefab.";
        if (puzzleRoot == null) return "PuzzleRoot reference is missing.";
        if (arCamera == null) return "AR Camera reference is missing.";
        if (validationMode != CalibrationValidationMode.HomeTerrainTest &&
            (earthManager == null || earthManager.EarthState != EarthState.Enabled ||
             earthManager.EarthTrackingState != TrackingState.Tracking))
        {
            return "WGS84 preview requires EarthState Enabled and Tracking.";
        }
        if (validationMode == CalibrationValidationMode.FieldVpsVerified &&
            !IsLocalizedAndAccurate(out _, out string localizationReason))
        {
            return localizationReason;
        }
        if (HasExistingOperationalContent()) return "Operational encounter content exists; remove it first.";
        return null;
    }

    private void TogglePanel() => panelVisible = !panelVisible;

    private void LateUpdate()
    {
        if (panel != null && panel.activeSelf != panelVisible)
        {
            panel.SetActive(panelVisible);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!seedCheckVisibilityLogged && seedCheckButton != null &&
            seedCheckButton.gameObject.activeInHierarchy)
        {
            seedCheckVisibilityLogged = true;
            Debug.Log(
                $"[Calibration DEV] seed check button visible; activeInHierarchy=" +
                $"{seedCheckButton.gameObject.activeInHierarchy}; rect=" +
                $"{seedCheckButton.GetComponent<RectTransform>().rect}", this);
        }
#endif
    }

    private void SetNotice(string message)
    {
        if (noticeText != null) noticeText.text = message;
        Debug.Log($"[Calibration] {message}", this);
    }

    private static Button CreateButton(Transform parent, string objectName, string label, UnityEngine.Events.UnityAction action, Vector2 size)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.10f, 0.37f, 0.60f, 0.97f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        LayoutElement layout = buttonObject.GetComponent<LayoutElement>();
        layout.preferredHeight = size.y > 0f ? size.y : 32f;
        if (size.x > 0f) layout.preferredWidth = size.x;
        TMP_Text text = CreateText(buttonObject.transform, label, 14, FontStyles.Bold, Color.white, 0f);
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        Destroy(text.GetComponent<LayoutElement>());
        return button;
    }

    private static void CreateButtonRow(Transform parent, params (string label, UnityEngine.Events.UnityAction action)[] entries)
    {
        var row = new GameObject("Calibration Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 32f;
        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        foreach ((string label, UnityEngine.Events.UnityAction action) in entries)
        {
            CreateButton(row.transform, label, label, action, new Vector2(0f, 32f));
        }
    }

    private static TMP_Text CreateText(Transform parent, string textValue, float fontSize, FontStyles style, Color color, float height)
    {
        var textObject = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.enableWordWrapping = true;
        text.text = textValue;
        textObject.GetComponent<LayoutElement>().preferredHeight = height;
        return text;
    }

    private static TMP_Text CreateStatusScrollText(Transform parent, float height)
    {
        var viewportObject = new GameObject("Calibration Status ScrollRect",
            typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
        viewportObject.transform.SetParent(parent, false);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.18f);
        LayoutElement viewportLayout = viewportObject.GetComponent<LayoutElement>();
        viewportLayout.preferredHeight = height;

        var contentObject = new GameObject("Calibration Status Content",
            typeof(RectTransform), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;
        ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        TextMeshProUGUI text = CreateText(contentObject.transform, string.Empty, 14,
            FontStyles.Normal, Color.white, 0f) as TextMeshProUGUI;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = new Vector2(0f, 1f);
        text.rectTransform.anchorMax = new Vector2(1f, 1f);
        text.rectTransform.pivot = new Vector2(0.5f, 1f);
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.sizeDelta = Vector2.zero;
        Destroy(text.GetComponent<LayoutElement>());

        ScrollRect scroll = viewportObject.GetComponent<ScrollRect>();
        scroll.viewport = viewportObject.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
        return text;
    }

    private static void SetTopRight(RectTransform rect, float right, float top)
    {
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-right, -top);
    }

    private readonly struct StepPreset
    {
        public StepPreset(string name, float positionMeters, float rotationDegrees)
        {
            Name = name;
            PositionMeters = positionMeters;
            RotationDegrees = rotationDegrees;
        }

        public string Name { get; }
        public float PositionMeters { get; }
        public float RotationDegrees { get; }
    }

    private readonly struct PreviewTransform
    {
        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private readonly Vector3 scale;
        public PreviewTransform(Transform transform) => (position, rotation, scale) = (transform.position, transform.rotation, transform.localScale);
        public Vector3 Position => position;
        public Quaternion Rotation => rotation;
        public Vector3 Scale => scale;
        public void Apply(Transform transform) => (transform.position, transform.rotation, transform.localScale) = (position, rotation, scale);
    }

    private readonly struct CalibrationRecord
    {
        private readonly string placeId;
        private readonly GeospatialPose pose;
        private readonly Vector3 positionOffset;
        private readonly Vector3 rotationOffset;
        private readonly Vector3 scaleMultiplier;
        private readonly double latitude;
        private readonly double longitude;
        private readonly double altitude;
        private readonly Quaternion eunRotation;
        private readonly string anchorType;
        private readonly float positionError;
        private readonly float yawError;
        private readonly string validationStatus;
        private readonly DateTimeOffset capturedAt;
        public bool IsVerified => !string.IsNullOrEmpty(placeId);

        public CalibrationRecord(string placeId, GeospatialPose pose, Vector3 positionOffset, Vector3 rotationOffset, Vector3 scaleMultiplier, float positionError, float yawError, string validationStatus, DateTimeOffset capturedAt)
            : this(placeId, pose, positionOffset, rotationOffset, scaleMultiplier, positionError, yawError,
                validationStatus, capturedAt, pose.Latitude, pose.Longitude, 0d, pose.EunRotation,
                nameof(GeospatialAnchorType.Terrain))
        {
        }

        public CalibrationRecord(string placeId, GeospatialPose pose, Vector3 positionOffset, Vector3 rotationOffset, Vector3 scaleMultiplier, float positionError, float yawError, string validationStatus, DateTimeOffset capturedAt, double latitude, double longitude, double altitude, Quaternion eunRotation, string anchorType)
        {
            this.placeId = placeId;
            this.pose = pose;
            this.positionOffset = positionOffset;
            this.rotationOffset = rotationOffset;
            this.scaleMultiplier = scaleMultiplier;
            this.positionError = positionError;
            this.yawError = yawError;
            this.validationStatus = validationStatus;
            this.capturedAt = capturedAt;
            this.latitude = latitude;
            this.longitude = longitude;
            this.altitude = altitude;
            this.eunRotation = eunRotation;
            this.anchorType = anchorType;
        }

        public CalibrationJson ToSerializable() => new()
        {
            encounterId = placeId,
            status = validationStatus.StartsWith("HOME_WGS84_TECH_TEST", StringComparison.Ordinal)
                ? "HOME_WGS84_TECH_TEST"
                : validationStatus.StartsWith("FIELD_VPS_VERIFIED", StringComparison.Ordinal)
                    ? "FIELD_VPS_VERIFIED"
                    : validationStatus,
            verificationStatus = validationStatus.StartsWith("HOME_WGS84_TECH_TEST", StringComparison.Ordinal)
                ? "Unverified"
                : validationStatus.StartsWith("FIELD_VPS_VERIFIED", StringComparison.Ordinal)
                    ? "Verified"
                    : validationStatus,
            validationMode = validationStatus.StartsWith("HOME_WGS84_TECH_TEST", StringComparison.Ordinal)
                ? "HOME_WGS84_TECH_TEST"
                : validationStatus.StartsWith("FIELD_VPS_VERIFIED", StringComparison.Ordinal)
                    ? "FIELD_VPS_VERIFIED"
                    : validationStatus,
            placementMode = nameof(EncounterPlacementMode.GeospatialFixed),
            anchorType = this.anchorType,
            latitude = this.latitude,
            longitude = this.longitude,
            altitude = this.anchorType == nameof(GeospatialAnchorType.Wgs84) ? this.altitude : 0d,
            altitudeAboveSurface = this.anchorType == nameof(GeospatialAnchorType.Terrain) ? 0d : 0d,
            eunRotationEuler = this.eunRotation.eulerAngles,
            positionOffset = positionOffset,
            rotationOffset = rotationOffset,
            scaleMultiplier = scaleMultiplier,
            horizontalAccuracy = pose.HorizontalAccuracy,
            verticalAccuracy = pose.VerticalAccuracy,
            orientationYawAccuracy = pose.OrientationYawAccuracy,
            capturedAtUtc = capturedAt.ToString("O", CultureInfo.InvariantCulture),
            verificationPositionErrorMeters = positionError,
            verificationYawErrorDegrees = yawError
        };
    }

    [Serializable]
    private sealed class CalibrationJson
    {
        public string encounterId;
        public string status;
        public string verificationStatus;
        public string validationMode;
        public string placementMode;
        public string anchorType;
        public double latitude;
        public double longitude;
        public double altitude;
        public double altitudeAboveSurface;
        public Vector3 eunRotationEuler;
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
        public Vector3 scaleMultiplier;
        public double horizontalAccuracy;
        public double verticalAccuracy;
        public double orientationYawAccuracy;
        public string capturedAtUtc;
        public float verificationPositionErrorMeters;
        public float verificationYawErrorDegrees;
    }

    [Serializable]
    private sealed class CurrentOffsetJson
    {
        public string encounterId;
        public string status;
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
        public Vector3 scaleMultiplier;
    }

    [Serializable]
    private sealed class SeedFile
    {
        public string status;
        public string anchorType;
        public SeedEntry[] seeds;
    }

    [Serializable]
    private sealed class SeedEntry
    {
        public string encounterId;
        public double latitude;
        public double longitude;
        public float initialYawDegrees;
    }
}
