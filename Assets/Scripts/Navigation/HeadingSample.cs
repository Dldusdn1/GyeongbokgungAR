public readonly struct HeadingSample
{
    public HeadingSample(
        double trueHeadingDegrees,
        float headingAccuracyDegrees,
        double timestamp)
    {
        TrueHeadingDegrees = trueHeadingDegrees;
        HeadingAccuracyDegrees = headingAccuracyDegrees;
        Timestamp = timestamp;
        IsValid = true;
    }

    public bool IsValid { get; }
    public double TrueHeadingDegrees { get; }
    public float HeadingAccuracyDegrees { get; }
    public double Timestamp { get; }
}
