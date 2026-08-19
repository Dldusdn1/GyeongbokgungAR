public readonly struct NavigationWaypointMetrics
{
    public NavigationWaypointMetrics(
        bool isAvailable,
        double distanceMeters,
        double initialBearingDegrees)
    {
        IsAvailable = isAvailable;
        DistanceMeters = distanceMeters;
        InitialBearingDegrees = initialBearingDegrees;
    }

    public bool IsAvailable { get; }
    public double DistanceMeters { get; }
    public double InitialBearingDegrees { get; }

    public static NavigationWaypointMetrics NotAvailable =>
        new(false, 0d, 0d);
}
