using System;
using UnityEngine;

public sealed class PlaceCatalogLocationSelector : MonoBehaviour
{
    [SerializeField] private PlaceCatalog catalog;
    [SerializeField] private PuzzleIntegrationProgress progress;
    [SerializeField, Min(0.25f)] private float evaluationIntervalSeconds = 1f;

    private float nextEvaluationTime;

    public IntegrationPlaceDefinition CurrentPlace { get; private set; }

    public event Action<IntegrationPlaceDefinition> PlaceEntered;
    public event Action<IntegrationPlaceDefinition> PlaceExited;

    private void Update()
    {
        if (Time.unscaledTime < nextEvaluationTime)
        {
            return;
        }

        nextEvaluationTime = Time.unscaledTime + evaluationIntervalSeconds;

        if (Input.location.status != LocationServiceStatus.Running || catalog == null)
        {
            return;
        }

        EvaluateLocation(
            Input.location.lastData.latitude,
            Input.location.lastData.longitude
        );
    }

    public void ReleaseCurrentPlace()
    {
        CurrentPlace = null;
    }

    private void EvaluateLocation(double latitude, double longitude)
    {
        if (CurrentPlace != null)
        {
            double currentDistance = CalculateDistanceMeters(
                latitude,
                longitude,
                CurrentPlace.Latitude,
                CurrentPlace.Longitude
            );

            if (currentDistance <= CurrentPlace.ExitRadiusMeters)
            {
                return;
            }

            IntegrationPlaceDefinition exitedPlace = CurrentPlace;
            CurrentPlace = null;
            PlaceExited?.Invoke(exitedPlace);
        }

        IntegrationPlaceDefinition nearest = null;
        double nearestDistance = double.MaxValue;

        foreach (IntegrationPlaceDefinition place in catalog.Places)
        {
            if (place == null ||
                !place.HasRuntimeLocation ||
                (progress != null && progress.IsCompleted(place.PlaceId)))
            {
                continue;
            }

            double distance = CalculateDistanceMeters(
                latitude,
                longitude,
                place.Latitude,
                place.Longitude
            );

            if (distance <= place.EnterRadiusMeters && distance < nearestDistance)
            {
                nearest = place;
                nearestDistance = distance;
            }
        }

        if (nearest == null)
        {
            return;
        }

        CurrentPlace = nearest;
        PlaceEntered?.Invoke(nearest);
    }

    private static double CalculateDistanceMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusMeters = 6371000d;

        double latitude1Radians = latitude1 * Mathf.Deg2Rad;
        double latitude2Radians = latitude2 * Mathf.Deg2Rad;
        double latitudeDelta = (latitude2 - latitude1) * Mathf.Deg2Rad;
        double longitudeDelta = (longitude2 - longitude1) * Mathf.Deg2Rad;

        double a =
            Math.Sin(latitudeDelta / 2d) * Math.Sin(latitudeDelta / 2d) +
            Math.Cos(latitude1Radians) * Math.Cos(latitude2Radians) *
            Math.Sin(longitudeDelta / 2d) * Math.Sin(longitudeDelta / 2d);

        double c = 2d * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1d - a));
        return earthRadiusMeters * c;
    }
}
