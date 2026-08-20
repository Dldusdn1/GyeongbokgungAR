using UnityEngine;

public readonly struct GpsLocationSample
{
    public GpsLocationSample(
        double latitude,
        double longitude,
        float horizontalAccuracy,
        double timestamp)
        : this(latitude, longitude, 0f, horizontalAccuracy, timestamp)
    {
    }

    public GpsLocationSample(
        double latitude,
        double longitude,
        float altitude,
        float horizontalAccuracy,
        double timestamp)
    {
        Latitude = latitude;
        Longitude = longitude;
        Altitude = altitude;
        HorizontalAccuracy = horizontalAccuracy;
        Timestamp = timestamp;
        IsValid = true;
    }

    public bool IsValid { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public float Altitude { get; }
    public float HorizontalAccuracy { get; }
    public double Timestamp { get; }

    public static GpsLocationSample FromLocationInfo(LocationInfo location)
    {
        return new GpsLocationSample(
            location.latitude,
            location.longitude,
            location.altitude,
            location.horizontalAccuracy,
            location.timestamp);
    }
}
