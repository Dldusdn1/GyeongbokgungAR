public enum HeadingSource
{
    None,
    NATIVE_ROTATION_VECTOR,
    UNITY_COMPASS_FALLBACK,
    EDITOR_TEST
}

public readonly struct HeadingSample
{
    // Compatibility constructor used by existing Editor tests. A supplied
    // heading represents both references when no device sensor split exists.
    public HeadingSample(
        double trueHeadingDegrees,
        float headingAccuracyDegrees,
        double timestamp)
        : this(
            trueHeadingDegrees,
            trueHeadingDegrees,
            trueHeadingDegrees,
            headingAccuracyDegrees,
            timestamp,
            HeadingSource.EDITOR_TEST)
    {
    }

    public HeadingSample(
        double headingDegrees,
        double trueHeadingDegrees,
        double magneticHeadingDegrees,
        float headingAccuracyDegrees,
        double timestamp,
        HeadingSource source)
    {
        HeadingDegrees = headingDegrees;
        TrueHeadingDegrees = trueHeadingDegrees;
        MagneticHeadingDegrees = magneticHeadingDegrees;
        HeadingAccuracyDegrees = headingAccuracyDegrees;
        Timestamp = timestamp;
        Source = source;
        IsValid = true;
    }

    public bool IsValid { get; }
    public double HeadingDegrees { get; }
    public double TrueHeadingDegrees { get; }
    public double MagneticHeadingDegrees { get; }
    public float HeadingAccuracyDegrees { get; }
    public double Timestamp { get; }
    public HeadingSource Source { get; }
}
