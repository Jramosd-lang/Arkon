using AccesoDatos.Contexto;
using Arkon.Tests.Infraestructura;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests
{
    public class OrdenTrabajoServiceTests : TestBase
    {
        [Fact]
        public async Task CrearVenta_ConAgregadoMultiSede_DescuentaStockConsumeSedeConMasStockPrimero()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var sedeA = await db.CrearSedeAsync("Sede A");
            var sedeB = await db.CrearSedeAsync("Sede B");
            var (_, variante) = await db.CrearProductoConVarianteAsync("Camiseta Bordada", "Talla M");
            var existenciaA = await db.CrearExistenciaAsync(variante, sedeA, 3);
            var existenciaB = await db.CrearExistenciaAsync(variante, sedeB, 5);

            var servicio = Db.Servicio<OrdenTrabajoService>();
            var orden = new OrdenTrabajo
            {
                Estado = EstadoOrden.Completado,
                Prioridad = Prioridad.Normal,
                TipoOrden = TipoOrden.Venta,
                UsuarioId = usuario.Id,
                ItemsOrdenTrabajo =
                {
                    new ItemOrdenTrabajo
                    {
                        Descripcion = "Camiseta Bordada Talla M",
                        Cantidad = 6,
                        PrecioUnitario = 10000m,
                        Estado = EstadoOrden.Completado,
                        ProductoId = variante.ProductoId,
                        VarianteProductoId = variante.Id,
                    },
                },
            };

            await servicio.CrearAsync(orden);

            await using var verificacion = Db.CrearContexto();
            var existencias = await verificacion.ExistenciasInventario
                .Where(e => e.VarianteId == variante.Id)
                .ToDictionaryAsync(e => e.Id);

            // El agregado multi-sede era 3 + 5 = 8; se consumen 6 empezando por
            // la sede con más stock (B: 5 → 0) y el resto de A (3 → 2).
            Assert.Equal(2, existencias[existenciaA.Id].CantidadDisponible);
            Assert.Equal(0, existencias[existenciaB.Id].CantidadDisponible);

            var movimientos = await verificacion.MovimientosInventario
                .Where(m => m.ExistenciaId == existenciaA.Id || m.ExistenciaId == existenciaB.Id)
                .ToListAsync();
            Assert.Equal(2, movimientos.Count);
            Assert.All(movimientos, m => Assert.Equal(TipoMovimiento.Salida, m.TipoMovimiento));
            Assert.All(movimientos, m => Assert.Equal(usuario.Id, m.UsuarioId));
            Assert.Equal(6, movimientos.Sum(m => m.Cantidad));
        }

        [Fact]
        public async Task CrearVenta_StockInsuficiente_LanzaYNoAlteraInventario()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var sedeA = await db.CrearSedeAsync("Sede A");
            var sedeB = await db.CrearSedeAsync("Sede B");
            var (_, variante) = await db.CrearProductoConVarianteAsync("Gorra Bordada", "Única");
            var existenciaA = await db.CrearExistenciaAsync(variante, sedeA, 3);
            var existenciaB = await db.CrearExistenciaAsync(variante, sedeB, 5);

            var servicio = Db.Servicio<OrdenTrabajoService>();
            var orden = new OrdenTrabajo
            {
                Estado = EstadoOrden.Completado,
                Prioridad = Prioridad.Normal,
                TipoOrden = TipoOrden.Venta,
                UsuarioId = usuario.Id,
                ItemsOrdenTrabajo =
                {
                    new ItemOrdenTrabajo
                    {
                        Descripcion = "Gorra Bordada",
                        Cantidad = 9,
                        PrecioUnitario = 20000m,
                        Estado = EstadoOrden.Completado,
                        ProductoId = variante.ProductoId,
                        VarianteProductoId = variante.Id,
                    },
                },
            };

            var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.CrearAsync(orden));
            Assert.Contains("Stock insuficiente", excepcion.Message);

            await using var verificacion = Db.CrearContexto();
            var existencias = await verificacion.ExistenciasInventario
                .Where(e => e.VarianteId == variante.Id)
                .ToDictionaryAsync(e => e.Id);
            Assert.Equal(3, existencias[existenciaA.Id].CantidadDisponible);
            Assert.Equal(5, existencias[existenciaB.Id].CantidadDisponible);
            Assert.Empty(await verificacion.MovimientosInventario.ToListAsync());
        }

        [Fact]
        public async Task CancelarEncargo_RestauraStockYRegistraMovimientoEntrada()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var sede = await db.CrearSedeAsync("Sede Única");
            var (_, variante) = await db.CrearProductoConVarianteAsync("Chaqueta", "Talla L");
            var existencia = await db.CrearExistenciaAsync(variante, sede, 10);

            var servicio = Db.Servicio<OrdenTrabajoService>();
            var encargo = new OrdenTrabajo
            {
                Estado = EstadoOrden.Pendiente,
                Prioridad = Prioridad.Normal,
                TipoOrden = TipoOrden.Encargo,
                UsuarioId = usuario.Id,
                ItemsOrdenTrabajo =
                {
                    new ItemOrdenTrabajo
                    {
                        Descripcion = "Chaqueta Talla L",
                        Cantidad = 4,
                        PrecioUnitario = 50000m,
                        Estado = EstadoOrden.Pendiente,
                        ProductoId = variante.ProductoId,
                        VarianteProductoId = variante.Id,
                    },
                },
            };
            await servicio.CrearAsync(encargo);

            await using var verificacionIntermedia = Db.CrearContexto();
            var stockTrasCreacion = await verificacionIntermedia.ExistenciasInventario
                .AsNoTracking()
                .SingleAsync(e => e.Id == existencia.Id);
            Assert.Equal(6, stockTrasCreacion.CantidadDisponible);

            await servicio.CambiarEstadoAsync(encargo.Id, EstadoOrden.Cancelado);

            await using var verificacion = Db.CrearContexto();
            var stockFinal = await verificacion.ExistenciasInventario
                .AsNoTracking()
                .SingleAsync(e => e.Id == existencia.Id);
            Assert.Equal(10, stockFinal.CantidadDisponible);

            var cancelacion = await verificacion.MovimientosInventario
                .AsNoTracking()
                .SingleAsync(m => m.ExistenciaId == existencia.Id && m.TipoReferencia == "cancelacion");
            Assert.Equal(TipoMovimiento.Entrada, cancelacion.TipoMovimiento);
            Assert.Equal(4, cancelacion.Cantidad);
            Assert.Equal(usuario.Id, cancelacion.UsuarioId);
        }

        [Fact]
        public async Task CambiarEstado_TransicionInvalida_Lanza()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var entregada = await db.CrearOrdenDirectaAsync(
                usuario, TipoOrden.Encargo, EstadoOrden.Entregado, total: 0m);

            var servicio = Db.Servicio<OrdenTrabajoService>();

            var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.CambiarEstadoAsync(entregada.Id, EstadoOrden.Pendiente));
            Assert.Contains("Transición inválida", excepcion.Message);
        }

        [Fact]
        public async Task RegistrarPago_NoPermiteSobrePagoNiMontosNoPositivos()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var orden = await db.CrearOrdenDirectaAsync(
                usuario, TipoOrden.Venta, EstadoOrden.Completado, total: 100m);

            var servicio = Db.Servicio<OrdenTrabajoService>();
            Assert.Equal(100m, await servicio.ObtenerSaldoPendienteAsync(orden.Id));

            var pago = await servicio.RegistrarPagoAsync(orden.Id, 60m, MetodoPago.Efectivo, usuario.Id);
            Assert.Equal(60m, pago.Monto);
            Assert.Equal(1, await db.PagosOrden.CountAsync(p => p.OrdenTrabajoId == orden.Id));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.RegistrarPagoAsync(orden.Id, 50m, MetodoPago.Efectivo, usuario.Id));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.RegistrarPagoAsync(orden.Id, 0m, MetodoPago.Efectivo, usuario.Id));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.RegistrarPagoAsync(orden.Id, -10m, MetodoPago.Tarjeta, usuario.Id));

            Assert.Equal(40m, await servicio.ObtenerSaldoPendienteAsync(orden.Id));
            Assert.Equal(1, await db.PagosOrden.CountAsync(p => p.OrdenTrabajoId == orden.Id));
        }
    }
}
