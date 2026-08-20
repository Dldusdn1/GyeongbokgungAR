using System.Collections.Generic;
using UnityEngine;

// Waypoints on this route are walking-path data only.
// Any waypoints assigned in the Editor before real routes are surveyed
// must be entered as clearly marked TEST/PLACEHOLDER data.
[CreateAssetMenu(
    fileName = "NavigationRouteDefinition",
    menuName = "AR Contest/Navigation/Route Definition")]
public sealed class NavigationRouteDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string routeId;

    [Header("Endpoints (must match PlaceCatalog placeId values)")]
    [SerializeField] private string startPlaceId;
    [SerializeField] private string destinationPlaceId;

    [Header("Ordered Waypoints")]
    [SerializeField] private List<NavigationWaypoint> waypoints = new();

    public string RouteId => routeId;
    public string StartPlaceId => startPlaceId;
    public string DestinationPlaceId => destinationPlaceId;
    public IReadOnlyList<NavigationWaypoint> Waypoints => waypoints;

    public bool MatchesEndpoints(string fromPlaceId, string toPlaceId)
    {
        return startPlaceId == fromPlaceId && destinationPlaceId == toPlaceId;
    }

    public NavigationTarget ToNavigationTarget()
    {
        return new NavigationTarget(destinationPlaceId, waypoints);
    }
}
