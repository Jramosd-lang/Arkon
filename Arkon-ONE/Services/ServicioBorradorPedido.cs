using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Arkon_ONE.Services;

/// <summary>
/// Conserva localmente un único pedido sin confirmar por usuario. El borrador no
/// reserva inventario ni crea movimientos; solo evita perder la captura en curso.
/// </summary>
public sealed class ServicioBorradorPedido
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _candado = new(1, 1);

    private static string Ruta(int usuarioId) => Path.Combine(
        FileSystem.AppDataDirectory, "borradores", $"pedido_usuario_{usuarioId}.json");

    public async Task<BorradorPedido?> ObtenerAsync(int usuarioId)
    {
        if (usuarioId <= 0) return null;
        var ruta = Ruta(usuarioId);
        await _candado.WaitAsync();
        try
        {
            if (!File.Exists(ruta)) return null;
            await using var archivo = File.OpenRead(ruta);
            return await JsonSerializer.DeserializeAsync<BorradorPedido>(archivo, JsonOptions);
        }
        catch (Exception ex)
        {
            CrashLogger.Registrar("BorradorPedido.Lectura", ex);
            try { File.Delete(ruta); } catch { }
            return null;
        }
        finally { _candado.Release(); }
    }

    public async Task GuardarAsync(int usuarioId, BorradorPedido borrador)
    {
        if (usuarioId <= 0) return;
        if (borrador.Items.Count == 0)
        {
            await EliminarAsync(usuarioId);
            return;
        }

        var ruta = Ruta(usuarioId);
        var temporal = ruta + ".tmp";
        await _candado.WaitAsync();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            await using (var archivo = File.Create(temporal))
                await JsonSerializer.SerializeAsync(archivo, borrador, JsonOptions);
            File.Move(temporal, ruta, overwrite: true);
        }
        catch (Exception ex)
        {
            CrashLogger.Registrar("BorradorPedido.Escritura", ex);
            try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
        }
        finally { _candado.Release(); }
    }

    public async Task EliminarAsync(int usuarioId)
    {
        if (usuarioId <= 0) return;
        await _candado.WaitAsync();
        try
        {
            var ruta = Ruta(usuarioId);
            if (File.Exists(ruta)) File.Delete(ruta);
        }
        catch (Exception ex) { CrashLogger.Registrar("BorradorPedido.Eliminacion", ex); }
        finally { _candado.Release(); }
    }
}

public sealed class BorradorPedido
{
    public string TipoOrden { get; set; } = "venta";
    public int ClienteId { get; set; }
    public string MetodoPago { get; set; } = "efectivo";
    public string MetodoAnticipo { get; set; } = "efectivo";
    public DateTime? FechaCompromiso { get; set; }
    public decimal Anticipo { get; set; }
    public List<ItemBorradorPedido> Items { get; set; } = new();
}

public sealed class ItemBorradorPedido
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal PrecioUnitario { get; set; }
    public bool RequiereInventario { get; set; }
    public int Cantidad { get; set; }
    public int? VarianteProductoId { get; set; }
    public string? Talla { get; set; }
    public string? Color { get; set; }
    public string? UrlImagenBordado { get; set; }
    public string? Observaciones { get; set; }
    public bool EsProductoPersonalizado { get; set; }
}
