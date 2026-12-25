using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Agent;

internal sealed record InboundMessage(string From, string ExternalId, MessageKind Kind, string? Text, string? ButtonId, byte[]? Media);
