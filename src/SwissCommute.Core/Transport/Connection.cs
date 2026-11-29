namespace SwissCommute.Core.Transport;

public sealed record Connection(
    Station From,
    Station To,
    DateTimeOffset PlannedDeparture,
    DateTimeOffset PlannedArrival,
    TimeSpan? Delay,
    string? Platform,
    string? Line)
{
    public DateTimeOffset? ExpectedDeparture => PlannedDeparture + Delay;

    public DelayStatus GetDelayStatus(TimeSpan delayThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delayThreshold, TimeSpan.Zero);

        if(!Delay.HasValue)
        {
            return DelayStatus.Unknown;
        }

        if(Delay > delayThreshold)
        {
            return DelayStatus.Delayed;
        }

        return DelayStatus.OnTime;
    }
}
