public static class NavigationAngleMath
{
    public static double NormalizeDegrees(double degrees)
    {
        double normalized = degrees % 360d;
        return normalized < 0d ? normalized + 360d : normalized;
    }

    // Direction is measured from device heading to target bearing:
    // positive = clockwise/right, negative = counter-clockwise/left.
    // The result is normalized to [-180, 180).
    public static double SignedShortestDifferenceDegrees(
        double deviceHeadingDegrees,
        double targetBearingDegrees)
    {
        return NormalizeDegrees(targetBearingDegrees - deviceHeadingDegrees + 180d) -
            180d;
    }
}
