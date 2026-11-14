using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

/// <summary>Pruebas de integración de los recorridos de negocio que atraviesan varios servicios.</summary>
public sealed class FlujosCriticosTests : IAsyncLifetime
{
    private TestDb _db = null!;

    public async Task InitializeAsync() => _db = await TestDb.CrearAsync();
    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task VentaPagoCajaYReporte_ConservanLosTotales()
    {
        var ordenes = new OrdenTrabajoService(_db.Factory);
        var caja = new CajaService(_db.Factory);
        var reportes = new ReporteService(_db.Factory);
        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            ClienteId = _db.ClienteId,
            TotalMonto = 200m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new() { Descripcion = "Camiseta Test", Cantidad = 2, PrecioUnitario = 100m,
                    SubtotalMonto = 200m, Estado = EstadoOrden.Pendiente,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId }
            }
        };

        var creada = await ordenes.CrearAsync(orden);
        await ordenes.RegistrarPagoAsync(creada.Id, 200m, MetodoPago.Efectivo, _db.UsuarioId);
        await ordenes.CambiarEstadoAsync(creada.Id, EstadoOrden.EnProceso);
        await ordenes.CambiarEstadoAsync(creada.Id, EstadoOrden.Entregado);

        var resumen = await caja.ObtenerResumenDiaAsync(DateTime.Today);
        Assert.Equal(200m, resumen.TotalDiario);
        Assert.Equal(200m, resumen.TotalEfectivo);
        Assert.Equal(1, resumen.CantidadOrdenes);

        var reporte = new ReporteDiario
        {
            Fecha = DateTime.Today.ToString("yyyy-MM-dd"), NombreEmpresa = "Prueba",
            TotalDiario = resumen.TotalDiario, TotalEfectivo = resumen.TotalEfectivo,
            CantidadOrdenes = resumen.CantidadOrdenes, HoraCierre = DateTime.Now.ToString("HH:mm"),
            CerradoPor = "Admin Test", Desglose = resumen.Desglose
        };
        await reportes.GuardarAsync(reporte);
        var persistido = await reportes.ObtenerPorFechaAsync(DateTime.Today);
        Assert.NotNull(persistido);
        Assert.Equal(200m, persistido!.TotalDiario);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        Assert.Equal(8, await ctx.ExistenciasInventario.Where(e => e.Id == _db.ExistenciaId)
            .Select(e => e.CantidadDisponible).SingleAsync());
    }

    [Fact]
    public async Task PermisosPorAccion_ReflejanExactamenteElRolDelUsuario()
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var vendedor = await ctx.Usuarios.Include(u => u.Rol).ThenInclude(r => r.Permisos)
            .FirstAsync(u => u.Id == _db.UsuarioId);
        vendedor.RolId = 2;
        vendedor.Rol = await ctx.Roles.Include(r => r.Permisos).FirstAsync(r => r.Id == 2);
        await ctx.SaveChangesAsync();

        var estado = new GlobalState();
        estado.SetUsuario(vendedor);
        Assert.True(estado.PuedeCrear("pedidos"));
        Assert.True(estado.PuedeEditar("ventas"));
        Assert.False(estado.PuedeEliminar("ventas"));
        Assert.False(estado.PuedeVer("inventario"));
    }
}
