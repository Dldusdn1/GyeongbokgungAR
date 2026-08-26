using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Adds a standalone field-measurement UI only while the FieldDebug scene is running.
/// The scene asset is deliberately not modified: this overlay is created at runtime.
/// </summary>
public sealed class FieldDebugMeasurementOverlay : MonoBehaviour
{
    private const string FieldDebugSceneName = "FieldDebug";

    private LocationServiceInitializer locationService;
    private DeviceHeadingProvider headingProvider;
    private TMP_Text liveText;
    private TMP_Text capturedText;
    private TMP_Text noticeText;
    private MeasurementSnapshot? lastSnapshot;

    private IEnumerator Start()
    {
        // Let the scene's sensor providers finish Awake/OnEnable before resolving them.
        yield return null;
        locationService = FindFirstObjectByType<LocationServiceInitializer>();
        headingProvider = FindFirstObjectByType<DeviceHeadingProvider>();
        BuildUi();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != FieldDebugSceneName)
        {
            Destroy(gameObject);
            return;
        }

        if (locationService == null)
        {
            locationService = FindFirstObjectByType<LocationServiceInitializer>();
        }

        if (headingProvider == null)
        {
            headingProvider = FindFirstObjectByType<DeviceHeadingProvider>();
        }

        if (liveText != null)
        {
            liveText.text = BuildLiveText(ReadCurrentValues());
        }
    }

    private void BuildUi()
    {
        HideLegacyNavigationUi();

        var canvasObject = new GameObject("FieldDebugMeasurementCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        // Keep the camera/scene context visible for a field screenshot. Legacy
        // UI is still disabled below, so transparency never reveals duplicate UI.
        RectTransform root = CreatePanel(canvasObject.transform, new Color(0.035f, 0.06f, 0.10f, 0.82f));
        Stretch(root, 18f, 18f, 18f, 18f);
        var rootLayout = root.gameObject.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(30, 30, 30, 30);
        rootLayout.spacing = 16;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        CreateText(root, "FIELD DEBUG", 46, FontStyles.Bold, new Color(0.55f, 0.9f, 1f), 68);
        liveText = CreateText(root, string.Empty, 28, FontStyles.Normal, Color.white, 370);
        capturedText = CreateText(root, "[CAPTURED DATA]\n아직 기록된 측정값이 없습니다.", 28, FontStyles.Normal, new Color(1f, 0.92f, 0.65f), 480);
        noticeText = CreateText(root, string.Empty, 24, FontStyles.Normal, new Color(1f, 0.78f, 0.4f), 46);

        CreateButton(root, "현재 측정값 기록", CaptureCurrentValues);
        CreateButton(root, "측정값 클립보드 복사", CopyLastSnapshot);
    }

    // FieldDebug measurement mode is intentionally separate from the existing
    // destination-selection/navigation test UI. Leaving both visible makes a
    // field screenshot ambiguous and causes the two layouts to overlap.
    private static void HideLegacyNavigationUi()
    {
        HideObjectNamed("NavigationArrowPanel");
        HideObjectNamed("ActionPanel");
        HideObjectNamed("Navigation Panel");
        HideObjectNamed("VPS Panel");
    }

    private static void HideObjectNamed(string objectName)
    {
        GameObject target = GameObject.Find(objectName);
        if (target != null)
        {
            target.SetActive(false);
        }
    }

    private void CaptureCurrentValues()
    {
        lastSnapshot = ReadCurrentValues();
        capturedText.text = BuildCapturedText(lastSnapshot.Value);
        noticeText.text = "현재 측정값을 기록했습니다. 아래 값을 스크린샷 또는 복사해 전달하세요.";
    }

    private void CopyLastSnapshot()
    {
        if (!lastSnapshot.HasValue)
        {
            noticeText.text = "먼저 [현재 측정값 기록]을 눌러 측정값을 기록하세요.";
            return;
        }

        GUIUtility.systemCopyBuffer = BuildClipboardText(lastSnapshot.Value);
        noticeText.text = "마지막 기록 측정값을 클립보드에 복사했습니다.";
    }

    private MeasurementSnapshot ReadCurrentValues()
    {
        GpsLocationSample location = locationService != null ? locationService.CurrentLocation : default;
        HeadingSample finalHeading = headingProvider != null ? headingProvider.CurrentHeading : default;
        NativeRotationVectorHeadingSample nativeHeading = headingProvider != null ? headingProvider.NativeHeading : default;

        return new MeasurementSnapshot(
            DateTimeOffset.Now,
            location,
            nativeHeading,
            finalHeading);
    }

    private static string BuildLiveText(MeasurementSnapshot sample)
    {
        return "[LIVE DATA]\n" +
               "[LIVE GPS]\n" +
               $"Latitude: {Format(sample.Location.Latitude, sample.Location.IsValid, "F6")}\n" +
               $"Longitude: {Format(sample.Location.Longitude, sample.Location.IsValid, "F6")}\n" +
               $"Altitude: {Format(sample.Location.Altitude, sample.Location.IsValid, "F1", " m")}\n" +
               $"Horizontal Accuracy: {Format(sample.Location.HorizontalAccuracy, sample.Location.IsValid, "F1", " m")}\n" +
               $"GPS Timestamp: {Format(sample.Location.Timestamp, sample.Location.IsValid, "F3")}\n\n" +
               "[LIVE DIRECTION]\n" +
               $"Native Magnetic Heading: {Format(sample.NativeHeading.MagneticHeadingDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Declination: {Format(sample.NativeHeading.DeclinationDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Native True Heading: {Format(sample.NativeHeading.TrueHeadingDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Final True Heading: {Format(sample.FinalHeading.TrueHeadingDegrees, sample.FinalHeading.IsValid, "F1", "°")}\n" +
               $"Heading Source: {(sample.FinalHeading.IsValid ? sample.FinalHeading.Source.ToString() : "-")}";
    }

    private static string BuildCapturedText(MeasurementSnapshot sample)
    {
        return "[CAPTURED DATA]\n" +
               $"Captured At: {sample.CapturedAt:yyyy-MM-dd HH:mm:ss zzz}\n" +
               $"Latitude: {Format(sample.Location.Latitude, sample.Location.IsValid, "F6")}\n" +
               $"Longitude: {Format(sample.Location.Longitude, sample.Location.IsValid, "F6")}\n" +
               $"Altitude: {Format(sample.Location.Altitude, sample.Location.IsValid, "F1", " m")}\n" +
               $"Horizontal Accuracy: {Format(sample.Location.HorizontalAccuracy, sample.Location.IsValid, "F1", " m")}\n" +
               $"GPS Timestamp: {Format(sample.Location.Timestamp, sample.Location.IsValid, "F3")}\n" +
               $"Magnetic Heading: {Format(sample.NativeHeading.MagneticHeadingDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Declination: {Format(sample.NativeHeading.DeclinationDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Native True Heading: {Format(sample.NativeHeading.TrueHeadingDegrees, sample.HasNativeHeading, "F1", "°")}\n" +
               $"Final True Heading: {Format(sample.FinalHeading.TrueHeadingDegrees, sample.FinalHeading.IsValid, "F1", "°")}\n" +
               $"Heading Source: {(sample.FinalHeading.IsValid ? sample.FinalHeading.Source.ToString() : "-")}";
    }

    private static string BuildClipboardText(MeasurementSnapshot sample)
    {
        return "FieldDebug\n" +
               $"CapturedAt={sample.CapturedAt:O}\n" +
               $"Latitude={Format(sample.Location.Latitude, sample.Location.IsValid, "F6")}\n" +
               $"Longitude={Format(sample.Location.Longitude, sample.Location.IsValid, "F6")}\n" +
               $"Altitude={Format(sample.Location.Altitude, sample.Location.IsValid, "F1")}\n" +
               $"HorizontalAccuracy={Format(sample.Location.HorizontalAccuracy, sample.Location.IsValid, "F1")}\n" +
               $"GpsTimestamp={Format(sample.Location.Timestamp, sample.Location.IsValid, "F3")}\n" +
               $"MagneticHeading={Format(sample.NativeHeading.MagneticHeadingDegrees, sample.HasNativeHeading, "F1")}\n" +
               $"Declination={Format(sample.NativeHeading.DeclinationDegrees, sample.HasNativeHeading, "F1")}\n" +
               $"NativeTrueHeading={Format(sample.NativeHeading.TrueHeadingDegrees, sample.HasNativeHeading, "F1")}\n" +
               $"TrueHeading={Format(sample.FinalHeading.TrueHeadingDegrees, sample.FinalHeading.IsValid, "F1")}\n" +
               $"HeadingSource={(sample.FinalHeading.IsValid ? sample.FinalHeading.Source.ToString() : "-")}";
    }

    private static string Format(double value, bool isAvailable, string format, string suffix = "")
    {
        return isAvailable && !double.IsNaN(value) && !double.IsInfinity(value)
            ? value.ToString(format, CultureInfo.InvariantCulture) + suffix
            : "-";
    }

    private static RectTransform CreatePanel(Transform parent, Color color)
    {
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel.GetComponent<RectTransform>();
    }

    private static TMP_Text CreateText(Transform parent, string value, float fontSize, FontStyles style, Color color, float preferredHeight)
    {
        var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableWordWrapping = true;
        textObject.GetComponent<LayoutElement>().preferredHeight = preferredHeight;
        return text;
    }

    private static void CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform buttonTransform = CreatePanel(parent, new Color(0.10f, 0.40f, 0.62f, 1f));
        buttonTransform.name = label;
        var layout = buttonTransform.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 82;
        Button button = buttonTransform.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonTransform.GetComponent<Image>();
        button.onClick.AddListener(onClick);

        TMP_Text buttonText = CreateText(buttonTransform, label, 28, FontStyles.Bold, Color.white, 0);
        RectTransform textTransform = buttonText.rectTransform;
        textTransform.anchorMin = Vector2.zero;
        textTransform.anchorMax = Vector2.one;
        textTransform.offsetMin = Vector2.zero;
        textTransform.offsetMax = Vector2.zero;
        textTransform.pivot = new Vector2(0.5f, 0.5f);
        buttonText.alignment = TextAlignmentOptions.Center;
        Destroy(buttonText.GetComponent<LayoutElement>());
    }

    private static void Stretch(RectTransform transform, float left, float bottom, float right, float top)
    {
        transform.anchorMin = Vector2.zero;
        transform.anchorMax = Vector2.one;
        transform.offsetMin = new Vector2(left, bottom);
        transform.offsetMax = new Vector2(-right, -top);
    }

    private readonly struct MeasurementSnapshot
    {
        public MeasurementSnapshot(
            DateTimeOffset capturedAt,
            GpsLocationSample location,
            NativeRotationVectorHeadingSample nativeHeading,
            HeadingSample finalHeading)
        {
            CapturedAt = capturedAt;
            Location = location;
            NativeHeading = nativeHeading;
            FinalHeading = finalHeading;
        }

        public DateTimeOffset CapturedAt { get; }
        public GpsLocationSample Location { get; }
        public NativeRotationVectorHeadingSample NativeHeading { get; }
        public HeadingSample FinalHeading { get; }
        public bool HasNativeHeading => NativeHeading.HasHeading;
    }
}
