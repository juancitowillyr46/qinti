using Qinti.Api.Domain;

namespace Qinti.UnitTests;

// WhatsApp rejects these messages only when they are sent, in the background (docs/testing.md 2).
public sealed class OutboundMessageTests
{
    private static readonly Dictionary<string, Func<OutboundMessage>> BeyondTheLimits = new(StringComparer.Ordinal)
    {
        ["4 buttons"] = () => Message(buttons: Buttons(4)),
        ["a button title of 21 characters"] = () => Message(buttons: Buttons(1, titleLength: 21)),
        ["a list of 11 rows"] = () => Message(list: List(rows: 11)),
        ["a row title of 25 characters"] = () => Message(list: List(titleLength: 25)),
        ["a row description of 73 characters"] = () => Message(list: List(descriptionLength: 73)),
        ["a list button of 21 characters"] = () => Message(list: List(buttonLength: 21)),
        ["a text of 4097 characters"] = () => Message(textLength: 4097),
        ["a text of 1025 characters with buttons"] = () => Message(textLength: 1025, buttons: Buttons(1)),
        ["buttons and a list together"] = () => Message(buttons: Buttons(1), list: List()),
    };

    public static TheoryData<string> Excesses => [.. BeyondTheLimits.Keys];

    [Theory]
    [MemberData(nameof(Excesses))]
    public void Rejects_a_message_beyond_WhatsApp_limits(string excess) =>
        Assert.ThrowsAny<ArgumentException>(BeyondTheLimits[excess]);

    [Fact]
    public void Accepts_a_message_right_at_the_limits()
    {
        Assert.Equal(3, Message(textLength: 1024, buttons: Buttons(3, titleLength: 20)).Buttons!.Count);
        Assert.Equal(10, Message(textLength: 1024, list: List(rows: 10, titleLength: 24, descriptionLength: 72, buttonLength: 20)).List!.Rows.Count);
        Assert.Equal(4096, Message(textLength: 4096).Text.Length);
    }

    private static OutboundMessage Message(int textLength = 10, IReadOnlyList<OutboundButton>? buttons = null, OutboundList? list = null) =>
        new(Guid.CreateVersion7(), "+573000000101", new string('t', textLength), buttons, list, DateTimeOffset.UtcNow);

    private static OutboundButton[] Buttons(int count, int titleLength = 10) =>
        [.. Enumerable.Range(1, count).Select(i => new OutboundButton($"button:{i}", new string('b', titleLength)))];

    private static OutboundList List(int rows = 1, int titleLength = 10, int descriptionLength = 10, int buttonLength = 10) =>
        new(new string('l', buttonLength), [.. Enumerable.Range(1, rows).Select(i => new ListRow($"row:{i}", new string('r', titleLength), new string('d', descriptionLength)))]);
}
