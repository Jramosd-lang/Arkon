using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class MargenServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private OrdenTrabajoService _ordenService = null!;
    private DashboardService _dashboard = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _ordenService = new OrdenTrabajoService(_db.Factory);
        _dashboard = new DashboardService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task Margen_ProductoMasBordado_SumaCorrectamente()
    {
        // Producto de TestDb: precio 100, costo 50 → margen 50 por unidad.
        // Venta completada: 2 unidades del producto (margen 100) + 1 bordado (precio 100, margen 100).
        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Completado,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 300m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Camiseta Test", Cantidad = 2, PrecioUnitario = 100m,
                    SubtotalMonto = 200m, Estado = EstadoOrden.Completado,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId
                },
                new()
                {
                    Descripcion = "Bordado Camiseta Test - Frente", Cantidad = 1,
                    PrecioUnitario = 100m, SubtotalMonto = 100m,
                    Estado = EstadoOrden.Completado,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId,
                    EsServicio = true
                }
            }
        };
        await _ordenService.CrearAsync(orden);

        var reporte = await _dashboard.ObtenerMargenAsync(DateTime.Today.AddDays(-7), DateTime.Now, "semana");

        Assert.Equal(100m, reporte.TotalMargenProducto);  // (100 − 50) × 2
        Assert.Equal(100m, reporte.TotalMargenBordado);   // bordado al 100%
        Assert.Equal(200m, reporte.TotalMargen);

        var fila = Assert.Single(reporte.PorProducto);
        Assert.Equal("Camiseta Test", fila.Producto);
        Assert.Equal(100m, fila.MargenProducto);
        Assert.Equal(100m, fila.MargenBordado);

        // La serie debe tener buckets con etiquetas
        Assert.NotEmpty(reporte.Serie);
        Assert.True(reporte.Serie.Sum(p => p.MargenProducto) >= 100m);
    }

    [Fact]
    public async Task Margen_ServicioConCantidadMayorA1_NoMultiplicaDosVeces()
    {
        // Servicio de bordado: 2 unidades × 100 = subtotal 200. El margen debe ser 200,
        // no 400 (el SubtotalMonto ya incluye la cantidad).
        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Completado,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 200m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Servicio de bordado", Cantidad = 2, PrecioUnitario = 100m,
                    SubtotalMonto = 200m, Estado = EstadoOrden.Completado, EsServicio = true
                }
            }
        };
        await _ordenService.CrearAsync(orden);

        var reporte = await _dashboard.ObtenerMargenAsync(DateTime.Today.AddDays(-7), DateTime.Now, "semana");

        Assert.Equal(200m, reporte.TotalMargenBordado);
        Assert.Equal(0m, reporte.TotalMargenProducto);
    }

    [Fact]
    public async Task Margen_ProductoSinCosto_EsPrecioCompleto()
    {
        // Producto sin costo estimado registrado: margen = precio (aún así se computa)
        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Entregado,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 100m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Camiseta Test", Cantidad = 1, PrecioUnitario = 100m,
                    SubtotalMonto = 100m, Estado = EstadoOrden.Entregado,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId
                }
            }
        };
        await _ordenService.CrearAsync(orden);

        var reporte = await _dashboard.ObtenerMargenAsync(DateTime.Today.AddDays(-7), DateTime.Now, "mes");

        Assert.Equal(50m, reporte.TotalMargenProducto); // 100 − 50
    }
}
