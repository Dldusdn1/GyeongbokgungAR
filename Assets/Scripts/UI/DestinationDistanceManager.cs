using TMPro;
using UnityEngine;

/// <summary>
/// MapPanel distance display backed by the shared PlaceCatalog. It owns no GPS
/// lifecycle and does not duplicate destination coordinates.
/// </summary>
public sealed class DestinationDistanceManager : MonoBehaviour
{
    [SerializeField] private PlaceCatalog placeCatalog;
    [SerializeField] private LocationServiceInitializer locationService;
    [SerializeField] private TMP_Text geunjeongjeonDistanceText;
    [SerializeField] private TMP_Text sajeongjeonDistanceText;
    [SerializeField] private TMP_Text gyeonghoeruDistanceText;

    private void Awake()
    {
        locationService ??= FindFirstObjectByType<LocationServiceInitializer>();
    }

    private void Update()
    {
        GpsLocationSample location = locationService != null
            ? locationService.CurrentLocation
            : default;
        UpdateDistance(geunjeongjeonDistanceText, "GEUNJEONGJEON", location);
        UpdateDistance(sajeongjeonDistanceText, "SAJEONGJEON", location);
        UpdateDistance(gyeonghoeruDistanceText, "GYEONGHOERU", location);
    }

    private void UpdateDistance(TMP_Text text, string placeId, GpsLocationSample location)
    {
        if (text == null) return;
        IntegrationPlaceDefinition place = FindPlace(placeId);
        if (!location.IsValid || place == null)
        {
            text.text = "---";
            return;
        }

        int distanceMeters = Mathf.RoundToInt((float)NavigationGeoMath.HaversineDistanceMeters(
            location.Latitude, location.Longitude, place.Latitude, place.Longitude));
        text.text = $"{distanceMeters} m";
    }

    private IntegrationPlaceDefinition FindPlace(string placeId)
    {
        if (placeCatalog?.Places == null) return null;
        foreach (IntegrationPlaceDefinition place in placeCatalog.Places)
        {
            if (place != null && place.PlaceId == placeId) return place;
        }
        return null;
    }
}
