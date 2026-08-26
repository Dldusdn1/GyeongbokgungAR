using System;
using System.Collections.Generic;
using UnityEngine;

// Owns route/session state and consumes location snapshots from the existing
// location-service initializer. Compass, arrival policy, UI, and VPS handoff
// remain outside this Phase 2 scope.
public sealed class NavigationManager : MonoBehaviour
{
    [Header("Data Sources")]
    [SerializeField] private PlaceCatalog placeCatalog;
    [SerializeField] private NavigationRouteCatalog routeCatalog;
    [SerializeField] private LocationServiceInitializer locationService;
    [SerializeField] private DeviceHeadingProvider headingProvider;

    [Header("Waypoint Arrival")]
    [SerializeField] private GpsArrivalPolicy gpsArrivalPolicy = new();

#if UNITY_EDITOR
    [Header("TEST Only - Editor Location")]
    [SerializeField] private double testLatitude;
    [SerializeField] private double testLongitude;
    [SerializeField] private float testHorizontalAccuracyMeters = 5f;
#endif

    private readonly NavigationSession session = new();
    private GpsLocationSample editorTestLocation;
    private NavigationWaypointMetrics currentWaypointMetrics =
        NavigationWaypointMetrics.NotAvailable;
    private NavigationRelativeDirection relativeTargetDirection =
        NavigationRelativeDirection.NotAvailable;
    private GpsArrivalReadiness gpsArrivalReadiness =
        GpsArrivalReadiness.LocationUnavailable;

    public bool IsNavigating => session.IsActive;
    public PlaceCatalog PlaceCatalog => placeCatalog;
    public bool NavigationCompleted => session.IsCompleted;
    public string DestinationPlaceId => session.DestinationPlaceId;
    public string DestinationDisplayName
    {
        get
        {
            IntegrationPlaceDefinition place = FindPlace(session.DestinationPlaceId);
            return place != null && !string.IsNullOrWhiteSpace(place.DisplayName)
                ? place.DisplayName
                : session.DestinationPlaceId;
        }
    }
    public string SelectedDestinationPlaceId => session.DestinationPlaceId;
    public NavigationRouteDefinition ActiveRoute => session.ActiveRoute;
    public NavigationTarget ActiveTarget => session.ActiveTarget;
    public NavigationWaypoint CurrentWaypoint => session.CurrentWaypoint;
    public int CurrentWaypointIndex => session.CurrentWaypointIndex;
    public bool HasLocation => GetCurrentLocation().IsValid;
    public double CurrentLatitude => GetCurrentLocation().Latitude;
    public double CurrentLongitude => GetCurrentLocation().Longitude;
    public float HorizontalAccuracy => GetCurrentLocation().HorizontalAccuracy;
    public double LocationTimestamp => GetCurrentLocation().Timestamp;
    public GpsArrivalReadiness GpsArrivalReadiness => gpsArrivalReadiness;
    public bool IsLocationSuitableForArrival =>
        gpsArrivalReadiness == GpsArrivalReadiness.SuitableForArrival;
    public GpsLocationReadiness LocationReadiness =>
        locationService != null
            ? locationService.Readiness
            : GpsLocationReadiness.NotStarted;
    public NavigationWaypointMetrics CurrentWaypointMetrics => currentWaypointMetrics;
    public double DistanceToCurrentWaypointMeters => currentWaypointMetrics.DistanceMeters;
    public double BearingToCurrentWaypointDegrees => currentWaypointMetrics.InitialBearingDegrees;
    public bool HasHeading => GetCurrentHeading().IsValid;
    public double HeadingDegrees => GetCurrentHeading().HeadingDegrees;
    public double TrueHeadingDegrees => GetCurrentHeading().TrueHeadingDegrees;
    public double MagneticHeadingDegrees => GetCurrentHeading().MagneticHeadingDegrees;
    public float HeadingAccuracyDegrees => GetCurrentHeading().HeadingAccuracyDegrees;
    public double HeadingTimestamp => GetCurrentHeading().Timestamp;
    public HeadingSource HeadingSource => GetCurrentHeading().Source;
    public NativeRotationVectorHeadingSample NativeHeading =>
        headingProvider != null ? headingProvider.NativeHeading : default;
    public HeadingSample UnityCompassHeading =>
        headingProvider != null ? headingProvider.UnityCompassHeading : default;
    public HeadingReadiness HeadingState =>
        headingProvider != null
            ? headingProvider.Readiness
            : HeadingReadiness.NotStarted;
    public NavigationRelativeDirection RelativeTargetDirection => relativeTargetDirection;
    public bool HasRelativeTargetAngle => relativeTargetDirection.IsAvailable;
    public double RelativeTargetAngleDegrees => relativeTargetDirection.AngleDegrees;

    public event Action<string> DestinationReached;

    private void Awake()
    {
        locationService ??= FindFirstObjectByType<LocationServiceInitializer>();
        headingProvider ??= FindFirstObjectByType<DeviceHeadingProvider>();
    }

