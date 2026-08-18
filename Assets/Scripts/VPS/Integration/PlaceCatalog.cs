using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class IntegrationPlaceDefinition
{
    [SerializeField] private bool locationEnabled = true;
    [SerializeField] private string placeId;
    [SerializeField] private string displayName;
    [SerializeField] private double latitude;
    [SerializeField] private double longitude;
    [SerializeField] private float enterRadiusMeters = 30f;
    [SerializeField] private float exitRadiusMeters = 50f;
    [SerializeField] private EncounterDefinition encounter;

    public bool LocationEnabled => locationEnabled;
    public string PlaceId => placeId;
    public string DisplayName => displayName;
    public double Latitude => latitude;
    public double Longitude => longitude;
    public float EnterRadiusMeters => Mathf.Max(1f, enterRadiusMeters);
    public float ExitRadiusMeters => Mathf.Max(EnterRadiusMeters, exitRadiusMeters);
    public EncounterDefinition Encounter => encounter;

    public bool HasRuntimeLocation =>
        locationEnabled &&
        !string.IsNullOrWhiteSpace(placeId) &&
        encounter != null &&
        latitude >= -90d && latitude <= 90d &&
        longitude >= -180d && longitude <= 180d &&
        (Math.Abs(latitude) > double.Epsilon ||
         Math.Abs(longitude) > double.Epsilon);
}

[CreateAssetMenu(
    fileName = "PlaceCatalog",
    menuName = "AR Contest/VPS Integration/Place Catalog")]
public sealed class PlaceCatalog : ScriptableObject
{
    [SerializeField] private List<IntegrationPlaceDefinition> places = new();

    public IReadOnlyList<IntegrationPlaceDefinition> Places => places;

    public IntegrationPlaceDefinition FindNextAfter(string placeId)
    {
        if (places == null || places.Count == 0)
        {
            return null;
        }

        int currentIndex = -1;

        for (int i = 0; i < places.Count; i++)
        {
            if (places[i] != null && places[i].PlaceId == placeId)
            {
                currentIndex = i;
                break;
            }
        }

        for (int offset = 1; offset <= places.Count; offset++)
        {
            int index = (currentIndex + offset) % places.Count;
            IntegrationPlaceDefinition candidate = places[index];

            if (candidate != null && candidate.Encounter != null)
            {
                return candidate;
            }
        }

        return null;
    }
}
