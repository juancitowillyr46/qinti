using Qinti.Api.Agent;

namespace Qinti.UnitTests;

public sealed class ClaimCheckTests
{
    private static readonly int[] KnownAmounts = [14000, 3000, 17000];

    // docs/testing.md 2: the model says it did something that no function did.
    [Theory]
    [InlineData("Listo, ya confirmé su pedido.", false, true)]
    [InlineData("Su pedido ya está en preparación.", false, true)]
    [InlineData("Perfecto, su almuerzo con pollo guisado está listo para recoger.", true, true)]
    [InlineData("Su almuerzo con pescado frito estará listo para recoger en nuestro local.", true, true)]
    [InlineData("¿Está listo para pedir?", false, false)]
    [InlineData("Le anoté un almuerzo con pollo guisado.", false, true)]
    [InlineData("Le anoté un almuerzo con pollo guisado.", true, false)]
    [InlineData("Listo, cancelé su pedido.", true, true)]
    [InlineData("Perfecto, su pedido se ha realizado para entrega a domicilio.", true, true)]
    [InlineData("Gracias, Óscar. Ya tengo su dirección.", false, true)]
    [InlineData("Se ha guardado su pedido, Claudia Ríos.", false, true)]
    [InlineData("Entendido. Voy a agregar dos churrascos.", false, true)]
    [InlineData("¿Desea confirmar su pedido?", false, false)]
    [InlineData("Todavía no he confirmado su pedido.", false, false)]
    [InlineData("El almuerzo cuesta $14.000 y el domicilio $3.000.", false, false)]
    [InlineData("Son $15.000 en total.", false, true)]
    public void Catches_what_the_model_says_was_done_when_it_was_not(string reply, bool orderChanged, bool isFalse) =>
        Assert.Equal(isFalse, ClaimCheck.IsFalse(reply, orderChanged, KnownAmounts));
}