    private void Update()
    {
        RecalculateCurrentWaypointMetrics();
        RecalculateGpsArrivalReadiness();
        TryAdvanceWaypointFromArrival();
        RecalculateRelativeTargetDirection();
    }

    public bool StartNavigation(string startPlaceId, string destinationPlaceId)
    {
        if (placeCatalog == null || routeCatalog == null)
        {
            Debug.LogWarning(
                "[NavigationManager] Place catalog or route catalog is not assigned.",
                this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(startPlaceId) ||
            string.IsNullOrWhiteSpace(destinationPlaceId))
        {
            Debug.LogWarning(
                "[NavigationManager] Start or destination place id is empty.",
                this);
            return false;
        }

        if (FindPlace(destinationPlaceId) == null)
        {
            Debug.LogWarning(
                $"[NavigationManager] Unknown destination place id '{destinationPlaceId}'.",
                this);
            return false;
        }

        NavigationRouteDefinition route =
            routeCatalog.FindRoute(startPlaceId, destinationPlaceId);

        if (route == null)
        {
            Debug.LogWarning(
                $"[NavigationManager] No route found from '{startPlaceId}' to '{destinationPlaceId}'.",
                this);
            return false;
        }

        if (route.Waypoints == null || route.Waypoints.Count == 0)
        {
            Debug.LogWarning(
                $"[NavigationManager] Route '{route.RouteId}' has no waypoints.",
                this);
            return false;
        }

        return StartNavigation(route.ToNavigationTarget(), route);
    }

    // Core start path. It accepts source-agnostic waypoints, so direct compass
    // destinations and future map routes do not depend on RouteCatalog.
    public bool StartNavigation(NavigationTarget target)
    {
        return StartNavigation(target, null);
    }

    private bool StartNavigation(
        NavigationTarget target,
        NavigationRouteDefinition sourceRoute)
    {
        if (target == null || !target.IsValid)
        {
            Debug.LogWarning("[NavigationManager] Navigation target is invalid.", this);
            return false;
        }

        for (int i = 0; i < target.Waypoints.Count; i++)
        {
            if (target.Waypoints[i] == null)
            {
                Debug.LogWarning("[NavigationManager] Navigation target contains a null waypoint.", this);
                return false;
            }
        }

        session.Begin(target, sourceRoute);
        NavigationWaypoint arrivalTarget = target.Waypoints[target.Waypoints.Count - 1];
        IntegrationPlaceDefinition configuredPlace = FindPlace(target.DestinationPlaceId);
        Debug.Log(
            $"[Navigation] placeId={target.DestinationPlaceId}\n" +
            $"[Navigation] arrivalTarget=({arrivalTarget.Latitude:F6}, {arrivalTarget.Longitude:F6})\n" +
            (configuredPlace != null
                ? $"[VPS] configuredScanPoint=({configuredPlace.Latitude:F6}, {configuredPlace.Longitude:F6})"
                : "[VPS] configuredScanPoint=<no PlaceCatalog entry>"),
            this);
        RecalculateCurrentWaypointMetrics();
        RecalculateGpsArrivalReadiness();
        RecalculateRelativeTargetDirection();
        return true;
    }

    public void CancelNavigation()
    {
        session.Clear();
        currentWaypointMetrics = NavigationWaypointMetrics.NotAvailable;
        relativeTargetDirection = NavigationRelativeDirection.NotAvailable;
    }

    public void AdvanceToNextWaypointForDebug()
    {
        NavigationWaypoint reachedWaypoint = session.CurrentWaypoint;
        HandleWaypointProgression(
            reachedWaypoint,
            session.AdvanceCurrentWaypoint());
    }

    [ContextMenu("Log Navigation Diagnostics")]
    public void LogNavigationDiagnostics()
    {
        GpsLocationSample location = GetCurrentLocation();
        HeadingSample heading = GetCurrentHeading();
        NavigationWaypoint waypoint = session.CurrentWaypoint;

        Debug.Log(
            "[Navigation] Diagnostics\n" +
            $"Location={location.IsValid}, " +
            $"lat={location.Latitude:F6}, lon={location.Longitude:F6}, " +
            $"accuracy={location.HorizontalAccuracy:F1}m, " +
            $"arrivalReadiness={gpsArrivalReadiness}\n" +
            $"Waypoint={(waypoint != null ? waypoint.WaypointId : "<none>")}\n" +
            $"Target={currentWaypointMetrics.IsAvailable}, " +
            $"distance={currentWaypointMetrics.DistanceMeters:F1}m, " +
            $"bearing={currentWaypointMetrics.InitialBearingDegrees:F1}°\n" +
            $"Heading={heading.IsValid}, active={heading.HeadingDegrees:F1}°, " +
            $"true={heading.TrueHeadingDegrees:F1}°, " +
            $"magnetic={heading.MagneticHeadingDegrees:F1}°, " +
            $"source={heading.Source}, accuracy={heading.HeadingAccuracyDegrees:F1}°\n" +
            $"Relative={relativeTargetDirection.IsAvailable}, " +
            $"angle={relativeTargetDirection.AngleDegrees:F1}°\n" +
            $"Completed={session.IsCompleted}, " +
            $"destination={session.DestinationPlaceId ?? "<none>"}",
            this);
    }

#if UNITY_EDITOR
    [ContextMenu("Inject TEST Editor Location")]
    private void InjectEditorTestLocation()
    {
        editorTestLocation = new GpsLocationSample(
            testLatitude,
            testLongitude,
            testHorizontalAccuracyMeters,
            Time.realtimeSinceStartupAsDouble);
        Debug.Log("[Navigation] TEST Editor location injected.", this);
    }

    [ContextMenu("Clear TEST Editor Location")]
    private void ClearEditorTestLocation()
    {
        editorTestLocation = default;
    }
#endif

    private GpsLocationSample GetCurrentLocation()
    {
#if UNITY_EDITOR
        if (editorTestLocation.IsValid)
        {
            return editorTestLocation;
        }
#endif

        return locationService != null
            ? locationService.CurrentLocation
            : default;
    }

    private void RecalculateCurrentWaypointMetrics()
    {
        GpsLocationSample location = GetCurrentLocation();
        NavigationWaypoint waypoint = session.CurrentWaypoint;

        if (!location.IsValid || waypoint == null)
        {
            currentWaypointMetrics = NavigationWaypointMetrics.NotAvailable;
            return;
        }

        currentWaypointMetrics = new NavigationWaypointMetrics(
            true,
            NavigationGeoMath.HaversineDistanceMeters(
                location.Latitude,
                location.Longitude,
                waypoint.Latitude,
                waypoint.Longitude),
            NavigationGeoMath.InitialBearingDegrees(
                location.Latitude,
                location.Longitude,
                waypoint.Latitude,
                waypoint.Longitude));
    }

    private void RecalculateGpsArrivalReadiness()
    {
        gpsArrivalPolicy ??= new GpsArrivalPolicy();
        gpsArrivalReadiness = gpsArrivalPolicy.Evaluate(GetCurrentLocation());
    }

    private void TryAdvanceWaypointFromArrival()
    {
        if (!currentWaypointMetrics.IsAvailable ||
            !IsLocationSuitableForArrival ||
            session.CurrentWaypoint == null)
        {
            return;
        }

        NavigationWaypoint reachedWaypoint = session.CurrentWaypoint;

        if (currentWaypointMetrics.DistanceMeters > reachedWaypoint.ArrivalRadiusMeters)
        {
            return;
        }

        HandleWaypointProgression(
            reachedWaypoint,
            session.AdvanceCurrentWaypoint());
    }

    private void HandleWaypointProgression(
        NavigationWaypoint reachedWaypoint,
        NavigationWaypointProgression progression)
    {

        if (progression == NavigationWaypointProgression.Advanced)
        {
            Debug.Log(
                $"[Navigation] Waypoint reached: {reachedWaypoint.WaypointId}. " +
                $"Advancing to {session.CurrentWaypoint.WaypointId}.",
                this);
            RecalculateCurrentWaypointMetrics();
            RecalculateGpsArrivalReadiness();
            return;
        }

        if (progression == NavigationWaypointProgression.DestinationReached)
        {
            string destinationPlaceId = session.DestinationPlaceId;
            Debug.Log(
                $"[Navigation] Destination reached: {destinationPlaceId}.",
                this);
            currentWaypointMetrics = NavigationWaypointMetrics.NotAvailable;
            relativeTargetDirection = NavigationRelativeDirection.NotAvailable;
            DestinationReached?.Invoke(destinationPlaceId);
        }
    }

    private HeadingSample GetCurrentHeading()
    {
        return headingProvider != null
            ? headingProvider.CurrentHeading
            : default;
    }

    private void RecalculateRelativeTargetDirection()
    {
        HeadingSample heading = GetCurrentHeading();

        if (!currentWaypointMetrics.IsAvailable || !heading.IsValid)
        {
            relativeTargetDirection = NavigationRelativeDirection.NotAvailable;
            return;
        }

        relativeTargetDirection = new NavigationRelativeDirection(
            true,
            NavigationAngleMath.SignedShortestDifferenceDegrees(
                heading.HeadingDegrees,
                currentWaypointMetrics.InitialBearingDegrees));
    }

    private IntegrationPlaceDefinition FindPlace(string placeId)
    {
        if (placeCatalog == null || string.IsNullOrWhiteSpace(placeId))
        {
            return null;
        }

        IReadOnlyList<IntegrationPlaceDefinition> places = placeCatalog.Places;

        if (places == null)
        {
            return null;
        }

        for (int i = 0; i < places.Count; i++)
        {
            if (places[i] != null && places[i].PlaceId == placeId)
            {
                return places[i];
            }
        }

        return null;
    }
}
