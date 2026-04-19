using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CategoriaService : ICategoriaService
    {
        private readonly SistemaGestionContext _context;

        public CategoriaService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<CategoriaProducto>> ObtenerTodasAsync()
        {
            return await _context.CategoriasProductos
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .ToListAsync();
        }

        public async Task<CategoriaProducto> CrearAsync(CategoriaProducto categoria)
        {
            _context.CategoriasProductos.Add(categoria);
            await _context.SaveChangesAsync();
            return categoria;
        }

        public async Task EliminarAsync(int id)
        {
            var cat = await _context.CategoriasProductos.FindAsync(id);
            if (cat is null) return;
            _context.CategoriasProductos.Remove(cat);
            await _context.SaveChangesAsync();
        }
    }
}
