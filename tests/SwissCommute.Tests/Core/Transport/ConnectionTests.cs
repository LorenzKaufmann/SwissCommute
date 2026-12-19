using SwissCommute.Core.Transport;

namespace SwissCommute.Tests.Core.Transport;

public sealed class ConnectionTests
{
    private static readonly TimeSpan DelayThreshold = TimeSpan.FromMinutes(5);

    [Fact]
    public void FindAlternative_OnlyCandidateIsConnectionItself_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        IReadOnlyList<Connection> candidates = [connection];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void FindAlternative_ConnectionArrivalDelayNull_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = null };
        // planned arrival 08:09, on time
        Connection earlierCandidate = CreateValidConnection() with { PlannedArrival = connection.PlannedArrival - TimeSpan.FromMinutes(10) };
        IReadOnlyList<Connection> candidates = [earlierCandidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void FindAlternative_CandidateArrivalDelayNull_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        // planned arrival 08:19, no real-time data (own train: 08:39)
        Connection noDelayDataCandidate = CreateValidConnection() with
        {
            ArrivalDelay = null
        };
        IReadOnlyList<Connection> candidates = [noDelayDataCandidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void FindAlternative_EarlierPlannedArrivalArrivesLater_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        // planned arrival 08:25, expected arrival 08:40 (own train: 08:39)
        Connection earlierPlannedArrivalCandidate = CreateValidConnection() with 
        { 
            PlannedArrival = connection.PlannedArrival + TimeSpan.FromMinutes(6), 
            ArrivalDelay = TimeSpan.FromMinutes(15) 
        };
        IReadOnlyList<Connection> candidates = [earlierPlannedArrivalCandidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void FindAlternative_EarlierDepartureArrivesLater_ReturnsEarliestArrival()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        // departs 07:19, arrives 08:35
        Connection earlierDepartureCandidate = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(16) };
        // departs 07:24, arrives 08:30
        Connection earlierArrivalCandidate = CreateValidConnection() with { DepartureDelay = TimeSpan.FromMinutes(5), ArrivalDelay = TimeSpan.FromMinutes(11) };
        // the best candidate is deliberately last
        IReadOnlyList<Connection> candidates = [earlierDepartureCandidate, earlierArrivalCandidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Same(earlierArrivalCandidate, alternative);
    }

    [Fact]
    public void FindAlternative_MultipleCandidatesArriveEarlier_ReturnsEarliestArrival()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        Connection earlierCandidate = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(16) };
        Connection earliestCandidate = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(11) };
        // the best candidate is deliberately last
        IReadOnlyList<Connection> candidates = [earlierCandidate, earliestCandidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Same(earliestCandidate, alternative);
    }

    [Fact]
    public void FindAlternative_CandidateArrivesSameMinute_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        Connection candidate = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        IReadOnlyList<Connection> candidates = [candidate];
        
        // Act
        Connection? alternative = connection.FindAlternative(candidates);
        
        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void FindAlternative_CandidateArrivesOneMinuteEarlier_ReturnsCandidate()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };
        Connection candidate = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(19) };
        IReadOnlyList<Connection> candidates = [candidate];

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Same(candidate, alternative);
    }

    [Fact]
    public void FindAlternative_NoCandidates_ReturnsNull()
    {
        // Arrange
        IReadOnlyList<Connection> candidates = [];
        Connection connection = CreateValidConnection() with { ArrivalDelay = TimeSpan.FromMinutes(20) };

        // Act
        Connection? alternative = connection.FindAlternative(candidates);

        // Assert
        Assert.Null(alternative);
    }

    [Fact]
    public void ExpectedArrival_ArrivalDelayIsNull_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { ArrivalDelay = null };

        // Act
        DateTimeOffset? expectedArrival = connection.ExpectedArrival;

        // Assert
        Assert.Null(expectedArrival);
    }

    [Fact]
    public void ExpectedDeparture_DepartureDelayIsNull_ReturnsNull()
    {
        // Arrange
        Connection connection = CreateValidConnection() with { DepartureDelay = null };

        // Act
        DateTimeOffset? expectedDeparture = connection.ExpectedDeparture;

        // Assert
        Assert.Null(expectedDeparture);
    }

    [Fact]
    public void GetDepartureDelayStatus_DepartureDelayIsNull_ReturnsUnknown()
    {
        // Arrange
        DelayStatus expectedDepartureDelayStatus = DelayStatus.Unknown;
        Connection connection = CreateValidConnection() with { DepartureDelay = null };

        // Act
        DelayStatus departureDelayStatus = connection.GetDepartureDelayStatus(DelayThreshold);

        // Assert
        Assert.Equal(expectedDepartureDelayStatus, departureDelayStatus);
    }

    [Fact]
    public void GetDepartureDelayStatus_DepartureDelayIsZero_ReturnsOnTime()
    {
        // Arrange
        DelayStatus expectedDepartureDelayStatus = DelayStatus.OnTime;
        Connection connection = CreateValidConnection() with { DepartureDelay = TimeSpan.Zero };

        // Act
        DelayStatus departureDelayStatus = connection.GetDepartureDelayStatus(DelayThreshold);

        // Assert
        Assert.Equal(expectedDepartureDelayStatus, departureDelayStatus);
    }

    [Theory]
    [InlineData(0, 1, DelayStatus.Delayed)]
    [InlineData(5, 5, DelayStatus.OnTime)]
    [InlineData(5, 6, DelayStatus.Delayed)]
    [InlineData(10, 10, DelayStatus.OnTime)]
    public void GetDepartureDelayStatus_DepartureDelayAtThresholdBoundary_ReturnsExpectedStatus(int delayThresholdMinutes, int departureDelayMinutes, DelayStatus expectedDepartureDelayStatus)
    {
        // Arrange
        TimeSpan delayThreshold = TimeSpan.FromMinutes(delayThresholdMinutes);
        Connection connection = CreateValidConnection() with { DepartureDelay = TimeSpan.FromMinutes(departureDelayMinutes) };

        // Act
        DelayStatus departureDelayStatus = connection.GetDepartureDelayStatus(delayThreshold);

        // Assert
        Assert.Equal(expectedDepartureDelayStatus, departureDelayStatus);
    }

    [Fact]
    public void GetDepartureDelayStatus_NegativeDelayThreshold_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        TimeSpan delayThreshold = TimeSpan.FromMinutes(-1);
        Connection connection = CreateValidConnection() with { DepartureDelay = null };

        // Act + Assert
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => connection.GetDepartureDelayStatus(delayThreshold));
        Assert.Equal("delayThreshold", exception.ParamName);
    }

    private static Connection CreateValidConnection()
    {
        Station fromStation = new Station("8503209", "Pfäffikon SZ");
        Station toStation = new Station("8503000", "Zürich HB");
        DateTimeOffset plannedDeparture = new(2026, 11, 23, 7, 19, 0, TimeSpan.FromHours(1));
        DateTimeOffset plannedArrival = new(2026, 11, 23, 8, 19, 0, TimeSpan.FromHours(1));
        return new Connection(
            fromStation,
            toStation,
            plannedDeparture,
            plannedArrival,
            DepartureDelay: TimeSpan.Zero,
            ArrivalDelay: TimeSpan.Zero,
            "3",
            "S3"
            );
    }
}
