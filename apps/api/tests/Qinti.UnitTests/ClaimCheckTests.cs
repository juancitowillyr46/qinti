using Qinti.Api.Agent;

namespace Qinti.UnitTests;

public sealed class ClaimCheckTests
{
    private static readonly int[] KnownAmounts = [14000, 3000, 17000];

    // docs/testing.md 2: the model says it did something that no function did.
    [Theory]
    [InlineData("Listo, ya confirmé su pedido.", false, true)]
    [InlineData("Su pedido ya está en preparación.", false, true)]
    [InlineData("Le anoté un almuerzo con pollo guisado.", false, true)]
    [InlineData("Le anoté un almuerzo con pollo guisado.", true, false)]
    [InlineData("Listo, cancelé su pedido.", true, true)]
    [InlineData("¿Desea confirmar su pedido?", false, false)]
    [InlineData("Todavía no he confirmado su pedido.", false, false)]
    [InlineData("El almuerzo cuesta $14.000 y el domicilio $3.000.", false, false)]
    [InlineData("Son $15.000 en total.", false, true)]
    public void Catches_what_the_model_says_was_done_when_it_was_not(string reply, bool orderChanged, bool isFalse) =>
        Assert.Equal(isFalse, ClaimCheck.IsFalse(reply, orderChanged, KnownAmounts));
}
