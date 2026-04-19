using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CatalogoVarianteService : ICatalogoVarianteService
    {
        private readonly SistemaGestionContext _context;

        public CatalogoVarianteService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<CatalogoTalla>> ObtenerTallasAsync()
            => await _context.CatalogoTallas
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Orden)
                .ThenBy(t => t.Nombre)
                .ToListAsync();

        public async Task<List<CatalogoColor>> ObtenerColoresAsync()
            => await _context.CatalogoColores
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderBy(c => c.Orden)
                .ThenBy(c => c.Nombre)
                .ToListAsync();

        public async Task<CatalogoTalla> CrearTallaAsync(string nombre)
        {
            nombre = nombre.Trim().ToUpper();
            var codigo = await GenerarCodigoAsync(nombre, esColor: false);
            var orden  = await _context.CatalogoTallas.CountAsync() + 1;

            var talla = new CatalogoTalla { Nombre = nombre, CodigoCorto = codigo, Orden = orden };
            _context.CatalogoTallas.Add(talla);
            await _context.SaveChangesAsync();
            return talla;
        }

        public async Task<CatalogoColor> CrearColorAsync(string nombre)
        {
            nombre = nombre.Trim();
            var codigo = await GenerarCodigoAsync(nombre, esColor: true);
            var orden  = await _context.CatalogoColores.CountAsync() + 1;

            var color = new CatalogoColor { Nombre = nombre, CodigoCorto = codigo, Orden = orden };
            _context.CatalogoColores.Add(color);
            await _context.SaveChangesAsync();
            return color;
        }

        public async Task EliminarTallaAsync(int id)
        {
            var t = await _context.CatalogoTallas.FindAsync(id);
            if (t is null) return;
            t.Activo = false;
            await _context.SaveChangesAsync();
        }

        public async Task EliminarColorAsync(int id)
        {
            var c = await _context.CatalogoColores.FindAsync(id);
            if (c is null) return;
            c.Activo = false;
            await _context.SaveChangesAsync();
        }

        private async Task<string> GenerarCodigoAsync(string nombre, bool esColor)
        {
            var abrev = new string(nombre.Where(char.IsLetter).Take(2).Select(char.ToUpper).ToArray());
            if (abrev.Length < 2) abrev = abrev.PadRight(2, '?');

            var existe = esColor
                ? await _context.CatalogoColores.AnyAsync(c => c.CodigoCorto == abrev && c.Activo)
                : await _context.CatalogoTallas.AnyAsync(t => t.CodigoCorto == abrev && t.Activo);

            if (!existe) return abrev;

            for (int i = 1; i <= 9; i++)
            {
                var candidato = $"{i}{abrev}";
                var yaExiste  = esColor
                    ? await _context.CatalogoColores.AnyAsync(c => c.CodigoCorto == candidato && c.Activo)
                    : await _context.CatalogoTallas.AnyAsync(t => t.CodigoCorto == candidato && t.Activo);
                if (!yaExiste) return candidato;
            }

            return abrev + Random.Shared.Next(10, 99);
        }
    }
}
