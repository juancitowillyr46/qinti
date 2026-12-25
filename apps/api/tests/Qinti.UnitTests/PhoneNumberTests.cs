using Qinti.Api.Domain;

namespace Qinti.UnitTests;

// If the cashier's number is not recognized, she is served as a customer and nobody notices (docs/testing.md 2).
public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("300 000 0011", "+573000000011")]
    [InlineData("3000000011", "+573000000011")]
    [InlineData("(300) 000-0011", "+573000000011")]
    [InlineData("+57 300 000 0011", "+573000000011")]
    [InlineData("573000000011", "+573000000011")]
    [InlineData(" 573000000011", "+573000000011")] // a '+' in a query string arrives as a space
    [InlineData("0057 300 000 0011", "+573000000011")]
    [InlineData("+51 987 654 321", "+51987654321")]
    [InlineData("300 000 001", null)]
    [InlineData("+57 300 000 0011 ext 2", null)]
    [InlineData("tres cero cero", null)]
    [InlineData("", null)]
    public void Turns_a_typed_number_into_E164_or_rejects_it(string typed, string? expected) =>
        Assert.Equal(expected, PhoneNumber.Normalize(typed));
}
