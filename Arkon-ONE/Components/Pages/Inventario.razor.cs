using Entidades;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Arkon_ONE.Components.Pages;

public partial class Inventario
{
    private record CategoriaOpcion(int Id, string Nombre);

    private List<Producto> productos = new();
    private List<Producto> productosFiltrados = new();
    private List<CategoriaProducto> categorias = new();
    private List<CategoriaOpcion> categoriasOpciones = new();
    private Dictionary<int, int> stockPorProducto = new();
    private Dictionary<int, List<ExistenciaInventario>> existenciasPorProducto = new();
    private bool cargando = true;
    private string terminoBusqueda = "";
    private int categoriaFiltroId = 0;
    private decimal valorTotal = 0;

    // ─── Editar modal ───
    private bool mostrarEditar    = false;
    private bool guardandoEditar  = false;
    private bool exitoEditar      = false;
    private Producto? productoEditar = null;
    private string mensajeEditar  = "";

    private static readonly string[] unidadesOpciones = { "unidad", "metro", "kilo", "gramo", "litro", "caja", "par", "rollo", "paquete" };
    private static readonly string[] estadosOpciones  = { "activo", "inactivo" };
    // Without the "Todas" placeholder (Id=0) — for edit form
    private List<CategoriaOpcion> categoriasSoloOpciones = new();

    private async Task AbrirEditarAsync(int productoId)
    {
        productoEditar = await ProductoService.ObtenerPorIdAsync(productoId);
        mensajeEditar  = "";
        exitoEditar    = false;
        mostrarEditar  = true;
    }

    private void CerrarEditar()
    {
        mostrarEditar  = false;
        productoEditar = null;
        mensajeEditar  = "";
    }

    private async Task GuardarEditarAsync()
    {
        mensajeEditar = "";
        if (string.IsNullOrWhiteSpace(productoEditar!.Nombre))
        {
            exitoEditar   = false;
            mensajeEditar = "El nombre es obligatorio.";
            return;
        }
        if (productoEditar.CategoriaId == 0)
        {
            exitoEditar   = false;
            mensajeEditar = "Selecciona una categoría.";
            return;
        }

        guardandoEditar = true;
        try
        {
            await ProductoService.ActualizarAsync(productoEditar);
            // Refresh list in memory
            productos = await ProductoService.ObtenerActivosAsync();
            productosFiltrados = productos;
            Filtrar();
            valorTotal    = productos.Sum(p => p.PrecioBase);
            exitoEditar   = true;
            mensajeEditar = "Producto actualizado correctamente.";
        }
        catch (Exception ex)
        {
            exitoEditar   = false;
            mensajeEditar = $"Error: {ex.Message}";
        }
        finally
        {
            guardandoEditar = false;
        }
    }

