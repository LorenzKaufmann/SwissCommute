namespace SwissCommute.Core.Transport;

public sealed record Connection(
    Station From,
    Station To,
    DateTimeOffset PlannedDeparture,
    DateTimeOffset PlannedArrival,
    TimeSpan? DepartureDelay,
    TimeSpan? ArrivalDelay,
    string? Platform,
    string? Line)
{
    public DateTimeOffset? ExpectedDeparture => PlannedDeparture + DepartureDelay;
    
    public DateTimeOffset? ExpectedArrival => PlannedArrival + ArrivalDelay;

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

    public Connection? FindAlternative(IReadOnlyList<Connection> candidates)
    {
        return candidates
            .Where(candidate => candidate.ExpectedArrival < ExpectedArrival)
            .MinBy(candidate => candidate.ExpectedArrival);
    }
}
