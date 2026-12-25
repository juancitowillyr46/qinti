using FluentValidation;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Http;

internal static class PhoneValidation
{
    public static IRuleBuilderOptions<T, string?> Phone<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(phone => phone is null || PhoneNumber.Normalize(phone) is not null)
            .WithMessage("Escriba un número de celular válido, por ejemplo +57 300 000 0101.");
}
