
namespace SwissCommute.Core.Transport;

public sealed record Route(Station From, Station To, TimeOnly Departure) 
{ 
    public bool Matches(Connection connection)
    {
        DateTimeOffset departureInSwissTime = SwissTime.ToSwissTime(connection.PlannedDeparture);
        bool sameFromStation = From.Id == connection.From.Id;
        bool sameToStation = To.Id == connection.To.Id;
        bool sameDepartureMinute = Departure.Hour == departureInSwissTime.Hour && Departure.Minute == departureInSwissTime.Minute;
        return sameDepartureMinute && sameFromStation && sameToStation;
    }
}
