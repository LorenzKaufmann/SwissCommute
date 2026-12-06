namespace SwissCommute.Core.Transport;

public static class SwissTime
{
    private static readonly TimeZoneInfo SwissTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    public static DateTimeOffset ToSwissTime(DateTimeOffset dateTimeOffset)
    {
        return TimeZoneInfo.ConvertTime(dateTimeOffset, SwissTimeZone);
    }
}
