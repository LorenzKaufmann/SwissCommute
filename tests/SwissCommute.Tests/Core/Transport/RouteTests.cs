using SwissCommute.Core.Transport;
using System.Globalization;

namespace SwissCommute.Tests.Core.Transport;

public sealed class RouteTests
{
    private static readonly Station FromStation = new Station("8503209", "Pfäffikon SZ");
    private static readonly Station ToStation = new Station("8503000", "Zürich HB");
    private static readonly Station AlternativeStation = new Station("8503110", "Rapperswil SG");

    [Theory]
    [InlineData("2026-11-30T07:19:22+01:00", 0)]
    [InlineData("2026-07-15T07:19:01+02:00", 0)]
    [InlineData("2026-11-30T06:19:01+00:00", 0)]
    [InlineData("2026-11-30T06:19:01+00:00", 2)]
    public void Matches_SameSwissMinute_ReturnsTrue(string connectionDeparture, int departureDelayMinutes)
    {
        // Arrange
        Route route = CreateValidRoute() with 
        { 
            Departure = new TimeOnly(07, 19, 31) 
        };
        DateTimeOffset requestedConnectionDeparture = DateTimeOffset.Parse(connectionDeparture, CultureInfo.InvariantCulture);
        Connection connection = CreateValidConnection() with 
        { 
            PlannedDeparture = requestedConnectionDeparture, 
            DepartureDelay = TimeSpan.FromMinutes(departureDelayMinutes) 
        };

        // Act
        bool routeMatchesConnection = route.Matches(connection);

        // Assert
        Assert.True(routeMatchesConnection);
    }

    [Theory]
    [InlineData("2026-11-30T07:20:22+01:00", 0)]
    [InlineData("2026-11-30T07:18:22+01:00", 0)]
    [InlineData("2026-11-30T06:17:01+00:00", 2)]
    public void Matches_DifferentSwissMinute_ReturnsFalse(string connectionDeparture, int departureDelayMinutes)
    {
        // Arrange
        Route route = CreateValidRoute() with
        {
            Departure = new TimeOnly(07, 19, 31)
        };
        DateTimeOffset requestedConnectionDeparture = DateTimeOffset.Parse(connectionDeparture, CultureInfo.InvariantCulture);
        Connection connection = CreateValidConnection() with
        {
            PlannedDeparture = requestedConnectionDeparture,
            DepartureDelay = TimeSpan.FromMinutes(departureDelayMinutes)
        };

        // Act
        bool routeMatchesConnection = route.Matches(connection);

        // Assert
        Assert.False(routeMatchesConnection);
    }

    [Fact]
    public void Matches_DifferentFromStation_ReturnsFalse()
    {
        // Arrange
        Route route = CreateValidRoute();
        Connection connection = CreateValidConnection() with
        {
            From = AlternativeStation
        };

        // Act
        bool routeMatchesConnection = route.Matches(connection);

        // Assert
        Assert.False(routeMatchesConnection);
    }

    [Fact]
    public void Matches_DifferentToStation_ReturnsFalse()
    {
        // Arrange
        Route route = CreateValidRoute();
        Connection connection = CreateValidConnection() with
        {
            To = AlternativeStation
        };

        // Act
        bool routeMatchesConnection = route.Matches(connection);

        // Assert
        Assert.False(routeMatchesConnection);
    }

    [Fact]
    public void Matches_SameStationIdWithDifferentName_ReturnsTrue()
    {
        // Arrange
        Route route = CreateValidRoute();
        Connection connection = CreateValidConnection() with
        {
            To = new Station("8503000", "Zürich Hauptbahnhof")
        };

        // Act
        bool routeMatchesConnection = route.Matches(connection);

        // Assert
        Assert.True(routeMatchesConnection);
    }

    private static Route CreateValidRoute()
    {
        TimeOnly departure = new TimeOnly(7, 19);
        return new Route(FromStation, ToStation, departure);
    }

    private static Connection CreateValidConnection()
    {
        DateTimeOffset plannedDeparture = new(2026, 11, 23, 7, 19, 0, TimeSpan.FromHours(1));
        DateTimeOffset plannedArrival = new(2026, 11, 23, 8, 19, 0, TimeSpan.FromHours(1));
        return new Connection(
            FromStation,
            ToStation,
            plannedDeparture,
            plannedArrival,
            DepartureDelay: TimeSpan.Zero,
            ArrivalDelay: TimeSpan.Zero,
            "3",
            "S3"
            );
    }
}
