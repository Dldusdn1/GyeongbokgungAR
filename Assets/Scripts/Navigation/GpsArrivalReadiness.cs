// Suitability of the current GPS sample for automatic waypoint arrival.
// Distance and bearing remain available independently of this state.
public enum GpsArrivalReadiness
{
    LocationUnavailable,
    AccuracyUnsuitable,
    SuitableForArrival
}
