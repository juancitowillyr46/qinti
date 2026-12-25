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
        RuleFor(x => x.Text).MaximumLength(OutboundMessage.MaxTextLength);
        RuleFor(x => x.Text).NotEmpty().When(x => x.Type is not SimulatorMessageType.Image);
        RuleFor(x => x.ButtonId).NotEmpty().MaximumLength(MaxIdLength).When(x => x.Type is SimulatorMessageType.ButtonReply or SimulatorMessageType.ListReply);
        RuleFor(x => x.ButtonId).Null().When(x => x.Type is SimulatorMessageType.Text or SimulatorMessageType.Image);
        RuleFor(x => x.Image)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(image => image!.Length <= InboundImage.MaxBytes && InboundImage.MimeTypeOf(image) is not null)
            .WithMessage("La imagen debe ser un JPEG o un PNG de hasta 5 MB.")
            .When(x => x.Type is SimulatorMessageType.Image);
        RuleFor(x => x.Image).Null().When(x => x.Type is not SimulatorMessageType.Image);
    }
}
