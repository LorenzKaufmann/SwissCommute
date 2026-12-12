namespace SwissCommute.Core.Transport;

public sealed record Connection(
    Station From,
    Station To,
    DateTimeOffset PlannedDeparture,
    DateTimeOffset PlannedArrival,
    TimeSpan? DepartureDelay,
    string? Platform,
    string? Line)
{
    public DateTimeOffset? ExpectedDeparture => PlannedDeparture + DepartureDelay;

    public DelayStatus GetDepartureDelayStatus(TimeSpan delayThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delayThreshold, TimeSpan.Zero);

        if(!DepartureDelay.HasValue)
        {
            return DelayStatus.Unknown;
        }

        if(DepartureDelay > delayThreshold)
        {
            return DelayStatus.Delayed;
        }

        return DelayStatus.OnTime;
    }
}
