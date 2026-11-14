using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

public sealed class OrdenTrabajoServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private OrdenTrabajoService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new OrdenTrabajoService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private OrdenTrabajo NuevaVenta(int cantidad, decimal precio = 100m, string tipo = TipoOrden.Venta, string estado = EstadoOrden.Pendiente)
        => new()
        {
            TipoOrden = tipo,
            Estado = estado,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            ClienteId = _db.ClienteId,
            TotalMonto = precio * cantidad,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Camiseta Test",
                    Cantidad = cantidad,
                    PrecioUnitario = precio,
                    SubtotalMonto = precio * cantidad,
                    Estado = estado,
                    ProductoId = _db.ProductoId,
                    VarianteProductoId = _db.VarianteId
                }
            }
        };

    private async Task<int> StockActualAsync()
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        return await ctx.ExistenciasInventario
            .Where(e => e.Id == _db.ExistenciaId)
            .Select(e => e.CantidadDisponible)
            .FirstAsync();
    }

    // ─── Crear ───

    [Fact]
    public async Task CrearVenta_ConStockSuficiente_DescuentaYGeneraMovimiento()
    {
        var orden = await _service.CrearAsync(NuevaVenta(cantidad: 3));

        Assert.False(string.IsNullOrEmpty(orden.Numero));
        Assert.StartsWith("OT-", orden.Numero);
        Assert.Equal(7, await StockActualAsync());

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var movimientos = await ctx.MovimientosInventario
            .Where(m => m.ExistenciaId == _db.ExistenciaId)
            .ToListAsync();
        var salida = movimientos.Single(m => m.TipoMovimiento == "salida");
        Assert.Equal(3, salida.Cantidad);
        Assert.StartsWith($"Venta {orden.Numero}", salida.Observaciones);
    }

    [Fact]
    public async Task CrearVenta_StockInsuficiente_LanzaYNoDescuenta()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CrearAsync(NuevaVenta(cantidad: 11)));

        Assert.Equal(10, await StockActualAsync());
    }

    [Fact]
    public async Task CrearVenta_MismaVarianteEnDosLineas_SumaLaCantidadAntesDeDescontar()
    {
        var orden = NuevaVenta(6);
        orden.ItemsOrdenTrabajo.Add(new ItemOrdenTrabajo
        {
            Descripcion = "Camiseta Test", Cantidad = 6, PrecioUnitario = 100m,
            SubtotalMonto = 600m, Estado = EstadoOrden.Pendiente,
            ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearAsync(orden));
        Assert.Equal(10, await StockActualAsync());
    }

    [Fact]
    public async Task CrearCotizacion_NoDescuentaStock()
    {
        var cotizacion = await _service.CrearAsync(NuevaVenta(cantidad: 5, tipo: TipoOrden.Cotizacion, estado: EstadoOrden.Cotizacion));

        Assert.StartsWith("OT-", cotizacion.Numero);
        Assert.Equal(10, await StockActualAsync());
    }

    [Fact]
    public async Task CrearGeneraNumerosConsecutivos()
    {
        var a = await _service.CrearAsync(NuevaVenta(1));
        var b = await _service.CrearAsync(NuevaVenta(1));
        var numA = int.Parse(a.Numero["OT-".Length..]);
        var numB = int.Parse(b.Numero["OT-".Length..]);
        Assert.Equal(numA + 1, numB);
    }

    [Fact]
    public async Task CrearVenta_MismaClaveOperacion_NoDuplicaOrdenNiDescuentaDosVeces()
    {
        var clave = Guid.NewGuid().ToString("N");
        var primera = NuevaVenta(3);
        primera.ClaveOperacion = clave;
        var segunda = NuevaVenta(3);
        segunda.ClaveOperacion = clave;

        var creada = await _service.CrearAsync(primera);
        var reintentada = await _service.CrearAsync(segunda);

        Assert.Equal(creada.Id, reintentada.Id);
        Assert.Equal(7, await StockActualAsync());
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        Assert.Equal(1, await ctx.OrdenesTrabajo.CountAsync(o => o.ClaveOperacion == clave));
    }

    [Fact]
    public void FlujoEstados_NoPermiteEstadosDesconocidosNiRetrocesos()
    {
        Assert.False(FlujoEstadoOrden.PuedeCambiar("desconocido", EstadoOrden.Pendiente));
        Assert.False(FlujoEstadoOrden.PuedeCambiar(EstadoOrden.Entregado, EstadoOrden.Pendiente));
        Assert.True(FlujoEstadoOrden.PuedeCambiar(EstadoOrden.Pendiente, EstadoOrden.EnProceso));
        Assert.True(FlujoEstadoOrden.PuedeCambiar(EstadoOrden.Completado, EstadoOrden.Completado));
    }

    // ─── Cambiar estado ───

    [Fact]
    public async Task CambiarEstado_TransicionInvalida_Lanza()
    {
        var orden = await _service.CrearAsync(NuevaVenta(1));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CambiarEstadoAsync(orden.Id, EstadoOrden.Entregado));
    }

    [Fact]
    public async Task CambiarEstado_Valida_Avanza()
    {
        var orden = await _service.CrearAsync(NuevaVenta(1));
        await _service.CambiarEstadoAsync(orden.Id, EstadoOrden.EnProceso);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var estado = await ctx.OrdenesTrabajo
            .Where(o => o.Id == orden.Id)
            .Select(o => o.Estado)
            .FirstAsync();
        Assert.Equal(EstadoOrden.EnProceso, estado);
    }

    [Fact]
    public async Task CancelarOrden_RestauraStock()
    {
        var orden = await _service.CrearAsync(NuevaVenta(4));
        await _service.CambiarEstadoAsync(orden.Id, EstadoOrden.EnProceso);
        Assert.Equal(6, await StockActualAsync());

        await _service.CambiarEstadoAsync(orden.Id, EstadoOrden.Cancelado);

        Assert.Equal(10, await StockActualAsync());
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var entrada = await ctx.MovimientosInventario
            .SingleAsync(m => m.ExistenciaId == _db.ExistenciaId && m.TipoMovimiento == "entrada");
        Assert.Equal(4, entrada.Cantidad);
    }

    // ─── Pagos ───

    [Fact]
    public async Task RegistrarPago_ExcedeSaldo_Lanza()
    {
        var orden = await _service.CrearAsync(NuevaVenta(2, precio: 100m)); // total 200
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarPagoAsync(orden.Id, 250m, MetodoPago.Efectivo, _db.UsuarioId));
    }

    [Fact]
    public async Task RegistrarPago_Parcial_AcumulaYSaldoCorrecto()
    {
        var orden = await _service.CrearAsync(NuevaVenta(2, precio: 100m)); // total 200

        await _service.RegistrarPagoAsync(orden.Id, 50m, MetodoPago.Efectivo, _db.UsuarioId, "Anticipo");
        var saldo = await _service.ObtenerSaldoPendienteAsync(orden.Id);
        Assert.Equal(150m, saldo);

        await _service.RegistrarPagoAsync(orden.Id, 150m, MetodoPago.Tarjeta, _db.UsuarioId, "Saldo");
        Assert.Equal(0m, await _service.ObtenerSaldoPendienteAsync(orden.Id));
    }

    [Fact]
    public async Task RegistrarPago_MontoNegativo_Lanza()
    {
        var orden = await _service.CrearAsync(NuevaVenta(1));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarPagoAsync(orden.Id, 0m, MetodoPago.Efectivo, _db.UsuarioId));
    }

    [Fact]
    public async Task RegistrarPago_Cotizacion_Lanza()
    {
        var cotizacion = await _service.CrearAsync(NuevaVenta(1, tipo: TipoOrden.Cotizacion, estado: EstadoOrden.Cotizacion));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarPagoAsync(cotizacion.Id, 100m, MetodoPago.Efectivo, _db.UsuarioId));
    }

    [Fact]
    public async Task RegistrarPago_OrdenCancelada_Lanza()
    {
        var orden = await _service.CrearAsync(NuevaVenta(1));
        await _service.CambiarEstadoAsync(orden.Id, EstadoOrden.Cancelado);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarPagoAsync(orden.Id, 100m, MetodoPago.Efectivo, _db.UsuarioId));
    }

    // ─── Consultas ───

    [Fact]
    public async Task ObtenerVentas_ExcluyeCotizacionesYCanceladas()
    {
        await _service.CrearAsync(NuevaVenta(1, tipo: TipoOrden.Venta));
        await _service.CrearAsync(NuevaVenta(1, tipo: TipoOrden.Encargo, estado: EstadoOrden.Pendiente));
        await _service.CrearAsync(NuevaVenta(1, tipo: TipoOrden.Cotizacion, estado: EstadoOrden.Cotizacion));

        var ventas = await _service.ObtenerVentasAsync();
        Assert.Equal(2, ventas.Count);
        Assert.All(ventas, o => Assert.NotEqual(TipoOrden.Cotizacion, o.TipoOrden));

        var cotizaciones = await _service.ObtenerCotizacionesAsync();
        Assert.Single(cotizaciones);
    }

    [Fact]
    public async Task ListadosPaginados_FiltranPorNombreONumeroDeCelularDelCliente()
    {
        var venta = await _service.CrearAsync(NuevaVenta(1));
        var cotizacion = await _service.CrearAsync(
            NuevaVenta(1, tipo: TipoOrden.Cotizacion, estado: EstadoOrden.Cotizacion));

        var ventasPorNombre = await _service.ObtenerVentasPaginaAsync(false, null, 1, 10, "Juan");
        var ventasPorCelular = await _service.ObtenerVentasPaginaAsync(false, null, 1, 10, "300765");
        var cotizacionesPorCelular = await _service.ObtenerCotizacionesPaginaAsync(1, 10, "300765");
        var sinCoincidencias = await _service.ObtenerCotizacionesPaginaAsync(1, 10, "cliente inexistente");

        Assert.Contains(ventasPorNombre.Items, o => o.Id == venta.Id);
        Assert.Contains(ventasPorCelular.Items, o => o.Id == venta.Id);
        Assert.Contains(cotizacionesPorCelular.Items, o => o.Id == cotizacion.Id);
        Assert.Equal(0, sinCoincidencias.Total);
    }

    [Fact]
    public async Task LineaServicio_Bordado_NoDescuentaStock()
    {
        // Un cargo de servicio (bordado) referenciando un producto con inventario:
        // no valida stock y no genera movimientos — su precio completo es margen.
        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 5000m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Bordado Camiseta Test - Frente", Cantidad = 1,
                    PrecioUnitario = 5000m, SubtotalMonto = 5000m,
                    Estado = EstadoOrden.Pendiente,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId,
                    EsServicio = true
                }
            }
        };

        // La camiseta tenía stock 10 y el "bordado" sería cantidad 1 sobre ella:
        // si EsServicio no se respetara, validaría contra el stock del producto.
        var stockAntes = await StockActualAsync();

        var creada = await _service.CrearAsync(orden);

        Assert.Equal(stockAntes, await StockActualAsync()); // stock intacto

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var movimientos = await ctx.MovimientosInventario
            .CountAsync(m => m.ExistenciaId == _db.ExistenciaId);
        Assert.Equal(0, movimientos); // sin movimientos de inventario
    }

    [Fact]
    public async Task BuscarPorNumero_EncuentraCoincidenciasParciales()
    {
        var orden = await _service.CrearAsync(NuevaVenta(1));
        var sufijo = orden.Numero[4..]; // últimos dígitos del número

        var encontradas = await _service.BuscarPorNumeroAsync(sufijo);
        Assert.Contains(encontradas, o => o.Id == orden.Id);
    }

    // ─── Reglas de requiere_inventario ───

    private async Task<(int ProductoId, int VarianteId)> CrearProductoAsync(bool requiereInventario, bool conExistencias)
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var producto = new Producto
        {
            Nombre = $"Producto {(requiereInventario ? "Con" : "Sin")} Inventario {Guid.NewGuid():N}"[..40],
            UnidadMedida = "unidad",
            PrecioBase = 50m,
            RequiereInventario = requiereInventario,
            Estado = Estado.Activo,
            FechaAdicion = DateTime.Now,
            CategoriaId = 1,
            CodigoSku = $"CAT-{Guid.NewGuid().ToString("N")[..10]}"
        };
        ctx.Productos.Add(producto);
        await ctx.SaveChangesAsync();

        var variante = new VarianteProducto
        {
            ProductoId = producto.Id,
            Nombre = "Estándar",
            CodigoVariante = $"STD-{Guid.NewGuid().ToString("N")[..8]}",
            Estado = Estado.Activo
        };
        ctx.VariantesProductos.Add(variante);
        await ctx.SaveChangesAsync();

        if (conExistencias)
        {
            ctx.ExistenciasInventario.Add(new ExistenciaInventario
            {
                VarianteId = variante.Id,
                UbicacionId = _db.UbicacionId,
                CantidadDisponible = 0,
                FechaActualizacion = DateTime.Now
            });
            await ctx.SaveChangesAsync();
        }

        return (producto.Id, variante.Id);
    }

    [Fact]
    public async Task VentaProductoSinInventario_SeVendeLibre_SinTocarStock()
    {
        // Producto requiere_inventario=false CON variante y existencia en 0:
        // se puede vender sin importar el stock y no genera movimientos.
        var (productoId, varianteId) = await CrearProductoAsync(requiereInventario: false, conExistencias: true);

        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 100m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Servicio libre", Cantidad = 999, PrecioUnitario = 100m,
                    SubtotalMonto = 100m * 999, Estado = EstadoOrden.Pendiente,
                    ProductoId = productoId, VarianteProductoId = varianteId
                }
            }
        };

        var creada = await _service.CrearAsync(orden); // NO debe lanzar
        Assert.StartsWith("OT-", creada.Numero);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var existencia = await ctx.ExistenciasInventario.FirstAsync(e => e.VarianteId == varianteId);
        var movimientos = await ctx.MovimientosInventario
            .CountAsync(m => m.ExistenciaId == existencia.Id);
        Assert.Equal(0, movimientos); // no descuenta nada
    }

    [Fact]
    public async Task VentaProductoConInventario_SinFilasDeExistencia_Lanza()
    {
        // Producto con requiere_inventario=true pero sin filas de existencia: stock 0
        var (productoId, varianteId) = await CrearProductoAsync(requiereInventario: true, conExistencias: false);

        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 50m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Producto sin registro", Cantidad = 1, PrecioUnitario = 50m,
                    SubtotalMonto = 50m, Estado = EstadoOrden.Pendiente,
                    ProductoId = productoId, VarianteProductoId = varianteId
                }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearAsync(orden));
        Assert.Contains("Stock insuficiente", ex.Message);
    }

    [Fact]
    public async Task VentaProductoConInventario_SinVariante_Lanza()
    {
        // Producto con requiere_inventario=true y NINGUNA variante: no hay stock que rastrear → bloqueado
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var producto = new Producto
        {
            Nombre = "Solo Inventario Sin Variante",
            UnidadMedida = "unidad",
            PrecioBase = 50m,
            RequiereInventario = true,
            Estado = Estado.Activo,
            FechaAdicion = DateTime.Now,
            CategoriaId = 1,
            CodigoSku = $"CAT-{Guid.NewGuid().ToString("N")[..10]}"
        };
        ctx.Productos.Add(producto);
        await ctx.SaveChangesAsync();

        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 50m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Producto sin variante", Cantidad = 1, PrecioUnitario = 50m,
                    SubtotalMonto = 50m, Estado = EstadoOrden.Pendiente,
                    ProductoId = producto.Id, VarianteProductoId = null
                }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearAsync(orden));
        Assert.Contains("Stock insuficiente", ex.Message);
    }

    [Fact]
    public async Task VentaMixta_SoloDescuentaElProductoConInventario()
    {
        // Carrito mixto: 1 producto con inventario (stock 10, pide 2) + 1 sin inventario (pide 50)
        var (sinInvId, sinInvVarianteId) = await CrearProductoAsync(requiereInventario: false, conExistencias: true);

        var orden = new OrdenTrabajo
        {
            TipoOrden = TipoOrden.Venta,
            Estado = EstadoOrden.Pendiente,
            Prioridad = Prioridad.Normal,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 300m,
            ItemsOrdenTrabajo = new List<ItemOrdenTrabajo>
            {
                new()
                {
                    Descripcion = "Camiseta Test", Cantidad = 2, PrecioUnitario = 100m,
                    SubtotalMonto = 200m, Estado = EstadoOrden.Pendiente,
                    ProductoId = _db.ProductoId, VarianteProductoId = _db.VarianteId
                },
                new()
                {
                    Descripcion = "Servicio libre", Cantidad = 50, PrecioUnitario = 2m,
                    SubtotalMonto = 100m, Estado = EstadoOrden.Pendiente,
                    ProductoId = sinInvId, VarianteProductoId = sinInvVarianteId
                }
            }
        };

        await _service.CrearAsync(orden);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var stockConInventario = await ctx.ExistenciasInventario
            .Where(e => e.Id == _db.ExistenciaId)
            .Select(e => e.CantidadDisponible)
            .FirstAsync();
        Assert.Equal(8, stockConInventario); // solo se descuenta el que requiere inventario
    }

    [Fact]
    public async Task EditarOrden_ReemplazaItems_NoDuplicaNiAjustaDosVecesElStock()
    {
        var orden = await _service.CrearAsync(
            NuevaVenta(cantidad: 1, tipo: TipoOrden.Encargo, estado: EstadoOrden.Pendiente));

        // Edición: misma línea, cantidad 1 → 2
        var editada = await _service.ObtenerPorIdAsync(orden.Id);
        Assert.NotNull(editada);
        editada!.ItemsOrdenTrabajo.Single().Cantidad = 2;
        editada.SubtotalMonto = 200m;
        editada.TotalMonto = 200m;

        await _service.ActualizarAsync(editada);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var items = await ctx.ItemsOrdenTrabajo
            .Where(i => i.OrdenTrabajoId == orden.Id)
            .ToListAsync();

        var unico = Assert.Single(items);       // no debe quedar el ítem viejo + el nuevo
        Assert.Equal(2, unico.Cantidad);        // se conserva la edición
        Assert.Equal(8, await StockActualAsync()); // 10 − 1 inicial − 1 delta
    }

    [Fact]
    public async Task ObtenerConPagosEnFecha_IncluyeOrdenCreadaAntesCobradaHoy()
    {
        var orden = await _service.CrearAsync(
            NuevaVenta(cantidad: 1, tipo: TipoOrden.Encargo, estado: EstadoOrden.Pendiente));

        // La orden se creó ayer, pero el cobro es de hoy.
        await using (var ctx = await _db.Factory.CreateDbContextAsync())
        {
            var entidad = await ctx.OrdenesTrabajo.FindAsync(orden.Id);
            entidad!.FechaCreacion = DateTime.Today.AddDays(-1);
            await ctx.SaveChangesAsync();
        }
        await _service.RegistrarPagoAsync(orden.Id, 50m, MetodoPago.Efectivo, _db.UsuarioId);

        var conPagos = await _service.ObtenerConPagosEnFechaAsync(DateTime.Today);

        Assert.Contains(conPagos, o => o.Id == orden.Id);
    }
}