    private async Task OnProductoImagenChange(InputFileChangeEventArgs e)
    {
        if (productoEditar is null) return;
        var file = e.File;
        if (file is null) return;

        using var ms = new MemoryStream();
        using var stream = file.OpenReadStream(maxAllowedSize: 6_291_456);
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "imagenes", "productos");
            Directory.CreateDirectory(dir);
            var ext = Path.GetExtension(file.Name).TrimStart('.').ToLower();
            if (string.IsNullOrEmpty(ext)) ext = "png";
            var nombre = $"prod_{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}.{ext}";
            var ruta = Path.Combine(dir, nombre);
            await File.WriteAllBytesAsync(ruta, bytes);
            productoEditar.UrlImagen = ruta;
        }
        catch
        {
            productoEditar.UrlImagen = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
        }

        await InvokeAsync(StateHasChanged);
    }

    private string ImagenSrc(string? url)
    {
        var src = ImagenCache.Obtener(url);
        if (src != "" || string.IsNullOrWhiteSpace(url)) return src;

        try { return new Uri(url).AbsoluteUri; }
        catch { return url; }
    }

    // ─── Detalle variantes modal ───
    private bool mostrarDetalleVar = false;
    private Producto? productoDetalleVar = null;
    private List<ExistenciaInventario> detalleVariantes = new();

    private void AbrirDetalleVariantes(Producto p)
    {
        productoDetalleVar = p;
        detalleVariantes   = existenciasPorProducto.GetValueOrDefault(p.Id, new());
        mostrarDetalleVar  = true;
    }

    private void CerrarDetalleVariantes()
    {
        mostrarDetalleVar  = false;
        productoDetalleVar = null;
        detalleVariantes   = new();
    }

    // ─── Ajuste modal ───
    private bool mostrarAjuste    = false;
    private bool guardandoAjuste  = false;
    private bool exitoAjuste      = false;
    private Producto? productoAjuste = null;
    private int     cantidadAjuste   = 1;
    private string  tipoAjuste       = "entrada";
    private string  observacionesAjuste = "";
    private string  mensajeAjuste    = "";
    private List<ExistenciaInventario> variantesAjuste = new();
    private int     existenciaSeleccionadaId = 0;

    protected override async Task OnInitializedAsync()
    {
        productos = await ProductoService.ObtenerActivosAsync();
        productosFiltrados = productos;
        await ImagenCache.PrecargarAsync(productos.Select(p => p.UrlImagen));
        categorias = await CategoriaService.ObtenerTodasAsync();
        valorTotal = productos.Sum(p => p.PrecioBase);

        categoriasOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Todas las categorías") };
        categoriasOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));
        categoriasSoloOpciones = categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)).ToList();

        await RefrescarStockAsync();

        cargando = false;
    }

    private async Task RefrescarStockAsync()
    {
        var existencias = await InventarioService.ObtenerExistenciasAsync();
        stockPorProducto = existencias
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.CantidadDisponible));
        existenciasPorProducto = existencias
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private int StockTotal(Producto p) => stockPorProducto.GetValueOrDefault(p.Id, 0);

    private void OnBusquedaInput(ChangeEventArgs e)
    {
        terminoBusqueda = e.Value?.ToString() ?? "";
        Filtrar();
    }

    private void Filtrar()
    {
        IEnumerable<Producto> q = productos;
        if (categoriaFiltroId > 0)
            q = q.Where(p => p.CategoriaId == categoriaFiltroId);
        if (!string.IsNullOrWhiteSpace(terminoBusqueda))
        {
            var t = terminoBusqueda.Trim().ToLower();
            q = q.Where(p => p.Nombre.ToLower().Contains(t)
                          || (p.CodigoSku != null && p.CodigoSku.ToLower().Contains(t)));
        }
        productosFiltrados = q.ToList();
    }

    private void AbrirAjuste(Producto p)
    {
        productoAjuste      = p;
        cantidadAjuste      = 1;
        tipoAjuste          = "entrada";
        observacionesAjuste = "";
        mensajeAjuste       = "";
        exitoAjuste         = false;
        variantesAjuste     = existenciasPorProducto.GetValueOrDefault(p.Id, new());
        existenciaSeleccionadaId = variantesAjuste.Count > 0 ? variantesAjuste[0].Id : 0;
        mostrarAjuste       = true;
    }

    private void CerrarAjuste()
    {
        mostrarAjuste  = false;
        productoAjuste = null;
        mensajeAjuste  = "";
    }

    private async Task GuardarAjusteAsync()
    {
        mensajeAjuste = "";
        if (cantidadAjuste <= 0)
        {
            exitoAjuste   = false;
            mensajeAjuste = "La cantidad debe ser mayor a 0.";
            return;
        }

        if (variantesAjuste.Count == 0)
        {
            exitoAjuste   = false;
            mensajeAjuste = "Sin registro de inventario. Crea primero una variante con ubicación.";
            return;
        }
        if (existenciaSeleccionadaId == 0)
        {
            exitoAjuste   = false;
            mensajeAjuste = "Selecciona una variante.";
            return;
        }

        guardandoAjuste = true;
        try
        {
            var existenciaId = existenciaSeleccionadaId;
            var userId       = GlobalState.UsuarioActual?.Id ?? 0;
            await InventarioService.AjustarStockAsync(existenciaId, cantidadAjuste, tipoAjuste, userId, observacionesAjuste);
            await RefrescarStockAsync();
            exitoAjuste   = true;
            mensajeAjuste = $"{(tipoAjuste == "entrada" ? "Entrada" : "Salida")} de {cantidadAjuste} unidad(es) registrada correctamente.";
            cantidadAjuste      = 1;
            observacionesAjuste = "";
        }
        catch (Exception ex)
        {
            exitoAjuste   = false;
            mensajeAjuste = $"Error: {ex.Message}";
        }
        finally
        {
            guardandoAjuste = false;
        }
    }

    private List<(string, string, string, string)> GetInventarioStats()
    {
        var sinStock = productos.Count(p => p.RequiereInventario && StockTotal(p) <= 0);
        return new List<(string, string, string, string)>
        {
            ("Total productos",   productos.Count.ToString(), "", ""),
            ("Categorías",        categorias.Count.ToString(), "", ""),
            ("Valor inventario",  $"$ {valorTotal:N2}", "Precio base × activos", ""),
            ("Sin stock",         sinStock.ToString(), sinStock > 0 ? "requieren reposición" : "todo disponible",
             sinStock > 0 ? "var(--color-danger)" : ""),
        };
    }
}
