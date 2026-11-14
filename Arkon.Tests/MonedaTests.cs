using LogicaNegocio.Constantes;
using Xunit;

namespace Arkon.Tests;

public class MonedaTests
{
    [Fact]
    public void Monto_IncluyeSimboloYSeparaMiles()
    {
        Moneda.SetSimbolo("$");
        var resultado = Moneda.Monto(1234.5m);
        Assert.Equal("$ 1.234,50", resultado);
    }

    [Fact]
    public void SetSimbolo_Vacio_VuelveADolar()
    {
        Moneda.SetSimbolo("USD");
        Assert.Equal("USD", Moneda.Simbolo);
        Moneda.SetSimbolo("  ");
        Assert.Equal("$", Moneda.Simbolo);
        Moneda.SetSimbolo("$");
    }

    [Theory]
    [InlineData(10.126, 10.13)]
    [InlineData(10.124, 10.12)]
    [InlineData(10.125, 10.13)] // AwayFromZero
    [InlineData(0, 0)]
    public void DesdeDouble_RedondeaADosDecimales(double entrada, decimal esperado)
    {
        Assert.Equal(esperado, Moneda.DesdeDouble(entrada));
    }

    [Fact]
    public void MontoSinDecimales_OmiteDecimales()
    {
        Moneda.SetSimbolo("$");
        Assert.Equal("$ 5.000", Moneda.MontoSinDecimales(5000m));
    }
}
