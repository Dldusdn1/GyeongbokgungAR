using System;
using UnityEngine;

// Reusable, serialized policy for deciding whether a GPS sample is precise
// enough to advance a walking waypoint. It deliberately does not affect
// distance or bearing presentation.
[Serializable]
public sealed class GpsArrivalPolicy
{
    [SerializeField, Min(0.1f)] private float maximumHorizontalAccuracyMeters = 15f;

    public float MaximumHorizontalAccuracyMeters =>
        Mathf.Max(0.1f, maximumHorizontalAccuracyMeters);

    public GpsArrivalReadiness Evaluate(GpsLocationSample location)
    {
        if (!location.IsValid)
        {
            return GpsArrivalReadiness.LocationUnavailable;
        }

        float accuracy = location.HorizontalAccuracy;

        if (float.IsNaN(accuracy) ||
            float.IsInfinity(accuracy) ||
            accuracy < 0f ||
            accuracy > MaximumHorizontalAccuracyMeters)
        {
            return GpsArrivalReadiness.AccuracyUnsuitable;
        }

        return GpsArrivalReadiness.SuitableForArrival;
    }
}
