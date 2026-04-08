using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class ProductoService : IProductoService
    {
        private readonly SistemaGestionContext _context;

        public ProductoService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<Producto>> ObtenerTodosAsync()
        {
            return await _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Variantes)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<Producto?> ObtenerPorIdAsync(int id)
        {
            return await _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<List<Producto>> BuscarAsync(string termino)
        {
            termino = termino.ToLower();
            return await _context.Productos
                .Include(p => p.Categoria)
                .Where(p => p.Nombre.ToLower().Contains(termino)
                         || (p.CodigoSku != null && p.CodigoSku.ToLower().Contains(termino))
                         || (p.Descripcion != null && p.Descripcion.ToLower().Contains(termino)))
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<List<Producto>> ObtenerActivosAsync()
        {
            return await _context.Productos
                .Include(p => p.Categoria)
                .Where(p => p.Estado == "activo" && p.FechaEliminacion == null)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<Producto> CrearAsync(Producto producto)
        {
            producto.FechaAdicion = DateTime.UtcNow;
            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();
            return producto;
        }

        public async Task<Producto> ActualizarAsync(Producto producto)
        {
            _context.Productos.Update(producto);
            await _context.SaveChangesAsync();
            return producto;
        }

        public async Task EliminarAsync(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto is null) return;
            producto.FechaEliminacion = DateTime.UtcNow;
            producto.Estado = "inactivo";
            await _context.SaveChangesAsync();
        }
    }
}
