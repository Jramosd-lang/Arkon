using AccesoDatos.Contexto;
using Entidades;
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            orden.FechaCreacion = DateTime.Now;
            orden.Numero = await GenerarNumeroAsync(context);
            context.OrdenesCompra.Add(orden);
            await context.SaveChangesAsync();
            return orden;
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

        public async Task<Proveedor> CrearProveedorAsync(Proveedor proveedor)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            proveedor.FechaRegistro = DateTime.Now;
            proveedor.Codigo = await GenerarCodigoProveedorAsync(context);
            context.Proveedores.Add(proveedor);
            await context.SaveChangesAsync();
            return proveedor;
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
