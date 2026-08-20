public readonly struct NavigationRelativeDirection
{
    public NavigationRelativeDirection(bool isAvailable, double angleDegrees)
    {
        IsAvailable = isAvailable;
        AngleDegrees = angleDegrees;
    }

    public bool IsAvailable { get; }
    public double AngleDegrees { get; }

    public static NavigationRelativeDirection NotAvailable =>
        new(false, 0d);
}
