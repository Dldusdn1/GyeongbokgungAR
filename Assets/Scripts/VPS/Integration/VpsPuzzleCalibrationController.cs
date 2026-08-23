using System;
using System.Collections;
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
    private ARAnchorManager anchorManager;
    private Transform puzzleRoot;
    private Camera arCamera;
    private IntegrationPlaceDefinition[] places = Array.Empty<IntegrationPlaceDefinition>();
    private int selectedIndex;
    private int stepIndex = 1;
    private GameObject previewContainer;
    private GameObject preview;
    private ARGeospatialAnchor verificationAnchor;
    private ResolveAnchorOnTerrainPromise terrainPromise;
    private Coroutine verificationCoroutine;
    private int operationGeneration;
    private bool previewVisible = true;
    private bool panelVisible;
    private bool hasUndo;
    private PreviewTransform undoTransform;
    private CalibrationRecord record;

    private Button createButton;
    private Button copyButton;
    private Button verifyButton;
    private TMP_Text infoText;
    private TMP_Text noticeText;
    private GameObject panel;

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
        yield return null;

        flow = FindFirstObjectByType<PuzzleIntegrationFlow>();
        vpsProvider = FindFirstObjectByType<VpsLocalizationProvider>();
        earthManager = FindFirstObjectByType<AREarthManager>();
        puzzleRoot = FindTransformNamed("PuzzleRoot");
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

        BuildUi();
        RefreshUi();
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
        CancelVerification();
        RemovePreview();
    }

    private bool IsLocalizedAndAccurate(out GeospatialPose pose, out string reason)
    {
        pose = default;
        if (vpsProvider == null || !vpsProvider.IsLocalized)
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

        pose = earthManager.CameraGeospatialPose;
        if (pose.HorizontalAccuracy > 5d || pose.OrientationYawAccuracy > 10d)
        {
            reason = $"Accuracy threshold not met (H {pose.HorizontalAccuracy:F1}m, Yaw {pose.OrientationYawAccuracy:F1}°).";
            return false;
        }

        reason = null;
        return true;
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
        if (!IsLocalizedAndAccurate(out _, out string reason))
        {
            SetNotice($"Preview unavailable: {reason}");
            return;
        }

        if (places.Length == 0 || puzzleRoot == null || arCamera == null)
        {
            SetNotice("Missing catalog, PuzzleRoot, or AR Camera.");
            return;
        }

        if (HasExistingOperationalContent())
        {
            SetNotice("An operational encounter is present. Clear it before calibration.");
            return;
        }

        ClearPreviewAndVerification();
        previewContainer = new GameObject("CalibrationPreviewRoot");
        previewContainer.transform.SetParent(puzzleRoot, false);

        EncounterDefinition encounter = places[selectedIndex].Encounter;
        preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        preview.SetActive(false);
        DisablePreviewGameplay(preview);

        Transform cameraTransform = arCamera.transform;
        Vector3 horizontalForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
        if (horizontalForward.sqrMagnitude < 0.0001f)
        {
            horizontalForward = Vector3.forward;
        }

        horizontalForward.Normalize();
        preview.transform.position = cameraTransform.position + horizontalForward * PreviewDistance +
                                     Vector3.up * PreviewVerticalOffset;
        preview.transform.rotation = Quaternion.LookRotation(-horizontalForward, Vector3.up);
        preview.transform.localScale = encounter.ContentPrefab.transform.localScale;
        preview.SetActive(true);
        previewVisible = true;
        hasUndo = false;
        record = default;
        SetNotice("Preview created. Adjust it, then run Terrain verification before copying JSON.");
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

        preview = null;
        previewContainer = null;
        previewVisible = false;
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

        Pose capturedPose = new(preview.transform.position, preview.transform.rotation);
        Vector3 capturedScale = preview.transform.localScale;
        GeospatialPose geospatialPose = earthManager.Convert(capturedPose);
        int generation = ++operationGeneration;
        RemovePreview();
        DestroyAnchor(verificationAnchor);
        verificationAnchor = null;
        terrainPromise = manager.ResolveAnchorOnTerrainAsync(
            geospatialPose.Latitude, geospatialPose.Longitude, 0d, geospatialPose.EunRotation);
        verificationCoroutine = StartCoroutine(ResolveTerrainVerification(
            generation, terrainPromise, capturedPose, capturedScale, geospatialPose));
        SetNotice("Resolving Terrain Anchor for recreation verification...");
    }

    private IEnumerator ResolveTerrainVerification(
        int generation,
        ResolveAnchorOnTerrainPromise promise,
        Pose capturedPose,
        Vector3 capturedScale,
        GeospatialPose capturedGeospatialPose)
    {
        yield return promise;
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
            SetNotice($"Terrain resolve failed: {(result == null ? "No result" : result.TerrainAnchorState.ToString())}.");
            yield break;
        }

        verificationAnchor = result.Anchor;
        previewContainer = new GameObject("CalibrationVerifiedTerrainAnchor");
        previewContainer.transform.SetParent(verificationAnchor.transform, false);
        EncounterDefinition encounter = places[selectedIndex].Encounter;
        preview = Instantiate(encounter.ContentPrefab, previewContainer.transform);
        preview.SetActive(false);
        DisablePreviewGameplay(preview);

        Vector3 positionOffset = verificationAnchor.transform.InverseTransformPoint(capturedPose.position);
        Quaternion rotationOffset = Quaternion.Inverse(verificationAnchor.transform.rotation) * capturedPose.rotation;
        preview.transform.localPosition = positionOffset;
        preview.transform.localRotation = rotationOffset;
        preview.transform.localScale = capturedScale;
        preview.SetActive(true);
        previewVisible = true;

        float positionError = Vector3.Distance(capturedPose.position, preview.transform.position);
        float yawError = Mathf.Abs(Mathf.DeltaAngle(
            capturedPose.rotation.eulerAngles.y,
            preview.transform.rotation.eulerAngles.y));
        record = new CalibrationRecord(
            places[selectedIndex].PlaceId,
            capturedGeospatialPose,
            positionOffset,
            rotationOffset.eulerAngles,
            ComputeScaleMultiplier(encounter.ContentPrefab.transform.localScale, capturedScale),
            positionError,
            yawError,
            DateTimeOffset.UtcNow);
        SetNotice($"Terrain verified. Position error {positionError:F3}m, yaw error {yawError:F2}°. JSON is ready to copy.");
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
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            SetNotice("Calibration UI was not created because no Canvas exists.");
            return;
        }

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
        infoText = CreateText(panel.transform, string.Empty, 14, FontStyles.Normal, Color.white, 148);
        noticeText = CreateText(panel.transform, string.Empty, 13, FontStyles.Normal, new Color(1f, 0.82f, 0.35f), 54);

        CreateButtonRow(panel.transform, ("Previous", () => ChangePlace(-1)), ("Next", () => ChangePlace(1)));
        createButton = CreateButton(panel.transform, "Create Preview", "Create Preview", CreatePreview, new Vector2(0f, 38f));
        CreateButtonRow(panel.transform, ("X-", () => AdjustPosition(Vector3.left)), ("X+", () => AdjustPosition(Vector3.right)),
            ("Y-", () => AdjustPosition(Vector3.down)), ("Y+", () => AdjustPosition(Vector3.up)));
        CreateButtonRow(panel.transform, ("Z-", () => AdjustPosition(Vector3.back)), ("Z+", () => AdjustPosition(Vector3.forward)),
            ("Yaw-", () => AdjustYaw(-1f)), ("Yaw+", () => AdjustYaw(1f)));
        CreateButtonRow(panel.transform, ("Scale-", () => AdjustScale(-1f)), ("Scale+", () => AdjustScale(1f)),
            ("Fine", () => stepIndex = 0), ("Normal", () => stepIndex = 1), ("Coarse", () => stepIndex = 2));
        CreateButtonRow(panel.transform, ("Undo", Undo), ("Reset", ResetPreview), ("Show / Hide", TogglePreviewVisibility));
        CreateButton(panel.transform, "Remove Preview", "Remove Preview", ClearPreviewAndVerification, new Vector2(0f, 32f));
        verifyButton = CreateButton(panel.transform, "Terrain Recreate & Verify", "Terrain Recreate & Verify", VerifyTerrainRecreation, new Vector2(0f, 38f));
        copyButton = CreateButton(panel.transform, "Copy Verified JSON", "Copy Verified JSON", CopyJson, new Vector2(0f, 38f));
        panel.SetActive(false);
    }

    private void RefreshUi()
    {
        if (infoText == null) return;
        bool ready = IsLocalizedAndAccurate(out GeospatialPose pose, out string reason);
        string place = places.Length > 0 ? places[selectedIndex].PlaceId : "<none>";
        StepPreset step = StepPresets[stepIndex];
        string transform = preview == null
            ? "Preview: none"
            : $"World P {preview.transform.position:F3}\nWorld R {preview.transform.rotation.eulerAngles:F1}\nScale {preview.transform.localScale:F3}";
        infoText.text = $"Place: {place}\n" +
                        $"VPS: {(ready ? "Ready" : reason)}\n" +
                        $"Accuracy H/V/Yaw: {pose.HorizontalAccuracy:F2} / {pose.VerticalAccuracy:F2}m / {pose.OrientationYawAccuracy:F2}°\n" +
                        $"Step: {step.Name} ({step.PositionMeters:F2}m, {step.RotationDegrees:F1}°)\n" +
                        transform;
        if (createButton != null) createButton.interactable = ready && places.Length > 0 && !HasExistingOperationalContent();
        if (verifyButton != null) verifyButton.interactable = ready && preview != null && verificationCoroutine == null;
        if (copyButton != null) copyButton.interactable = record.IsVerified;
    }

    private void TogglePanel() => panelVisible = !panelVisible;

    private void LateUpdate()
    {
        if (panel != null && panel.activeSelf != panelVisible)
        {
            panel.SetActive(panelVisible);
        }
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
        public void Apply(Transform transform) => (transform.position, transform.rotation, transform.localScale) = (position, rotation, scale);
    }

    private readonly struct CalibrationRecord
    {
        private readonly string placeId;
        private readonly GeospatialPose pose;
        private readonly Vector3 positionOffset;
        private readonly Vector3 rotationOffset;
        private readonly Vector3 scaleMultiplier;
        private readonly float positionError;
        private readonly float yawError;
        private readonly DateTimeOffset capturedAt;
        public bool IsVerified => !string.IsNullOrEmpty(placeId);

        public CalibrationRecord(string placeId, GeospatialPose pose, Vector3 positionOffset, Vector3 rotationOffset, Vector3 scaleMultiplier, float positionError, float yawError, DateTimeOffset capturedAt)
        {
            this.placeId = placeId;
            this.pose = pose;
            this.positionOffset = positionOffset;
            this.rotationOffset = rotationOffset;
            this.scaleMultiplier = scaleMultiplier;
            this.positionError = positionError;
            this.yawError = yawError;
            this.capturedAt = capturedAt;
        }

        public CalibrationJson ToSerializable() => new()
        {
            encounterId = placeId,
            placementMode = nameof(EncounterPlacementMode.GeospatialFixed),
            anchorType = nameof(GeospatialAnchorType.Terrain),
            latitude = pose.Latitude,
            longitude = pose.Longitude,
            altitudeAboveSurface = 0d,
            eunRotationEuler = pose.EunRotation.eulerAngles,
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
        public string placementMode;
        public string anchorType;
        public double latitude;
        public double longitude;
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
}
