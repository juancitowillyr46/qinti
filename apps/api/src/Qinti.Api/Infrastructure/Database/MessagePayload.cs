using System.Text.Json;
using System.Text.Json.Serialization;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

// messages.payload: the id of the button a person tapped, or the buttons and the list Qinti sent with its text.
internal sealed record MessagePayload(string? ButtonId = null, IReadOnlyList<OutboundButton>? Buttons = null, OutboundList? List = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static MessagePayload Read(string? json) =>
        json is null ? new MessagePayload() : JsonSerializer.Deserialize<MessagePayload>(json, Json) ?? new MessagePayload();

    public string? ToJsonOrNull() => this == new MessagePayload() ? null : JsonSerializer.Serialize(this, Json);
}
