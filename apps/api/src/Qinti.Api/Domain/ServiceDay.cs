namespace Qinti.Api.Domain;

// The day of the business, not the server's: in Bogotá, 23:30 is still the same day (docs/data-model.md 1).
public static class ServiceDay
{
    public static DateOnly Of(DateTimeOffset instant, string timezone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(timezone)).DateTime);
}
