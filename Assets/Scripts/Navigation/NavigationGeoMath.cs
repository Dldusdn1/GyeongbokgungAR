using System;

public static class NavigationGeoMath
{
    private const double EarthRadiusMeters = 6371000d;
    private const double DegreesToRadians = Math.PI / 180d;
    private const double RadiansToDegrees = 180d / Math.PI;

    public static double HaversineDistanceMeters(
        double fromLatitude,
        double fromLongitude,
        double toLatitude,
        double toLongitude)
    {
        double fromLatitudeRadians = fromLatitude * DegreesToRadians;
        double toLatitudeRadians = toLatitude * DegreesToRadians;
        double latitudeDelta = (toLatitude - fromLatitude) * DegreesToRadians;
        double longitudeDelta = (toLongitude - fromLongitude) * DegreesToRadians;

        double a =
            Math.Sin(latitudeDelta / 2d) * Math.Sin(latitudeDelta / 2d) +
            Math.Cos(fromLatitudeRadians) * Math.Cos(toLatitudeRadians) *
            Math.Sin(longitudeDelta / 2d) * Math.Sin(longitudeDelta / 2d);
        double c = 2d * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1d - a));

        return EarthRadiusMeters * c;
    }

    public static double InitialBearingDegrees(
        double fromLatitude,
        double fromLongitude,
        double toLatitude,
        double toLongitude)
    {
        double fromLatitudeRadians = fromLatitude * DegreesToRadians;
        double toLatitudeRadians = toLatitude * DegreesToRadians;
        double longitudeDelta = (toLongitude - fromLongitude) * DegreesToRadians;

        double y = Math.Sin(longitudeDelta) * Math.Cos(toLatitudeRadians);
        double x =
            Math.Cos(fromLatitudeRadians) * Math.Sin(toLatitudeRadians) -
            Math.Sin(fromLatitudeRadians) * Math.Cos(toLatitudeRadians) *
            Math.Cos(longitudeDelta);

        return NormalizeBearingDegrees(Math.Atan2(y, x) * RadiansToDegrees);
    }

    public static double NormalizeBearingDegrees(double bearingDegrees)
    {
        double normalized = bearingDegrees % 360d;
        return normalized < 0d ? normalized + 360d : normalized;
    }
}
