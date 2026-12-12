using SwissCommute.Core.Transport;

namespace SwissCommute.Tests.Core.Transport;

public sealed class ConnectionTests
{
    private static readonly TimeSpan DelayThreshold = TimeSpan.FromMinutes(5);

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
