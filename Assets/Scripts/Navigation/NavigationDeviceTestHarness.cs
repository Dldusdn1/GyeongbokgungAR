using TMPro;
using UnityEngine;
using UnityEngine.UI;

// TEST_ONLY Android verification harness. It owns no GPS, compass, or
// navigation calculations; it only captures NavigationManager's live sample
// and submits a runtime-only direct target to the production coordinator.
public sealed class NavigationDeviceTestHarness : MonoBehaviour
{
    private const string TestDestinationId = "TEST_ONLY_SAVED_LOCATION";

    [Header("Existing Navigation Pipeline")]
    [SerializeField] private NavigationManager navigationManager;
    [SerializeField] private NavigationModeCoordinator coordinator;

    [Header("TEST Only Destination")]
    [SerializeField, Min(1f)] private float testArrivalRadiusMeters = 15f;

    [Header("TEST Only UI")]
    [SerializeField] private TMP_Text diagnosticsText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button saveCurrentPositionButton;
    [SerializeField] private Button startNavigationButton;
    [SerializeField] private Button cancelNavigationButton;

    private SavedTestDestination savedDestination;
    private string transientStatus = "TEST: GPS 신호를 확인 중입니다.";

    public bool HasSavedTestDestination => savedDestination.IsValid;
    public float TestArrivalRadiusMeters => Mathf.Max(1f, testArrivalRadiusMeters);

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
        coordinator ??= FindFirstObjectByType<NavigationModeCoordinator>();
    }

    private void OnEnable()
    {
        if (saveCurrentPositionButton != null)
        {
            saveCurrentPositionButton.onClick.AddListener(SaveCurrentPositionAsTestDestination);
        }

        if (startNavigationButton != null)
        {
            startNavigationButton.onClick.AddListener(StartNavigationToSavedTestDestination);
        }

        if (cancelNavigationButton != null)
        {
            cancelNavigationButton.onClick.AddListener(CancelNavigation);
        }
    }

    private void OnDisable()
    {
        if (saveCurrentPositionButton != null)
        {
            saveCurrentPositionButton.onClick.RemoveListener(SaveCurrentPositionAsTestDestination);
        }

        if (startNavigationButton != null)
        {
            startNavigationButton.onClick.RemoveListener(StartNavigationToSavedTestDestination);
        }

        if (cancelNavigationButton != null)
        {
            cancelNavigationButton.onClick.RemoveListener(CancelNavigation);
        }
    }

    private void Update() => RefreshPresentation();

    public void SaveCurrentPositionAsTestDestination()
    {
        if (navigationManager == null || !navigationManager.HasLocation)
        {
            transientStatus = "TEST: GPS 신호를 확인 중입니다. 저장할 수 없습니다.";
            return;
        }

        savedDestination = new SavedTestDestination(
            navigationManager.CurrentLatitude,
            navigationManager.CurrentLongitude,
            navigationManager.HorizontalAccuracy,
            navigationManager.LocationTimestamp);
        transientStatus = "TEST 목적지를 현재 위치로 저장했습니다.";
    }

    public void StartNavigationToSavedTestDestination()
    {
        if (!savedDestination.IsValid)
        {
            transientStatus = "TEST: 저장된 목적지가 없습니다. 먼저 현재 위치를 저장하세요.";
            return;
        }

        if (coordinator == null)
        {
            transientStatus = "TEST: NavigationModeCoordinator를 찾을 수 없습니다.";
            return;
        }

        NavigationWaypoint waypoint = new(
            TestDestinationId,
            "TEST ONLY Saved Location",
            savedDestination.Latitude,
            savedDestination.Longitude,
            TestArrivalRadiusMeters);
        NavigationTarget target = NavigationTarget.CreateDirectDestination(
            TestDestinationId,
            waypoint);

        transientStatus = coordinator.BeginCompassNavigation(target)
            ? "TEST navigation started."
            : "TEST: navigation을 시작할 수 없습니다.";
    }

    public void CancelNavigation()
    {
        coordinator?.CancelNavigation();
        transientStatus = "TEST navigation cancelled. Saved destination is retained.";
    }

    private void RefreshPresentation()
    {
        if (diagnosticsText != null)
        {
            diagnosticsText.text = BuildDiagnostics();
        }

        if (statusText != null)
        {
            statusText.text = BuildStatus();
        }

        if (saveCurrentPositionButton != null)
        {
            saveCurrentPositionButton.interactable =
                navigationManager != null && navigationManager.HasLocation;
        }

        if (startNavigationButton != null)
        {
            startNavigationButton.interactable = savedDestination.IsValid;
        }
    }

    private string BuildDiagnostics()
    {
        if (navigationManager == null)
        {
            return "TEST ONLY NAVIGATION HARNESS\nNavigationManager unavailable";
        }

        string currentGps = navigationManager.HasLocation
            ? $"[CURRENT GPS]\nLatitude {navigationManager.CurrentLatitude:F6}\nLongitude {navigationManager.CurrentLongitude:F6}\nAccuracy {navigationManager.HorizontalAccuracy:F1} m\nTimestamp {navigationManager.LocationTimestamp:F0}"
            : "Current GPS\nUnavailable";
        string savedGps = savedDestination.IsValid
            ? $"[DESTINATION]\nSaved {savedDestination.Latitude:F6}, {savedDestination.Longitude:F6}\nCaptured accuracy {savedDestination.HorizontalAccuracy:F1} m\nRadius {TestArrivalRadiusMeters:F0} m\n{BuildNavigationDiagnostics()}"
            : "[DESTINATION]\nNot saved\nNo active target";
        NativeRotationVectorHeadingSample native = navigationManager.NativeHeading;
        HeadingSample unityCompass = navigationManager.UnityCompassHeading;
        string finalHeading = navigationManager.HasHeading
            ? FormatDegrees(navigationManager.HeadingDegrees)
            : "Unavailable";
        string heading =
            $"[COMPASS / NATIVE]\nNative available {native.SensorAvailable}\nNative magnetic {FormatDegrees(native.MagneticHeadingDegrees)}\nDeclination {FormatDegrees(native.DeclinationDegrees)}\nNative true {FormatDegrees(native.TrueHeadingDegrees)}\nNative accuracy {native.SensorAccuracy}\nNative age {native.LastUpdateAgeMilliseconds} ms\nUnity magnetic {FormatDegrees(unityCompass.MagneticHeadingDegrees)}\nUnity true {FormatDegrees(unityCompass.TrueHeadingDegrees)}\nFinal heading {finalHeading}\nSource {navigationManager.HeadingSource}\nReadiness {navigationManager.HeadingState}\nRelative {FormatRelativeDirection()}";
        string mode = coordinator != null ? coordinator.Mode.ToString() : "Coordinator unavailable";

        return $"TEST ONLY COMPASS NAVIGATION\n\n{currentGps}\n\n{savedGps}\n\n{heading}\n\n[NAVIGATION]\nMode {mode}";
    }

    private string BuildNavigationDiagnostics()
    {
        return navigationManager.CurrentWaypointMetrics.IsAvailable
            ? $"Distance {NavigationHudPresenter.FormatDistance(navigationManager.DistanceToCurrentWaypointMeters)}\nTarget bearing {navigationManager.BearingToCurrentWaypointDegrees:F1}°"
            : "No active target";
    }

    private static string FormatDegrees(double degrees) =>
        double.IsNaN(degrees) || double.IsInfinity(degrees)
            ? "Unavailable"
            : $"{degrees:F1}°";

    private string FormatRelativeDirection()
    {
        return navigationManager.HasRelativeTargetAngle
            ? $"{navigationManager.RelativeTargetAngleDegrees:F1}°"
            : "Unavailable";
    }

    private string BuildStatus()
    {
        if (coordinator != null && coordinator.Mode == IntegrationMode.ArrivalReady)
        {
            return "TEST ARRIVAL READY";
        }

        if (navigationManager == null || !navigationManager.HasLocation)
        {
            return "GPS 신호를 확인 중입니다.";
        }

        if (coordinator != null && coordinator.Mode == IntegrationMode.Navigation &&
            !navigationManager.HasHeading)
        {
            return "나침반 신호를 확인 중입니다. 기기를 천천히 움직여 주세요.";
        }

        return transientStatus;
    }

    private readonly struct SavedTestDestination
    {
        public readonly double Latitude;
        public readonly double Longitude;
        public readonly float HorizontalAccuracy;
        public readonly double Timestamp;
        public readonly bool IsValid;

        public SavedTestDestination(
            double latitude,
            double longitude,
            float horizontalAccuracy,
            double timestamp)
        {
            Latitude = latitude;
            Longitude = longitude;
            HorizontalAccuracy = horizontalAccuracy;
            Timestamp = timestamp;
            IsValid = true;
        }
    }
}
