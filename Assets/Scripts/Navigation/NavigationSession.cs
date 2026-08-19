using System.Collections.Generic;

// Pure state container for an in-progress navigation attempt.
// Holds no GPS/Compass/UI dependencies; owned and mutated by NavigationManager.
public sealed class NavigationSession
{
    public string DestinationPlaceId { get; private set; }
    public NavigationRouteDefinition ActiveRoute { get; private set; }
    public int CurrentWaypointIndex { get; private set; } = -1;
    public bool IsCompleted { get; private set; }

    public bool IsActive => ActiveRoute != null && !IsCompleted && CurrentWaypoint != null;

    public NavigationWaypoint CurrentWaypoint
    {
        get
        {
            if (ActiveRoute == null || CurrentWaypointIndex < 0)
            {
                return null;
            }

            IReadOnlyList<NavigationWaypoint> waypoints = ActiveRoute.Waypoints;

            if (waypoints == null || CurrentWaypointIndex >= waypoints.Count)
            {
                return null;
            }

            return waypoints[CurrentWaypointIndex];
        }
    }

    public void Begin(string destinationPlaceId, NavigationRouteDefinition route)
    {
        DestinationPlaceId = destinationPlaceId;
        ActiveRoute = route;
        CurrentWaypointIndex = route.Waypoints != null && route.Waypoints.Count > 0 ? 0 : -1;
        IsCompleted = false;
    }

    public void Clear()
    {
        DestinationPlaceId = null;
        ActiveRoute = null;
        CurrentWaypointIndex = -1;
        IsCompleted = false;
    }

    // Production progression API. The caller decides when the current GPS
    // sample is trustworthy enough to invoke it.
    public NavigationWaypointProgression AdvanceCurrentWaypoint()
    {
        if (!IsActive || ActiveRoute.Waypoints == null)
        {
            return NavigationWaypointProgression.None;
        }

        int nextIndex = CurrentWaypointIndex + 1;

        if (nextIndex < ActiveRoute.Waypoints.Count)
        {
            CurrentWaypointIndex = nextIndex;
            return NavigationWaypointProgression.Advanced;
        }

        CurrentWaypointIndex = -1;
        IsCompleted = true;
        return NavigationWaypointProgression.DestinationReached;
    }

}
