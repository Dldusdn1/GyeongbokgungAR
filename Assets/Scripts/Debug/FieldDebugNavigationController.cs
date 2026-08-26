using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FieldDebug-only UI adapter. It reads destinations from PlaceCatalog and
/// delegates all navigation state and calculations to the existing pipeline.
/// </summary>
public sealed class FieldDebugNavigationController : MonoBehaviour
{
    [SerializeField] private PlaceCatalog placeCatalog;
    [SerializeField] private NavigationManager navigationManager;
    [SerializeField] private NavigationModeCoordinator coordinator;
    [SerializeField] private TMP_Text navigationText;
    [SerializeField] private TMP_Text selectedPlaceText;
    [SerializeField] private Button[] placeButtons;
    [SerializeField] private Button startButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button copySnapshotButton;

    private IntegrationPlaceDefinition selectedPlace;

    private void Awake()
    {
        navigationManager ??= FindFirstObjectByType<NavigationManager>();
        coordinator ??= FindFirstObjectByType<NavigationModeCoordinator>();
    }

    private void OnEnable()
    {
        if (startButton != null) startButton.onClick.AddListener(BeginNavigation);
        if (cancelButton != null) cancelButton.onClick.AddListener(CancelNavigation);
        if (copySnapshotButton != null) copySnapshotButton.onClick.AddListener(CopySnapshot);
        Refresh();
    }

    private void OnDisable()
    {
        if (startButton != null) startButton.onClick.RemoveListener(BeginNavigation);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelNavigation);
        if (copySnapshotButton != null) copySnapshotButton.onClick.RemoveListener(CopySnapshot);
    }

    private void Update() => Refresh();

    public void SelectPlace(string placeId)
    {
        selectedPlace = FindPlace(placeId);
        Refresh();
    }

    private void BeginNavigation()
    {
        if (selectedPlace == null || coordinator == null) return;

        NavigationWaypoint waypoint = new(
            selectedPlace.PlaceId,
            selectedPlace.DisplayName,
            selectedPlace.Latitude,
            selectedPlace.Longitude,
            selectedPlace.EnterRadiusMeters);
        coordinator.BeginCompassNavigation(
            NavigationTarget.CreateDirectDestination(selectedPlace.PlaceId, waypoint));
    }

    private void CancelNavigation() => coordinator?.CancelNavigation();

    private void CopySnapshot()
    {
        GUIUtility.systemCopyBuffer = BuildSnapshot();
    }

    private void Refresh()
    {
        if (selectedPlaceText != null)
        {
            selectedPlaceText.text = selectedPlace == null
                ? "Selected Place: -"
                : $"Selected Place: {selectedPlace.DisplayName} ({selectedPlace.PlaceId})\n" +
                  $"Target Latitude: {selectedPlace.Latitude:F6}\n" +
                  $"Target Longitude: {selectedPlace.Longitude:F6}";
        }

        if (navigationText != null) navigationText.text = BuildNavigationText();
        if (startButton != null) startButton.interactable = selectedPlace != null && coordinator != null;
        if (cancelButton != null) cancelButton.interactable = coordinator != null && coordinator.Mode == IntegrationMode.Navigation;
    }

    private string BuildNavigationText()
    {
        if (coordinator != null && coordinator.Mode == IntegrationMode.ArrivalReady)
        {
            return "ARRIVAL READY";
        }

        if (navigationManager == null)
        {
            return "Selected Place: -\nNavigation unavailable";
        }

        bool hasMetrics = navigationManager.CurrentWaypointMetrics.IsAvailable;
        bool hasHeading = navigationManager.HasHeading;
        return (selectedPlaceText != null ? string.Empty : BuildSelectedPlaceText() + "\n") +
               $"Distance: {Format(navigationManager.DistanceToCurrentWaypointMeters, hasMetrics, "F1", " m")}\n" +
               $"Target Bearing: {Format(navigationManager.BearingToCurrentWaypointDegrees, hasMetrics, "F1", "°")}\n" +
               $"Current Heading: {Format(navigationManager.HeadingDegrees, hasHeading, "F1", "°")}\n" +
               $"Relative Angle: {Format(navigationManager.RelativeTargetAngleDegrees, navigationManager.HasRelativeTargetAngle, "F1", "°")}\n" +
               $"GPS Accuracy: {Format(navigationManager.HorizontalAccuracy, navigationManager.HasLocation, "F1", " m")}\n" +
               $"Integration Mode: {(coordinator != null ? coordinator.Mode.ToString() : "-")}\n" +
               $"ArrivalReady: {(coordinator != null && coordinator.Mode == IntegrationMode.ArrivalReady ? "YES" : "NO")}";
    }

    private string BuildSnapshot()
    {
        bool hasMetrics = navigationManager != null && navigationManager.CurrentWaypointMetrics.IsAvailable;
        bool hasRelative = navigationManager != null && navigationManager.HasRelativeTargetAngle;
        return "FieldDebug\n" +
               $"SelectedPlace={(selectedPlace != null ? selectedPlace.PlaceId : "-")}\n" +
               $"TargetLatitude={(selectedPlace != null ? selectedPlace.Latitude.ToString("F6", CultureInfo.InvariantCulture) : "-")}\n" +
               $"TargetLongitude={(selectedPlace != null ? selectedPlace.Longitude.ToString("F6", CultureInfo.InvariantCulture) : "-")}\n" +
               $"Distance={FormatInvariant(navigationManager != null ? navigationManager.DistanceToCurrentWaypointMeters : 0d, hasMetrics)}\n" +
               $"TargetBearing={FormatInvariant(navigationManager != null ? navigationManager.BearingToCurrentWaypointDegrees : 0d, hasMetrics)}\n" +
               $"RelativeAngle={FormatInvariant(navigationManager != null ? navigationManager.RelativeTargetAngleDegrees : 0d, hasRelative)}\n" +
               $"NavigationMode={(coordinator != null ? coordinator.Mode.ToString() : "-")}";
    }

    private string BuildSelectedPlaceText() => selectedPlace == null
        ? "Selected Place: -\nTarget Latitude: -\nTarget Longitude: -"
        : $"Selected Place: {selectedPlace.DisplayName} ({selectedPlace.PlaceId})\n" +
          $"Target Latitude: {selectedPlace.Latitude:F6}\nTarget Longitude: {selectedPlace.Longitude:F6}";

    private IntegrationPlaceDefinition FindPlace(string placeId)
    {
        if (placeCatalog?.Places == null) return null;
        foreach (IntegrationPlaceDefinition place in placeCatalog.Places)
        {
            if (place != null && place.PlaceId == placeId) return place;
        }
        return null;
    }

    private static string Format(double value, bool valid, string format, string suffix) =>
        valid && !double.IsNaN(value) && !double.IsInfinity(value)
            ? value.ToString(format, CultureInfo.InvariantCulture) + suffix : "-";

    private static string FormatInvariant(double value, bool valid) =>
        valid && !double.IsNaN(value) && !double.IsInfinity(value)
            ? value.ToString("F3", CultureInfo.InvariantCulture) : "-";
}
