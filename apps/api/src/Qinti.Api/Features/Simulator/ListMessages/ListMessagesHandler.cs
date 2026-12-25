using Microsoft.EntityFrameworkCore;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Features.Simulator.ListMessages;

internal sealed class ListMessagesHandler(AppDbContext db, TenantContext tenant)
{
    public async Task<Result<ListMessagesResponse>> Handle(ChatQuery query, CancellationToken ct)
    {
        Result<Chat> chat = await db.OpenChatAsync(tenant, query, ct);
        if (!chat.IsSuccess)
        {
            return chat.Error;
        }

        List<MessageResponse> messages = await db.MessagesOf(chat.Value)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .Select(m => MessageResponse.From(m.Id, m.Direction, m.Kind, m.Body, m.Payload, m.OrderId, m.Status, m.CreatedAt))
            .ToListAsync(ct);
        return new ListMessagesResponse(messages);
    }
}
