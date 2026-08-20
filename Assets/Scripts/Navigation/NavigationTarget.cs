using System;
using System.Collections.Generic;

// Source-agnostic navigation input. A target may be created from a direct
// destination, the legacy route catalog, or a future native-map route.
public sealed class NavigationTarget
{
    private readonly List<NavigationWaypoint> waypoints;

    public string DestinationPlaceId { get; }
    public IReadOnlyList<NavigationWaypoint> Waypoints => waypoints;
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(DestinationPlaceId) &&
        waypoints.Count > 0;

    public NavigationTarget(
        string destinationPlaceId,
        IEnumerable<NavigationWaypoint> orderedWaypoints)
    {
        DestinationPlaceId = destinationPlaceId;
        waypoints = orderedWaypoints != null
            ? new List<NavigationWaypoint>(orderedWaypoints)
            : new List<NavigationWaypoint>();
    }

    public static NavigationTarget CreateDirectDestination(
        string destinationPlaceId,
        NavigationWaypoint arrivalWaypoint)
    {
        if (arrivalWaypoint == null)
        {
            throw new ArgumentNullException(nameof(arrivalWaypoint));
        }

        return new NavigationTarget(destinationPlaceId, new[] { arrivalWaypoint });
    }
}
