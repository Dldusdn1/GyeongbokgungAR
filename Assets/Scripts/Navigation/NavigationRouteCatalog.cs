using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NavigationRouteCatalog",
    menuName = "AR Contest/Navigation/Route Catalog")]
public sealed class NavigationRouteCatalog : ScriptableObject
{
    [SerializeField] private List<NavigationRouteDefinition> routes = new();

    public IReadOnlyList<NavigationRouteDefinition> Routes => routes;

    public NavigationRouteDefinition FindRoute(string startPlaceId, string destinationPlaceId)
    {
        if (routes == null)
        {
            return null;
        }

        for (int i = 0; i < routes.Count; i++)
        {
            NavigationRouteDefinition route = routes[i];

            if (route != null && route.MatchesEndpoints(startPlaceId, destinationPlaceId))
            {
                return route;
            }
        }

        return null;
    }
}
