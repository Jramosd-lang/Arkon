using AccesoDatos.Contexto;
using Arkon.Tests.Infraestructura;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests
{
    public class CajaServiceTests : TestBase
    {
        [Fact]
        public async Task TotalesDelDia_SalenDeLosPagosRegistrados()
        {
            await using var db = Db.CrearContexto();
            var usuario = await db.CrearUsuarioAsync();
            var ordenUno = await db.CrearOrdenDirectaAsync(
                usuario, TipoOrden.Venta, EstadoOrden.Completado, total: 60m);
            var ordenDos = await db.CrearOrdenDirectaAsync(
                usuario, TipoOrden.Venta, EstadoOrden.Completado, total: 40m);

            var servicioOrdenes = Db.Servicio<OrdenTrabajoService>();
            await servicioOrdenes.RegistrarPagoAsync(ordenUno.Id, 60m, MetodoPago.Efectivo, usuario.Id);
            await servicioOrdenes.RegistrarPagoAsync(ordenDos.Id, 40m, MetodoPago.Tarjeta, usuario.Id);

            // Pago de ayer insertado directo (la caja de hoy no debe verlo).
            var hoy = DateTime.Today.AddHours(12);
            var ayer = hoy.AddDays(-1);
            db.PagosOrden.Add(new PagoOrden
            {
                OrdenTrabajoId = ordenUno.Id,
                Fecha = ayer,
                Monto = 50m,
                MetodoPago = MetodoPago.Efectivo,
                UsuarioId = usuario.Id,
            });
            await db.SaveChangesAsync();

            var caja = Db.Servicio<CajaService>();
            Assert.Equal(100m, await caja.ObtenerTotalDiarioAsync(hoy));
            Assert.Equal(60m, await caja.ObtenerTotalEfectivoAsync(hoy));
            Assert.Equal(40m, await caja.ObtenerTotalTarjetaAsync(hoy));
            Assert.Equal(2, await caja.ObtenerCantidadOrdenesAsync(hoy));

            var desglose = await caja.ObtenerDesglosePorMetodoPagoAsync(hoy);
            Assert.Equal(2, desglose.Count);
            Assert.Equal(60m, desglose[MetodoPago.Efectivo]);
            Assert.Equal(40m, desglose[MetodoPago.Tarjeta]);

            Assert.Equal(50m, await caja.ObtenerTotalDiarioAsync(ayer));
        }
    }
}
