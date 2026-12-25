using System.Globalization;
using Qinti.Api.Domain;

namespace Qinti.UnitTests;

public sealed class ServiceDayTests
{
    // docs/testing.md 2: the menu of the day is the one of the business's date, not the server's.
    [Theory]
    [InlineData("2027-01-15T17:00:00Z", "2027-01-15")]
    [InlineData("2027-01-16T04:30:00Z", "2027-01-15")]
    [InlineData("2027-01-16T05:00:00Z", "2027-01-16")]
    public void The_service_day_is_the_date_in_the_time_zone_of_the_business(string instant, string serviceDay) =>
        Assert.Equal(
            DateOnly.Parse(serviceDay, CultureInfo.InvariantCulture),
            ServiceDay.Of(DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture), "America/Bogota"));
}
