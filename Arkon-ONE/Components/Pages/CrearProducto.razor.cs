using Entidades;
using Microsoft.AspNetCore.Components.Web;

namespace Arkon_ONE.Components.Pages;

public partial class CrearProducto
{
    private string nombre = "";
    private string descripcion = "";
    private int categoriaId = 0;
    private decimal precioBase = 0;
    private decimal costoEstimado = 0;
    private string unidad = "unidad";
    private bool requiereInventario = true;

    private List<string> tallas = new();
    private List<string> colores = new();
    private string nuevaTalla = "";
    private string nuevoColor = "";

    private bool guardando = false;
    private bool exito = false;
    private string mensaje = "";

    private List<CategoriaProducto> categorias = new();
    private static readonly string[] unidades = LogicaNegocio.Constantes.UnidadesMedida.Todas;

    protected override async Task OnInitializedAsync()
    {
        categorias = await CategoriaService.ObtenerTodasAsync();
        if (categorias.Count > 0) categoriaId = categorias[0].Id;
    }

    private void AgregarTalla()
    {
        var t = nuevaTalla.Trim().ToUpper();
        if (!string.IsNullOrEmpty(t) && !tallas.Contains(t))
            tallas.Add(t);
        nuevaTalla = "";
    }

    private void QuitarTalla(string t) => tallas.Remove(t);

    private void OnTallaKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" || e.Key == ",") AgregarTalla();
    }

    private void AgregarColor()
    {
        var c = nuevoColor.Trim();
        if (!string.IsNullOrEmpty(c) && !colores.Contains(c, StringComparer.OrdinalIgnoreCase))
            colores.Add(c);
        nuevoColor = "";
    }

    private void QuitarColor(string c) => colores.Remove(c);

    private void OnColorKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" || e.Key == ",") AgregarColor();
    }

    private async Task GuardarAsync()
    {
        mensaje = "";
        if (string.IsNullOrWhiteSpace(nombre))
        {
            exito = false;
            mensaje = "El nombre del producto es obligatorio.";
            return;
        }
        if (categoriaId == 0)
        {
            exito = false;
            mensaje = "Selecciona una categoría.";
            return;
        }
        if (precioBase <= 0)
        {
            exito = false;
            mensaje = "El precio base debe ser mayor a 0.";
            return;
        }
        if (costoEstimado > 0 && costoEstimado >= precioBase)
        {
            exito = false;
            mensaje = $"El costo estimado ({LogicaNegocio.Constantes.Moneda.Monto(costoEstimado)}) no puede ser mayor o igual al precio de venta ({LogicaNegocio.Constantes.Moneda.Monto(precioBase)}). ¿Los pusiste al revés? Precio = lo que cobra el cliente; costo = lo que te cuesta a ti.";
            return;
        }

        guardando = true;
        try
        {
            var producto = new Producto
            {
                Nombre = nombre.Trim(),
                Descripcion = descripcion,
                CategoriaId = categoriaId,
                PrecioBase = precioBase,
                CostoEstimado = costoEstimado,
                UnidadMedida = unidad,
                RequiereInventario = requiereInventario,
                Estado = "activo"
            };

            await ProductoService.CrearConVariantesAsync(producto, tallas, colores);

            exito = true;
            mensaje = $"Producto '{producto.Nombre}' creado con SKU {producto.CodigoSku}. " +
                      (tallas.Count > 0 && colores.Count > 0
                          ? $"{tallas.Count * colores.Count} variantes generadas."
                          : "");

            // Reset form
            nombre = ""; descripcion = ""; precioBase = 0; costoEstimado = 0;
            requiereInventario = true; tallas.Clear(); colores.Clear();
        }
        catch (Exception)
        {
            exito = false;
            
        }
        finally
        {
            guardando = false;
        }
    }
}
