using FluentValidation;
using Qinti.Api.Infrastructure.Http;

namespace Qinti.Api.Features.Simulator;

internal sealed class ChatQueryValidator : AbstractValidator<ChatQuery>
{
    public ChatQueryValidator()
    {
        RuleFor(x => x.ChannelId).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty().Phone();
    }
}
