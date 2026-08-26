public readonly struct NativeRotationVectorHeadingSample
{
    public NativeRotationVectorHeadingSample(
        bool sensorAvailable,
        bool hasHeading,
        double magneticHeadingDegrees,
        double declinationDegrees,
        double trueHeadingDegrees,
        int sensorAccuracy,
        long lastUpdateAgeMilliseconds)
    {
        SensorAvailable = sensorAvailable;
        HasHeading = hasHeading;
        MagneticHeadingDegrees = magneticHeadingDegrees;
        DeclinationDegrees = declinationDegrees;
        TrueHeadingDegrees = trueHeadingDegrees;
        SensorAccuracy = sensorAccuracy;
        LastUpdateAgeMilliseconds = lastUpdateAgeMilliseconds;
    }

    public bool SensorAvailable { get; }
    public bool HasHeading { get; }
    public double MagneticHeadingDegrees { get; }
    public double DeclinationDegrees { get; }
    public double TrueHeadingDegrees { get; }
    public int SensorAccuracy { get; }
    public long LastUpdateAgeMilliseconds { get; }

    public bool IsFresh => HasHeading && LastUpdateAgeMilliseconds >= 0 &&
                           LastUpdateAgeMilliseconds <= 750;
}
