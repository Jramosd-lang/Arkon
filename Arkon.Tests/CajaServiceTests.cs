using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

public sealed class CajaServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private CajaService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new CajaService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private async Task<PagoOrden> PagarAsync(decimal monto, string metodo, int ordenId)
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var pago = new PagoOrden
        {
            OrdenTrabajoId = ordenId,
            Fecha = DateTime.Now,
            Monto = monto,
            MetodoPago = metodo,
            UsuarioId = _db.UsuarioId
        };
        ctx.PagosOrden.Add(pago);
        await ctx.SaveChangesAsync();
        return pago;
    }

    private async Task<int> CrearOrdenRegistradaAsync(decimal total)
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var orden = new OrdenTrabajo
        {
            Numero = $"OT-T{Random.Shared.Next(100000, 999999)}",
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Entregado,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = total,
            FechaCreacion = DateTime.Now
        };
        ctx.OrdenesTrabajo.Add(orden);
        await ctx.SaveChangesAsync();
        return orden.Id;
    }

    [Fact]
    public async Task ResumenDia_SumaPorMetodoPago()
    {
        var o1 = await CrearOrdenRegistradaAsync(80m);
        var o2 = await CrearOrdenRegistradaAsync(20m);

        await PagarAsync(50m, MetodoPago.Efectivo, o1);
        await PagarAsync(30m, MetodoPago.Efectivo, o1);
        await PagarAsync(20m, MetodoPago.Tarjeta, o2);

        var resumen = await _service.ObtenerResumenDiaAsync(DateTime.Today);

        Assert.Equal(100m, resumen.TotalDiario);
        Assert.Equal(80m, resumen.TotalEfectivo);
        Assert.Equal(20m, resumen.TotalTarjeta);
        Assert.Equal(0m, resumen.TotalOtros);
        Assert.Equal(2, resumen.CantidadOrdenes); // órdenes distintas, no pagos
        Assert.Equal(80m, resumen.Desglose[MetodoPago.Efectivo]);
    }

    [Fact]
    public async Task ResumenDia_SinPagos_TodoEnCero()
    {
        var resumen = await _service.ObtenerResumenDiaAsync(DateTime.Today);
        Assert.Equal(0m, resumen.TotalDiario);
        Assert.Equal(0, resumen.CantidadOrdenes);
        Assert.Empty(resumen.Desglose);
    }

    [Fact]
    public async Task ResumenDia_IgnoraPagosDeOtrosDias()
    {
        var o1 = await CrearOrdenRegistradaAsync(50m);
        await using (var ctx = await _db.Factory.CreateDbContextAsync())
        {
            ctx.PagosOrden.Add(new PagoOrden
            {
                OrdenTrabajoId = o1,
                Fecha = DateTime.Today.AddDays(-1),
                Monto = 500m,
                MetodoPago = MetodoPago.Efectivo,
                UsuarioId = _db.UsuarioId
            });
            await ctx.SaveChangesAsync();
        }

        var resumen = await _service.ObtenerResumenDiaAsync(DateTime.Today);
        Assert.Equal(0m, resumen.TotalDiario);
    }
}
