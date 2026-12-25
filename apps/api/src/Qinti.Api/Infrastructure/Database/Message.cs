using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Tenancy;

namespace Qinti.Api.Infrastructure.Database;

public enum MessageDirection { In, Out }

public enum MessageKind { Text, ButtonReply, ListReply, Image, Document, Interactive, Unsupported }

public enum MessageStatus { Pending, Processed, Failed, Ignored, Sent, Delivered, Read }

public sealed class Message : ITenantEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public MessageDirection Direction { get; set; }
    public MessageKind Kind { get; set; }
    public string? Body { get; set; }
    public string? Payload { get; set; }
    public byte[]? Media { get; set; }
    public string? ExternalId { get; set; }
    public Guid? OrderId { get; set; }
    public MessageStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // The image waits here only until the message is answered: a receipt is kept in payment_receipts, anything else is dropped.
    public static Message Inbound(Guid conversationId, string externalId, MessageKind kind, string? text, string? buttonId, byte[]? media, DateTimeOffset receivedAt) => new()
    {
        ConversationId = conversationId,
        Direction = MessageDirection.In,
        Kind = kind,
        Body = text,
        Payload = new MessagePayload(ButtonId: buttonId).ToJsonOrNull(),
        Media = media,
        ExternalId = externalId,
        Status = MessageStatus.Pending,
        CreatedAt = receivedAt,
    };

    public static Message Outbound(Guid conversationId, OutboundMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        bool interactive = message.Buttons is not null || message.List is not null;
        return new Message
        {
            Id = message.Id,
            ConversationId = conversationId,
            Direction = MessageDirection.Out,
            Kind = interactive ? MessageKind.Interactive : MessageKind.Text,
            Body = message.Text,
            Payload = new MessagePayload(Buttons: message.Buttons, List: message.List).ToJsonOrNull(),
            OrderId = message.OrderId,
            Status = MessageStatus.Sent,
            CreatedAt = message.CreatedAt,
        };
    }

    internal MessagePayload ReadPayload() => MessagePayload.Read(Payload);

    public OutboundMessage ToOutbound(string to)
    {
        MessagePayload payload = ReadPayload();
        return new OutboundMessage(Id, to, Body!, payload.Buttons, payload.List, CreatedAt, OrderId);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("messages", t =>
        {
            t.HasCheckConstraint("ck_messages_direction", Check.InList<MessageDirection>("direction"));
            t.HasCheckConstraint("ck_messages_kind", Check.InList<MessageKind>("kind"));
            t.HasCheckConstraint("ck_messages_status", Check.InList<MessageStatus>("status"));
            t.HasCheckConstraint("ck_messages_attempts", "attempts >= 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Conversation>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ConversationId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Order>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.OrderId })
            .HasPrincipalKey(o => new { o.TenantId, o.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Payload).HasColumnType("jsonb");
        // Unique per business, not across them: under RLS a clash with another business's id could not be resolved, and it would reveal that id.
        builder.HasIndex(x => new { x.TenantId, x.ExternalId }).IsUnique();
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
    }
}
