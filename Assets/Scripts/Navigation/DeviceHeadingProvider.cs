using UnityEngine;

// Owns heading source selection only. NavigationManager continues to own
// bearing/relative-angle calculations, while AndroidRotationVectorHeadingBridge
// keeps high-rate sensor callbacks outside Unity's GPS lifecycle.
public sealed class DeviceHeadingProvider : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("TEST Only - Editor Heading")]
    [SerializeField, Range(0f, 360f)] private float testTrueHeadingDegrees;
    [SerializeField] private float testHeadingAccuracyDegrees = 5f;
#endif

    private LocationServiceInitializer locationService;
    private double lastDeclinationLocationTimestamp = double.NaN;
    private HeadingSource lastReportedSource = HeadingSource.None;
    private bool nativeAvailabilityKnown;
    private bool lastNativeAvailable;
    private bool nativeReadyLogged;

    public HeadingReadiness Readiness { get; private set; } =
        HeadingReadiness.NotStarted;

    public HeadingSample CurrentHeading { get; private set; }
    public NativeRotationVectorHeadingSample NativeHeading { get; private set; }
    public HeadingSample UnityCompassHeading { get; private set; }

    public bool HasHeading => CurrentHeading.IsValid;

    private void Awake()
    {
        locationService ??= FindFirstObjectByType<LocationServiceInitializer>();
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        SetReadiness(HeadingReadiness.EditorUnavailable);
#else
#if ENABLE_LEGACY_INPUT_MANAGER
        Input.compass.enabled = true;
#endif
        AndroidRotationVectorHeadingBridge.Start();
        SetReadiness(HeadingReadiness.WaitingForData);
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR
        return;
#else
        UpdateNativeDeclinationFromLatestLocation();
        NativeHeading = AndroidRotationVectorHeadingBridge.ReadLatest();
        ReportNativeAvailabilityChange(NativeHeading.SensorAvailable);

        if (NativeHeading.IsFresh)
        {
            if (!nativeReadyLogged)
            {
                nativeReadyLogged = true;
                Debug.Log("[HEADING] Native rotation vector ready.", this);
            }

            CurrentHeading = new HeadingSample(
                NavigationAngleMath.NormalizeDegrees(NativeHeading.TrueHeadingDegrees),
                NavigationAngleMath.NormalizeDegrees(NativeHeading.TrueHeadingDegrees),
                NavigationAngleMath.NormalizeDegrees(NativeHeading.MagneticHeadingDegrees),
                NativeHeading.SensorAccuracy,
                Time.realtimeSinceStartupAsDouble,
                HeadingSource.NATIVE_ROTATION_VECTOR);
            ReportSourceChange(HeadingSource.NATIVE_ROTATION_VECTOR);
            SetReadiness(HeadingReadiness.Running);
            return;
        }

        UnityCompassHeading = ReadUnityCompassFallback();

        if (UnityCompassHeading.IsValid)
        {
            CurrentHeading = UnityCompassHeading;
            ReportSourceChange(HeadingSource.UNITY_COMPASS_FALLBACK);
            SetReadiness(HeadingReadiness.Running);
            return;
        }

        CurrentHeading = default;
        ReportSourceChange(HeadingSource.None);
        SetReadiness(HeadingReadiness.Unreliable);
#endif
    }

    private void OnDisable()
    {
#if !UNITY_EDITOR
        AndroidRotationVectorHeadingBridge.Stop();
#if ENABLE_LEGACY_INPUT_MANAGER
        Input.compass.enabled = false;
#endif
        CurrentHeading = default;
        NativeHeading = default;
        UnityCompassHeading = default;
        SetReadiness(HeadingReadiness.Stopped);
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("Inject TEST Editor Heading")]
    private void InjectEditorTestHeading()
    {
        if (testHeadingAccuracyDegrees < 0f)
        {
            CurrentHeading = default;
            SetReadiness(HeadingReadiness.Unreliable);
            return;
        }

        CurrentHeading = new HeadingSample(
            NavigationAngleMath.NormalizeDegrees(testTrueHeadingDegrees),
            testHeadingAccuracyDegrees,
            Time.realtimeSinceStartupAsDouble);
        ReportSourceChange(HeadingSource.EDITOR_TEST);
        SetReadiness(HeadingReadiness.Running);
        Debug.Log("[Navigation] TEST Editor heading injected.", this);
    }

    [ContextMenu("Clear TEST Editor Heading")]
    private void ClearEditorTestHeading()
    {
        CurrentHeading = default;
        ReportSourceChange(HeadingSource.None);
        SetReadiness(HeadingReadiness.EditorUnavailable);
    }
#endif

    private void UpdateNativeDeclinationFromLatestLocation()
    {
        locationService ??= FindFirstObjectByType<LocationServiceInitializer>();

        if (locationService == null)
        {
            return;
        }

        GpsLocationSample location = locationService.CurrentLocation;

        if (!location.IsValid || location.Timestamp == lastDeclinationLocationTimestamp)
        {
            return;
        }

        lastDeclinationLocationTimestamp = location.Timestamp;
        AndroidRotationVectorHeadingBridge.UpdateDeclination(location);
    }

    private HeadingSample ReadUnityCompassFallback()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        float accuracy = Input.compass.headingAccuracy;
        float trueHeading = Input.compass.trueHeading;
        float magneticHeading = Input.compass.magneticHeading;
        bool hasTrueHeading = IsFinite(trueHeading);
        bool hasMagneticHeading = IsFinite(magneticHeading);

        if (accuracy < 0f || (!hasMagneticHeading && !hasTrueHeading))
        {
            return default;
        }

        double activeHeading = hasTrueHeading ? trueHeading : magneticHeading;

        return new HeadingSample(
            NavigationAngleMath.NormalizeDegrees(activeHeading),
            hasTrueHeading
                ? NavigationAngleMath.NormalizeDegrees(trueHeading)
                : double.NaN,
            hasMagneticHeading
                ? NavigationAngleMath.NormalizeDegrees(magneticHeading)
                : double.NaN,
            accuracy,
            Time.realtimeSinceStartupAsDouble,
            HeadingSource.UNITY_COMPASS_FALLBACK);
#else
        // The fallback remains available in Legacy/Both input configurations.
        // Input System-only builds must not touch UnityEngine.Input.
        return default;
#endif
    }

    private void ReportNativeAvailabilityChange(bool available)
    {
        if (nativeAvailabilityKnown && lastNativeAvailable == available)
        {
            return;
        }

        nativeAvailabilityKnown = true;
        lastNativeAvailable = available;
        Debug.Log(
            $"[HEADING STATE] Native rotation vector " +
            (available ? "available." : "not available."),
            this);
    }

    private void ReportSourceChange(HeadingSource source)
    {
        if (lastReportedSource == source)
        {
            return;
        }

        Debug.Log(
            $"[HEADING SOURCE] {lastReportedSource} -> {source}",
            this);
        lastReportedSource = source;
    }

    private void SetReadiness(HeadingReadiness readiness)
    {
        if (Readiness == readiness)
        {
            return;
        }

        Debug.Log($"[HEADING STATE] {Readiness} -> {readiness}", this);
        Readiness = readiness;
    }

    private static bool IsFinite(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value);
}
