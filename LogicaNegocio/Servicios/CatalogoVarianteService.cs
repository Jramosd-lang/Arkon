using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CatalogoVarianteService : ICatalogoVarianteService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public CatalogoVarianteService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<CatalogoTalla>> ObtenerTallasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.CatalogoTallas
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Orden)
                .ThenBy(t => t.Nombre)
                .ToListAsync();
        }

        public async Task<List<CatalogoColor>> ObtenerColoresAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.CatalogoColores
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderBy(c => c.Orden)
                .ThenBy(c => c.Nombre)
                .ToListAsync();
        }

        public async Task<CatalogoTalla> CrearTallaAsync(string nombre)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            nombre = nombre.Trim().ToUpper();
            var codigo = await GenerarCodigoAsync(context, nombre, esColor: false);
            var orden  = await context.CatalogoTallas.CountAsync() + 1;

            var talla = new CatalogoTalla { Nombre = nombre, CodigoCorto = codigo, Orden = orden };
            context.CatalogoTallas.Add(talla);
            await context.SaveChangesAsync();
            return talla;
        }

        public async Task<CatalogoColor> CrearColorAsync(string nombre)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            nombre = nombre.Trim();
            var codigo = await GenerarCodigoAsync(context, nombre, esColor: true);
            var orden  = await context.CatalogoColores.CountAsync() + 1;

            var color = new CatalogoColor { Nombre = nombre, CodigoCorto = codigo, Orden = orden };
            context.CatalogoColores.Add(color);
            await context.SaveChangesAsync();
            return color;
        }

        public async Task EliminarTallaAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var t = await context.CatalogoTallas.FindAsync(id);
            if (t is null) return;
            t.Activo = false;
            await context.SaveChangesAsync();
        }

        public async Task EliminarColorAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var c = await context.CatalogoColores.FindAsync(id);
            if (c is null) return;
            c.Activo = false;
            await context.SaveChangesAsync();
        }

        private static async Task<string> GenerarCodigoAsync(SistemaGestionContext context, string nombre, bool esColor)
        {
            var abrev = new string(nombre.Where(char.IsLetter).Take(2).Select(char.ToUpper).ToArray());
            if (abrev.Length < 2) abrev = abrev.PadRight(2, '?');

            var existe = esColor
                ? await context.CatalogoColores.AnyAsync(c => c.CodigoCorto == abrev && c.Activo)
                : await context.CatalogoTallas.AnyAsync(t => t.CodigoCorto == abrev && t.Activo);

            if (!existe) return abrev;

            for (int i = 1; i <= 9; i++)
            {
                var candidato = $"{i}{abrev}";
                var yaExiste  = esColor
                    ? await context.CatalogoColores.AnyAsync(c => c.CodigoCorto == candidato && c.Activo)
                    : await context.CatalogoTallas.AnyAsync(t => t.CodigoCorto == candidato && t.Activo);
                if (!yaExiste) return candidato;
            }

            return abrev + Random.Shared.Next(10, 99);
        }
    }
}
