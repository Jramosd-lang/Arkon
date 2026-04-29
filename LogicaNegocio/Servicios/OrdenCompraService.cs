using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class OrdenCompraService : IOrdenCompraService
    {
        private readonly SistemaGestionContext _context;

        public OrdenCompraService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<OrdenCompra>> ObtenerTodasAsync()
        {
            return await _context.OrdenesCompra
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
            return await _context.OrdenesCompra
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
            orden.FechaCreacion = DateTime.UtcNow;
            orden.Numero = await GenerarNumeroAsync();
            _context.OrdenesCompra.Add(orden);
            await _context.SaveChangesAsync();
            return orden;
        }

        public async Task<OrdenCompra> ActualizarAsync(OrdenCompra orden)
        {
            var viejos = await _context.ItemsOrdenCompra
                .Where(i => i.OrdenCompraId == orden.Id).ToListAsync();
            _context.ItemsOrdenCompra.RemoveRange(viejos);
            foreach (var item in orden.ItemsOrdenCompra) item.Id = 0;
            _context.OrdenesCompra.Update(orden);
            await _context.SaveChangesAsync();
            return orden;
        }

        public async Task CambiarEstadoAsync(int id, string estado)
        {
            var orden = await _context.OrdenesCompra.FindAsync(id);
            if (orden is null) return;
            orden.Estado = estado;
            await _context.SaveChangesAsync();
        }

        public async Task<List<Proveedor>> ObtenerProveedoresAsync()
        {
            return await _context.Proveedores
                .AsNoTracking()
                .OrderBy(p => p.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Proveedor> CrearProveedorAsync(Proveedor proveedor)
        {
            proveedor.FechaRegistro = DateTime.UtcNow;
            proveedor.Codigo = await GenerarCodigoProveedorAsync();
            _context.Proveedores.Add(proveedor);
            await _context.SaveChangesAsync();
            return proveedor;
        }

        private async Task<string> GenerarNumeroAsync()
        {
            var max = await _context.OrdenesCompra.MaxAsync(o => (int?)o.Id) ?? 0;
            return $"OC-{(max + 1):D4}";
        }

        private async Task<string> GenerarCodigoProveedorAsync()
        {
            var max = await _context.Proveedores.MaxAsync(p => (int?)p.Id) ?? 0;
            return $"PRV-{(max + 1):D3}";
        }
    }
}
