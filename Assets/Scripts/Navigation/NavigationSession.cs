using System.Collections.Generic;

// Pure state container for an in-progress navigation attempt.
// Holds no GPS/Compass/UI dependencies; owned and mutated by NavigationManager.
public sealed class NavigationSession
{
    public string DestinationPlaceId { get; private set; }
    public NavigationTarget ActiveTarget { get; private set; }
    public NavigationRouteDefinition ActiveRoute { get; private set; }
    public int CurrentWaypointIndex { get; private set; } = -1;
    public bool IsCompleted { get; private set; }

    public bool IsActive => ActiveTarget != null && !IsCompleted && CurrentWaypoint != null;

    public NavigationWaypoint CurrentWaypoint
    {
        get
        {
            if (ActiveTarget == null || CurrentWaypointIndex < 0)
            {
                return null;
            }

            IReadOnlyList<NavigationWaypoint> waypoints = ActiveTarget.Waypoints;

            if (waypoints == null || CurrentWaypointIndex >= waypoints.Count)
            {
                return null;
            }

            return waypoints[CurrentWaypointIndex];
        }
    }

    public void Begin(NavigationTarget target, NavigationRouteDefinition sourceRoute = null)
    {
        DestinationPlaceId = target != null ? target.DestinationPlaceId : null;
        ActiveTarget = target;
        ActiveRoute = sourceRoute;
        CurrentWaypointIndex = target != null && target.Waypoints.Count > 0 ? 0 : -1;
        IsCompleted = false;
    }

    public void Clear()
    {
        DestinationPlaceId = null;
        ActiveTarget = null;
        ActiveRoute = null;
        CurrentWaypointIndex = -1;
        IsCompleted = false;
    }

    // Production progression API. The caller decides when the current GPS
    // sample is trustworthy enough to invoke it.
    public NavigationWaypointProgression AdvanceCurrentWaypoint()
    {
        if (!IsActive || ActiveTarget.Waypoints == null)
        {
            return NavigationWaypointProgression.None;
        }

        int nextIndex = CurrentWaypointIndex + 1;

        if (nextIndex < ActiveTarget.Waypoints.Count)
        {
            CurrentWaypointIndex = nextIndex;
            return NavigationWaypointProgression.Advanced;
        }

        CurrentWaypointIndex = -1;
        IsCompleted = true;
        return NavigationWaypointProgression.DestinationReached;
    }

}
