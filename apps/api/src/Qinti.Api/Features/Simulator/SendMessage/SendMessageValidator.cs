using FluentValidation;
using Qinti.Api.Domain;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.Simulator.SendMessage;

internal sealed class SendMessageValidator : AbstractValidator<SendMessageRequest>
{
    private const int MaxIdLength = 256;

    public SendMessageValidator()
    {
        RuleFor(x => x.ChannelId).NotEmpty();
        RuleFor(x => x.From).NotEmpty().Phone();
        RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(MaxIdLength);
        RuleFor(x => x.Type).NotNull().IsInEnum();
        RuleFor(x => x.Text).NotEmpty().MaximumLength(OutboundMessage.MaxTextLength);
        RuleFor(x => x.ButtonId).NotEmpty().MaximumLength(MaxIdLength).When(x => x.Type is not SimulatorMessageType.Text);
        RuleFor(x => x.ButtonId).Null().When(x => x.Type is SimulatorMessageType.Text);
    }
}
