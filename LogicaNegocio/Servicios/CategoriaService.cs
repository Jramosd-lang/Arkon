using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CategoriaService : ICategoriaService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public CategoriaService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<CategoriaProducto>> ObtenerTodasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.CategoriasProductos
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .ToListAsync();
        }

        public async Task<CategoriaProducto> CrearAsync(CategoriaProducto categoria)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            context.CategoriasProductos.Add(categoria);
            await context.SaveChangesAsync();
            return categoria;
        }

        public async Task EliminarAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var cat = await context.CategoriasProductos.FindAsync(id);
            if (cat is null) return;
            context.CategoriasProductos.Remove(cat);
            await context.SaveChangesAsync();
        }
    }
}
