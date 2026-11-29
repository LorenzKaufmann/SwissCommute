using SwissCommute.Core.Transport;

namespace SwissCommute.Tests.Core.Transport;

public sealed class ConnectionTests
{
    private static readonly TimeSpan DelayThreshold = TimeSpan.FromMinutes(5);

    [Fact]
    public void GetDelayStatus_DelayIsNull_ReturnsUnknown()
    {
        // Arrange
        DelayStatus expectedDelayStatus = DelayStatus.Unknown;
        Connection connection = CreateValidConnection() with { Delay = null };

        // Act
        DelayStatus delayStatus = connection.GetDelayStatus(DelayThreshold);

        // Assert
        Assert.Equal(expectedDelayStatus, delayStatus);
    }

    [Fact]
    public void GetDelayStatus_DelayIsZero_ReturnsOnTime()
    {
        // Arrange
        DelayStatus expectedDelayStatus = DelayStatus.OnTime;
        Connection connection = CreateValidConnection() with { Delay = TimeSpan.Zero };

        // Act
        DelayStatus delayStatus = connection.GetDelayStatus(DelayThreshold);

        // Assert
        Assert.Equal(expectedDelayStatus, delayStatus);
    }

    [Theory]
    [InlineData(0, 1, DelayStatus.Delayed)]
    [InlineData(5, 5, DelayStatus.OnTime)]
    [InlineData(5, 6, DelayStatus.Delayed)]
    [InlineData(10, 10, DelayStatus.OnTime)]
    public void GetDelayStatus_DelayAtThresholdBoundary_ReturnsExpectedStatus(int delayThresholdMinutes, int delayMinutes, DelayStatus expectedDelayStatus)
    {
        // Arrange
        TimeSpan delayThreshold = TimeSpan.FromMinutes(delayThresholdMinutes);
        Connection connection = CreateValidConnection() with { Delay = TimeSpan.FromMinutes(delayMinutes) };

        // Act
        DelayStatus delayStatus = connection.GetDelayStatus(delayThreshold);

        // Assert
        Assert.Equal(expectedDelayStatus, delayStatus);
    }

    [Fact]
    public void GetDelayStatus_NegativeDelayThreshold_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        TimeSpan delayThreshold = TimeSpan.FromMinutes(-1);
        Connection connection = CreateValidConnection() with { Delay = null };

        // Act + Assert
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => connection.GetDelayStatus(delayThreshold));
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
            TimeSpan.Zero, 
            "3", 
            "S3"
            );
    }
}
