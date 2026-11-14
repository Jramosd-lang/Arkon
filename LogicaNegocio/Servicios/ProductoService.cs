using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class ProductoService : IProductoService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public ProductoService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<Producto>> ObtenerTodosAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Variantes)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<(List<Producto> Items, int Total)> ObtenerPaginaAsync(
            string? termino, int? categoriaId, int pagina, int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
            await using var context = await _contextFactory.CreateDbContextAsync();
            var query = context.Productos.AsNoTracking()
                .Where(p => p.Estado == Estado.Activo && p.FechaEliminacion == null);
            if (categoriaId is > 0)
                query = query.Where(p => p.CategoriaId == categoriaId.Value);
            if (!string.IsNullOrWhiteSpace(termino))
            {
                var patron = $"%{termino.Trim()}%";
                query = query.Where(p => EF.Functions.Like(p.Nombre, patron)
                    || (p.CodigoSku != null && EF.Functions.Like(p.CodigoSku, patron)));
            }
            var total = await query.CountAsync();
            var items = await query.Include(p => p.Categoria).OrderBy(p => p.Nombre)
                .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync();
            return (items, total);
        }

        public async Task<Producto?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<List<Producto>> BuscarAsync(string termino)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            termino = termino.ToLower();
            return await context.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Where(p => p.Nombre.ToLower().Contains(termino)
                         || (p.CodigoSku != null && p.CodigoSku.ToLower().Contains(termino))
                         || (p.Descripcion != null && p.Descripcion.ToLower().Contains(termino)))
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<List<Producto>> ObtenerActivosAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Where(p => p.Estado == Estado.Activo && p.FechaEliminacion == null)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public async Task<List<Producto>> ObtenerActivosConVariantesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.Variantes)
                .Where(p => p.Estado == Estado.Activo && p.FechaEliminacion == null)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        public Task<Producto> CrearAsync(Producto producto)
            => throw new InvalidOperationException(
                "Todo producto debe crearse mediante CrearConVariantesAsync con al menos una variante válida.");

        public async Task<Producto> CrearConVariantesAsync(Producto producto, List<string> tallas, List<string> colores)
        {
            if (!tallas.Any() || !colores.Any())
                throw new ArgumentException("El producto debe tener al menos una talla y un color para crear una variante válida.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();
            // codigo_sku es único en toda la tabla, no por categoría. Contar todos
            // (también los eliminados lógicamente) evita reutilizar CAT-001 al crear
            // el primer producto de una categoría nueva.
            var numSecuencial = await context.Productos.CountAsync() + 1;

            producto.CodigoSku = $"CAT-{numSecuencial:D3}";
            producto.FechaAdicion = DateTime.Now;
            context.Productos.Add(producto);
            await context.SaveChangesAsync();

            for (int i = 0; i < tallas.Count; i++)
            {
                var abrev = await GenerarCodigoAbreviadoAsync(context, tallas[i], false);
                context.TallasProductos.Add(new TallaProducto
                {
                    ProductoId = producto.Id,
                    Nombre = tallas[i],
                    CodigoAbreviado = abrev,
                    OrdenPresentacion = i
                });
            }

            for (int i = 0; i < colores.Count; i++)
            {
                var abrev = await GenerarCodigoAbreviadoAsync(context, colores[i], true);
                context.ColoresProductos.Add(new ColorProducto
                {
                    ProductoId = producto.Id,
                    Nombre = colores[i],
                    CodigoAbreviado = abrev,
                    OrdenPresentacion = i
                });
            }
            await context.SaveChangesAsync();

            if (tallas.Count > 0 && colores.Count > 0)
            {
                var ubicacion = await context.Ubicaciones
                    .FirstOrDefaultAsync(u => u.EsPrincipal)
                    ?? await context.Ubicaciones.FirstOrDefaultAsync();

                // Abreviaturas ya guardadas: un query cada una en vez de dos por par talla×color
                var tallaAbrevs = await context.TallasProductos
                    .Where(t => t.ProductoId == producto.Id)
                    .ToDictionaryAsync(t => t.Nombre, t => t.CodigoAbreviado);
                var colorAbrevs = await context.ColoresProductos
                    .Where(c => c.ProductoId == producto.Id)
                    .ToDictionaryAsync(c => c.Nombre, c => c.CodigoAbreviado);

                // Un solo SaveChanges para TODAS las variantes (antes: 1 por par)
                var variantes = new List<VarianteProducto>();
                foreach (var talla in tallas)
                {
                    foreach (var color in colores)
                    {
                        var tallaAbrev = tallaAbrevs.GetValueOrDefault(talla, talla);
                        var colorAbrev = colorAbrevs.GetValueOrDefault(color, color);

                        variantes.Add(new VarianteProducto
                        {
                            ProductoId = producto.Id,
                            Nombre = $"{talla} - {color}",
                            Talla = talla,
                            Color = color,
                            // El índice de código de variante es global; incluir el producto evita
                            // colisiones como "NO-AZ" entre productos distintos.
                            CodigoVariante = $"V{producto.Id}-{tallaAbrev}-{colorAbrev}",
                            Estado = Estado.Activo
                        });
                    }
                }
                context.VariantesProductos.AddRange(variantes);
                await context.SaveChangesAsync();

                if (ubicacion is not null)
                {
                    context.ExistenciasInventario.AddRange(variantes.Select(v => new ExistenciaInventario
                    {
                        VarianteId = v.Id,
                        UbicacionId = ubicacion.Id,
                        CantidadDisponible = 0,
                        FechaActualizacion = DateTime.Now
                    }));
                    await context.SaveChangesAsync();
                }
            }
            await tx.CommitAsync();
            return producto;
        }

        public async Task ActualizarImagenVarianteAsync(int varianteId, string? urlImagen)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var variante = await context.VariantesProductos
                .FirstOrDefaultAsync(v => v.Id == varianteId);
            if (variante is null) return;
            variante.UrlImagen = urlImagen;
            await context.SaveChangesAsync();
        }

        private static async Task CrearVarianteEstandarAsync(SistemaGestionContext context, int productoId)
        {
            var variante = new VarianteProducto
            {
                ProductoId = productoId,
                Nombre = "Estándar",
                Estado = Estado.Activo
            };
            context.VariantesProductos.Add(variante);
            await context.SaveChangesAsync();

            var ubicacion = await context.Ubicaciones
                .FirstOrDefaultAsync(u => u.EsPrincipal)
                ?? await context.Ubicaciones.FirstOrDefaultAsync();
            if (ubicacion is not null)
            {
                context.ExistenciasInventario.Add(new ExistenciaInventario
                {
                    VarianteId = variante.Id,
                    UbicacionId = ubicacion.Id,
                    CantidadDisponible = 0,
                    FechaActualizacion = DateTime.Now
                });
                await context.SaveChangesAsync();
            }
        }

        private static async Task<string> GenerarCodigoAbreviadoAsync(SistemaGestionContext context, string nombre, bool esColor)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "??";

            var abrev = new string(nombre.Where(char.IsLetter).Take(2).Select(char.ToUpper).ToArray());
            if (abrev.Length < 2) abrev = (abrev.Length == 1 ? abrev : nombre.Substring(0, 1).ToUpper()) + "?";

            var existe = esColor
                ? await context.ColoresProductos.AnyAsync(c => c.CodigoAbreviado == abrev)
                : await context.TallasProductos.AnyAsync(t => t.CodigoAbreviado == abrev);

            if (!existe) return abrev;

            for (int i = 1; i <= 9; i++)
            {
                var candidato = $"{i}{abrev}";
                var yaExiste = esColor
                    ? await context.ColoresProductos.AnyAsync(c => c.CodigoAbreviado == candidato)
                    : await context.TallasProductos.AnyAsync(t => t.CodigoAbreviado == candidato);
                if (!yaExiste) return candidato;
            }

            return abrev.Substring(0, Math.Min(abrev.Length, 2)) + Random.Shared.Next(10, 99);
        }

        public async Task AgregarVariantesAsync(int productoId, List<string> tallasNombres, List<string> coloresNombres)
        {
            if (!tallasNombres.Any() || !coloresNombres.Any()) return;
            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();

            context.ChangeTracker.Clear();

            var ubicacion = await context.Ubicaciones
                .AsNoTracking().FirstOrDefaultAsync(u => u.EsPrincipal)
                ?? await context.Ubicaciones.AsNoTracking().FirstOrDefaultAsync();

            var tallasExistentes = await context.TallasProductos.AsNoTracking()
                .Where(t => t.ProductoId == productoId).ToListAsync();
            var coloresExistentes = await context.ColoresProductos.AsNoTracking()
                .Where(c => c.ProductoId == productoId).ToListAsync();

            var tallaMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in tallasNombres)
            {
                var ex = tallasExistentes.FirstOrDefault(t => string.Equals(t.Nombre, n, StringComparison.OrdinalIgnoreCase));
                if (ex != null) { tallaMap[n] = ex.CodigoAbreviado; continue; }
                var abrev = await GenerarCodigoAbreviadoAsync(context, n, false);
                context.TallasProductos.Add(new TallaProducto { ProductoId = productoId, Nombre = n, CodigoAbreviado = abrev, OrdenPresentacion = 0 });
                tallaMap[n] = abrev;
            }

            var colorMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in coloresNombres)
            {
                var ex = coloresExistentes.FirstOrDefault(c => string.Equals(c.Nombre, n, StringComparison.OrdinalIgnoreCase));
                if (ex != null) { colorMap[n] = ex.CodigoAbreviado; continue; }
                var abrev = await GenerarCodigoAbreviadoAsync(context, n, true);
                context.ColoresProductos.Add(new ColorProducto { ProductoId = productoId, Nombre = n, CodigoAbreviado = abrev, OrdenPresentacion = 0 });
                colorMap[n] = abrev;
            }

            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var yaExistenPares = await context.VariantesProductos.AsNoTracking()
                .Where(v => v.ProductoId == productoId && v.Estado == Estado.Activo)
                .Select(v => new { v.Talla, v.Color }).ToListAsync();

            var nuevas = new List<VarianteProducto>();
            foreach (var t in tallasNombres)
            {
                foreach (var c in coloresNombres)
                {
                    if (yaExistenPares.Any(p =>
                            string.Equals(p.Talla, t, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(p.Color, c, StringComparison.OrdinalIgnoreCase))) continue;
                    var nv = new VarianteProducto
                    {
                        ProductoId     = productoId,
                        Nombre         = $"{t} - {c}",
                        Talla          = t,
                        Color          = c,
                        CodigoVariante = $"V{productoId}-{tallaMap[t]}-{colorMap[c]}",
                        Estado         = "activo"
                    };
                    nuevas.Add(nv);
                    context.VariantesProductos.Add(nv);
                }
            }
            await context.SaveChangesAsync();

            if (ubicacion is not null && nuevas.Any())
            {
                foreach (var nv in nuevas)
                    context.ExistenciasInventario.Add(new ExistenciaInventario
                    {
                        VarianteId = nv.Id, UbicacionId = ubicacion.Id,
                        CantidadDisponible = 0, FechaActualizacion = DateTime.Now
                    });
                await context.SaveChangesAsync();
            }

            await tx.CommitAsync();
            context.ChangeTracker.Clear();
        }

        public async Task EliminarVarianteAsync(int varianteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var variante = await context.VariantesProductos.FindAsync(varianteId);
            if (variante is null) return;
            variante.Estado = Estado.Inactivo;
            await context.SaveChangesAsync();
        }

        public async Task<Producto> ActualizarAsync(Producto producto)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var anterior = await context.Productos.AsNoTracking()
                .Where(p => p.Id == producto.Id)
                .Select(p => new { p.PrecioBase, p.Nombre })
                .FirstOrDefaultAsync();
            context.Productos.Update(producto);
            if (anterior is not null && anterior.PrecioBase != producto.PrecioBase)
            {
                context.LogEventos.Add(new LogEvento
                {
                    FechaHora = DateTime.Now,
                    Categoria = "Catálogo",
                    Mensaje = "Precio base de producto actualizado",
                    Detalle = $"{anterior.Nombre}: {anterior.PrecioBase:N0} → {producto.PrecioBase:N0}"
                });
            }
            await context.SaveChangesAsync();
            return producto;
        }

        public async Task EliminarAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var producto = await context.Productos.FindAsync(id);
            if (producto is null) return;
            producto.FechaEliminacion = DateTime.Now;
            producto.Estado = Estado.Inactivo;
            await context.SaveChangesAsync();
        }
    }
}
