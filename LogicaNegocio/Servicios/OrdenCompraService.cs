using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class OrdenCompraService : IOrdenCompraService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public OrdenCompraService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<OrdenCompra>> ObtenerTodasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesCompra
                .AsNoTracking()
                .Include(o => o.Proveedor)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                        .ThenInclude(v => v.Producto)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<(List<OrdenCompra> Items, int Total)> ObtenerPaginaAsync(
            string? estado, string? termino, int pagina, int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
            await using var context = await _contextFactory.CreateDbContextAsync();
            var query = context.OrdenesCompra.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(estado)) query = query.Where(o => o.Estado == estado);
            if (!string.IsNullOrWhiteSpace(termino))
            {
                var patron = $"%{termino.Trim()}%";
                query = query.Where(o => EF.Functions.Like(o.Numero, patron)
                    || (o.Proveedor.NombreComercial != null && EF.Functions.Like(o.Proveedor.NombreComercial, patron))
                    || EF.Functions.Like(o.Proveedor.PrimerNombre, patron));
            }
            var total = await query.CountAsync();
            var items = await query.Include(o => o.Proveedor).Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenCompra).ThenInclude(i => i.Variante).ThenInclude(v => v.Producto)
                .OrderByDescending(o => o.FechaCreacion).Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina).ToListAsync();
            return (items, total);
        }

        public async Task<OrdenCompra?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesCompra
                .AsNoTracking()
                .Include(o => o.Proveedor)
                .Include(o => o.Usuario)
                .Include(o => o.UbicacionDestino)
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                        .ThenInclude(v => v.Producto)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<OrdenCompra> CrearAsync(OrdenCompra orden)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();

            // Defensa en profundidad (la UI ya lo valida, pero el servicio es la autoridad):
            // proveedor activo y todos los ítems dentro de su catálogo de productos.
            var proveedor = await context.Proveedores.FindAsync(orden.ProveedorId)
                ?? throw new InvalidOperationException("El proveedor de la orden no existe.");
            if (proveedor.Estado != Estado.Activo)
                throw new InvalidOperationException($"El proveedor {proveedor.PrimerNombre} {proveedor.PrimerApellido} está inactivo. Actívalo antes de crear órdenes.");

            var catalogo = await context.ProveedoresProductos
                .Where(pp => pp.ProveedorId == orden.ProveedorId)
                .Select(pp => pp.VarianteProductoId)
                .ToListAsync();
            var catalogoSet = catalogo.ToHashSet();

            var fueraDeCatalogo = orden.ItemsOrdenCompra
                .Where(i => !catalogoSet.Contains(i.VarianteId))
                .Select(i => i.VarianteId)
                .Distinct()
                .ToList();
            if (fueraDeCatalogo.Any())
                throw new InvalidOperationException(
                    $"Hay {fueraDeCatalogo.Count} ítem(s) que no pertenecen al catálogo del proveedor. Edita el proveedor y agrégale esos productos.");

            orden.FechaCreacion = DateTime.Now;
            orden.Numero = await GenerarNumeroAsync(context);
            context.OrdenesCompra.Add(orden);
            await context.SaveChangesAsync();
            return orden;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        public async Task<OrdenCompra> ActualizarAsync(OrdenCompra orden)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var viejos = await context.ItemsOrdenCompra
                .Where(i => i.OrdenCompraId == orden.Id).ToListAsync();
            context.ItemsOrdenCompra.RemoveRange(viejos);
            foreach (var item in orden.ItemsOrdenCompra) item.Id = 0;
            context.OrdenesCompra.Update(orden);
            await context.SaveChangesAsync();
            return orden;
        }

        /// <summary>
        /// Registra la recepción de una OC en UNA sola transacción: entrada de stock +
        /// movimientos + CantidadRecibida + estado de la orden. Las cantidades se
        /// ajustan (clamp) al pendiente de cada ítem para impedir sobre-recepción.
        /// </summary>
        public async Task<OrdenCompra> RegistrarRecepcionAsync(
            int ordenId, IEnumerable<(int ItemId, int Cantidad)> recepciones, int usuarioId, string? observaciones = null)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();

            var orden = await context.OrdenesCompra
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                .FirstOrDefaultAsync(o => o.Id == ordenId)
                ?? throw new InvalidOperationException("La orden de compra no existe.");

            if (orden.Estado is "cancelada" or "recibida")
                throw new InvalidOperationException("No se puede registrar una recepción en una orden cancelada o ya recibida.");

            var recepcionesPorItem = recepciones.Where(r => r.Cantidad > 0)
                .GroupBy(r => r.ItemId)
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Cantidad));
            if (recepcionesPorItem.Count == 0)
                throw new InvalidOperationException("Indica al menos una cantidad a recibir.");
            var idsValidos = orden.ItemsOrdenCompra.Select(i => i.Id).ToHashSet();
            var invalidos = recepcionesPorItem.Keys.Where(id => !idsValidos.Contains(id)).ToList();
            if (invalidos.Count > 0)
                throw new InvalidOperationException("La recepción contiene ítems que no pertenecen a la orden de compra.");
            var obsRecepcion = $"Recepción OC {orden.Numero}" + (string.IsNullOrEmpty(observaciones) ? "" : $" · {observaciones}");

            foreach (var item in orden.ItemsOrdenCompra)
            {
                if (!recepcionesPorItem.TryGetValue(item.Id, out var solicitada)) continue;

                var pendiente = item.CantidadOrdenada - item.CantidadRecibida;
                var cantidad = Math.Min(solicitada, pendiente);
                if (cantidad <= 0) continue;

                var varianteId = item.VarianteId;
                // Preferir la existencia de la sede destino de la OC
                var existencia = await context.ExistenciasInventario.FirstOrDefaultAsync(
                    e => e.VarianteId == varianteId && e.UbicacionId == orden.UbicacionDestinoId);
                if (existencia is null)
                    existencia = await context.ExistenciasInventario.FirstOrDefaultAsync(e => e.VarianteId == varianteId);
                if (existencia is null)
                    throw new InvalidOperationException(
                        $"No existe registro de inventario para la variante {varianteId}. Cree la existencia antes de recibir.");

                existencia.CantidadDisponible += cantidad;
                existencia.FechaActualizacion  = DateTime.Now;

                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = cantidad,
                    TipoMovimiento  = "entrada",
                    TipoReferencia  = "recepcion_compra",
                    Observaciones   = obsRecepcion,
                    UsuarioId       = usuarioId,
                    FechaMovimiento = DateTime.Now
                });

                item.CantidadRecibida += cantidad;
            }

            var todosCompletos = orden.ItemsOrdenCompra.All(i => i.CantidadRecibida >= i.CantidadOrdenada);
            var algunoRecibido = orden.ItemsOrdenCompra.Any(i => i.CantidadRecibida > 0);
            orden.Estado = todosCompletos ? "recibida"
                         : algunoRecibido ? "parcial"
                         : "pendiente";

            await context.SaveChangesAsync();
            await tx.CommitAsync();

            return await ObtenerPorIdAsync(ordenId) ?? orden;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        public async Task CambiarEstadoAsync(int id, string estado)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesCompra.FindAsync(id);
            if (orden is null) return;
            orden.Estado = estado;
            await context.SaveChangesAsync();
        }

        public async Task<List<Proveedor>> ObtenerProveedoresAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Proveedores
                .AsNoTracking()
                .OrderBy(p => p.PrimerNombre)
                .ToListAsync();
        }

        public async Task<List<ProveedorProducto>> ObtenerTodosProductosProveedoresAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ProveedoresProductos
                .AsNoTracking()
                .Include(pp => pp.Variante)
                    .ThenInclude(v => v.Producto)
                .ToListAsync();
        }

        public async Task<List<ProveedorProducto>> ObtenerProductosProveedorAsync(int proveedorId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ProveedoresProductos
                .AsNoTracking()
                .Include(pp => pp.Variante)
                    .ThenInclude(v => v.Producto)
                .Where(pp => pp.ProveedorId == proveedorId)
                .ToListAsync();
        }

        /// <summary>
        /// Crea o actualiza un proveedor junto con su catálogo de productos.
        /// Rechaza proveedores sin al menos un producto. Transaccional.
        /// </summary>
        public async Task<Proveedor> GuardarProveedorAsync(Proveedor proveedor, IReadOnlyCollection<ProveedorProducto> productos)
        {
            if (productos.Count == 0)
                throw new InvalidOperationException(
                    "Un proveedor necesita al menos un producto en su catálogo. Agrega productos antes de guardar.");

            if (productos.GroupBy(p => p.VarianteProductoId).Any(g => g.Count() > 1))
                throw new InvalidOperationException("El catálogo del proveedor tiene productos duplicados.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();

            if (proveedor.Id == 0)
            {
                proveedor.FechaRegistro = DateTime.Now;
                proveedor.Codigo = await GenerarCodigoProveedorAsync(context);
                context.Proveedores.Add(proveedor);
                await context.SaveChangesAsync();

                foreach (var p in productos)
                {
                    context.ProveedoresProductos.Add(new ProveedorProducto
                    {
                        ProveedorId = proveedor.Id,
                        VarianteProductoId = p.VarianteProductoId,
                        PrecioAcordado = p.PrecioAcordado
                    });
                }
            }
            else
            {
                var existente = await context.Proveedores.FirstAsync(p => p.Id == proveedor.Id);
                existente.PrimerNombre = proveedor.PrimerNombre;
                existente.SegundoNombre = proveedor.SegundoNombre;
                existente.PrimerApellido = proveedor.PrimerApellido;
                existente.SegundoApellido = proveedor.SegundoApellido;
                existente.NombreComercial = proveedor.NombreComercial;
                existente.RazonSocial = proveedor.RazonSocial;
                existente.IdentificacionFiscal = proveedor.IdentificacionFiscal;
                existente.TipoIdentificacion = proveedor.TipoIdentificacion;
                existente.NumeroIdentificacion = proveedor.NumeroIdentificacion;
                existente.Correo = proveedor.Correo;
                existente.Telefono = proveedor.Telefono;
                existente.SitioWeb = proveedor.SitioWeb;
                existente.Notas = proveedor.Notas;
                existente.Calificacion = proveedor.Calificacion;
                existente.Estado = proveedor.Estado;

                // Sincronizar catálogo: quitar eliminados, actualizar precios, agregar nuevos
                var actuales = await context.ProveedoresProductos
                    .Where(pp => pp.ProveedorId == existente.Id)
                    .ToListAsync();
                var solicitados = productos.ToDictionary(p => p.VarianteProductoId, p => p.PrecioAcordado);

                context.ProveedoresProductos.RemoveRange(
                    actuales.Where(a => !solicitados.ContainsKey(a.VarianteProductoId)));

                foreach (var (varianteId, precio) in solicitados)
                {
                    var actual = actuales.FirstOrDefault(a => a.VarianteProductoId == varianteId);
                    if (actual is not null)
                        actual.PrecioAcordado = precio;
                    else
                        context.ProveedoresProductos.Add(new ProveedorProducto
                        {
                            ProveedorId = existente.Id,
                            VarianteProductoId = varianteId,
                            PrecioAcordado = precio
                        });
                }

                proveedor.Id = existente.Id;
                proveedor.Codigo = existente.Codigo;
                proveedor.FechaRegistro = existente.FechaRegistro;
            }

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            return proveedor;
        }

        public async Task DesactivarProveedorAsync(int id, bool activar)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var proveedor = await context.Proveedores.FindAsync(id);
            if (proveedor is null) return;
            proveedor.Estado = activar ? Estado.Activo : Estado.Inactivo;
            await context.SaveChangesAsync();
        }

        private static async Task<string> GenerarNumeroAsync(SistemaGestionContext context)
        {
            var max = await context.OrdenesCompra.MaxAsync(o => (int?)o.Id) ?? 0;
            return $"OC-{(max + 1):D4}";
        }

        private static async Task<string> GenerarCodigoProveedorAsync(SistemaGestionContext context)
        {
            var max = await context.Proveedores.MaxAsync(p => (int?)p.Id) ?? 0;
            return $"PRV-{(max + 1):D3}";
        }
    }
}
