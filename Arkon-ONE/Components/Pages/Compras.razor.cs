using Entidades;
using LogicaNegocio.Constantes;
using Microsoft.AspNetCore.Components;

namespace Arkon_ONE.Components.Pages;

public partial class Compras
{
    private static class EstadoCompra
    {
        public const string Pendiente = "pendiente";
        public const string Parcial   = "parcial";
        public const string Recibida  = "recibida";
        public const string Cancelada = "cancelada";
    }

    private record EstadoOpcion(string Label, string Value);
    private static readonly List<EstadoOpcion> estadosOpciones = new()
    {
        new("Todos los estados", ""),
        new("Pendientes",  EstadoCompra.Pendiente),
        new("Parcialmente recibidas", EstadoCompra.Parcial),
        new("Recibidas",   EstadoCompra.Recibida),
        new("Canceladas",  EstadoCompra.Cancelada),
    };

    // â”€â”€â”€ Lista â”€â”€â”€
    private List<OrdenCompra> todasOrdenes    = new();
    private List<OrdenCompra> ordenesFiltradas = new();
    private bool cargando = true;
    private string busqueda    = "";
    private string filtroEstado = "";

    private const int TamanoPagina = 15;
    private int paginaActual = 1;
    private int TotalPaginas => (int)Math.Ceiling(ordenesFiltradas.Count / (double)TamanoPagina);
    private IEnumerable<OrdenCompra> OrdenesPagina =>
        ordenesFiltradas.Skip((paginaActual - 1) * TamanoPagina).Take(TamanoPagina);
    private void CambiarPagina(int p) { if (p >= 1 && p <= TotalPaginas) paginaActual = p; }

    private void Filtrar()
    {
        IEnumerable<OrdenCompra> q = todasOrdenes;
        if (!string.IsNullOrEmpty(filtroEstado))
            q = q.Where(o => o.Estado == filtroEstado);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var t = busqueda.Trim().ToLower();
            q = q.Where(o => (o.Numero ?? "").ToLower().Contains(t)
                          || (o.Proveedor?.NombreComercial ?? "").ToLower().Contains(t)
                          || (o.Proveedor?.PrimerNombre ?? "").ToLower().Contains(t));
        }
        ordenesFiltradas = q.ToList();
        paginaActual = 1;
    }

    private void OnBusquedaInput(ChangeEventArgs e) { busqueda = e.Value?.ToString() ?? ""; Filtrar(); }

    // â”€â”€â”€ Init â”€â”€â”€
    protected override async Task OnInitializedAsync()
    {
        Nav.LocationChanged += OnLocationChanged;
        await CargarAsync();
    }

    private async void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        try
        {
            if (new Uri(e.Location).AbsolutePath.Equals("/compras", StringComparison.OrdinalIgnoreCase))
            {
                await CargarAsync();
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Compras] Carga al navegar falló: {ex}");
        }
    }

    private async Task CargarAsync()
    {
        todasOrdenes = await OrdenCompraService.ObtenerTodasAsync();
        proveedores  = await OrdenCompraService.ObtenerProveedoresAsync();
        var existencias = await InventarioService.ObtenerExistenciasAsync();
        variantesDisponibles = existencias.Select(e => e.Variante)
            .Where(v => v is not null)
            .DistinctBy(v => v.Id)
            .ToList();
        Filtrar();
        cargando = false;
    }

    public void Dispose() => Nav.LocationChanged -= OnLocationChanged;

    // â”€â”€â”€ Stats â”€â”€â”€
    private List<(string, string, string, string)> GetStats()
    {
        var totalCosto = todasOrdenes.Sum(o => o.TotalMonto ?? 0);
        return new List<(string, string, string, string)>
        {
            ("Total OC",     todasOrdenes.Count.ToString(), "", ""),
            ("Pendientes",   todasOrdenes.Count(o => o.Estado == EstadoCompra.Pendiente).ToString(), "", "var(--color-warning)"),
            ("Parciales",    todasOrdenes.Count(o => o.Estado == EstadoCompra.Parcial).ToString(), "", "var(--color-primary)"),
            ("Costo total",  $"$ {totalCosto:N0}", "histórico", ""),
        };
    }

    private static string BadgeClass(string? estado) => estado switch
    {
        EstadoCompra.Recibida  => "badge-recibida",
        EstadoCompra.Parcial   => "badge-parcial",
        EstadoCompra.Cancelada => "badge-cancelada",
        _                      => "badge-pendiente"
    };

    // â”€â”€â”€ Proveedores â”€â”€â”€
    private List<Proveedor> proveedores = new();
    private bool mostrarNuevoProveedor = false;
    private bool guardandoProv = false;
    private string mensajeProv = "";
    private Proveedor nuevoProv = new() { Estado = Estado.Activo, Correo = "", Telefono = "", PrimerNombre = "", PrimerApellido = "" };

    private void AbrirNuevoProveedor()
    {
        nuevoProv = new() { Estado = Estado.Activo, Correo = "", Telefono = "", PrimerNombre = "", PrimerApellido = "" };
        mensajeProv = "";
        mostrarNuevoProveedor = true;
    }

    private async Task GuardarProveedorAsync()
    {
        if (string.IsNullOrWhiteSpace(nuevoProv.PrimerNombre) || string.IsNullOrWhiteSpace(nuevoProv.Telefono) || string.IsNullOrWhiteSpace(nuevoProv.Correo))
        {
            mensajeProv = "Nombre, teléfono y correo son obligatorios.";
            return;
        }
        guardandoProv = true;
        try
        {
            await OrdenCompraService.CrearProveedorAsync(nuevoProv);
            proveedores = await OrdenCompraService.ObtenerProveedoresAsync();
            formProveedorId = nuevoProv.Id;
            mostrarNuevoProveedor = false;
        }
        catch (Exception ex) { mensajeProv = $"Error: {ex.Message}"; }
        finally { guardandoProv = false; }
    }

    // â”€â”€â”€ Variantes disponibles â”€â”€â”€
    private List<VarianteProducto> variantesDisponibles = new();

    // â”€â”€â”€ Form nueva OC â”€â”€â”€
    private bool mostrarForm    = false;
    private bool guardando      = false;
    private bool exitoForm      = false;
    private string mensajeForm  = "";
    private int formProveedorId = 0;
    private DateTime? formFechaEstimada;
    private string formCondiciones = "";
    private List<ItemForm> formItems = new();
    private int itemVarianteId = 0;
    private int itemCantidad   = 1;
    private decimal itemCosto  = 0;

    private record ItemForm(int VarianteId, string NombreProducto, int Cantidad, decimal CostoUnitario);

    private void AbrirNueva()
    {
        formProveedorId   = proveedores.Count > 0 ? proveedores[0].Id : 0;
        formFechaEstimada = DateTime.Today.AddDays(7);
        formCondiciones   = "";
        formItems         = new();
        itemVarianteId    = variantesDisponibles.Count > 0 ? variantesDisponibles[0].Id : 0;
        itemCantidad      = 1;
        itemCosto         = 0;
        mensajeForm       = "";
        exitoForm         = false;
        mostrarForm       = true;
    }

    private void CerrarForm() { mostrarForm = false; mensajeForm = ""; }

    private void AgregarItem()
    {
        if (itemVarianteId == 0 || itemCantidad <= 0 || itemCosto <= 0)
        {
            mensajeForm = "Selecciona variante, cantidad y costo para agregar.";
            return;
        }
        mensajeForm = "";
        var v = variantesDisponibles.FirstOrDefault(x => x.Id == itemVarianteId);
        var nombre = v is null ? $"Variante #{itemVarianteId}"
            : $"{v.Producto?.Nombre} {(v.Talla != null ? $"· {v.Talla}" : "")} {(v.Color != null ? $"· {v.Color}" : "")}".Trim();
        formItems.Add(new ItemForm(itemVarianteId, nombre, itemCantidad, itemCosto));
        itemCantidad = 1;
        itemCosto    = 0;
    }

    private async Task GuardarOrdenAsync()
    {
        mensajeForm = "";
        if (formProveedorId == 0) { mensajeForm = "Selecciona un proveedor."; return; }
        if (!formItems.Any()) { mensajeForm = "Agrega al menos un producto."; return; }

        guardando = true;
        try
        {
            var sede = (await InventarioService.ObtenerExistenciasAsync())
                .FirstOrDefault()?.UbicacionId ?? 1;

            var items = formItems.Select(i => new ItemOrdenCompra
            {
                VarianteId       = i.VarianteId,
                CantidadOrdenada = i.Cantidad,
                CantidadRecibida = 0,
                CostoUnitario    = i.CostoUnitario,
                SubtotalMonto    = i.CostoUnitario * i.Cantidad,
            }).ToList();

            var subtotal = items.Sum(i => i.SubtotalMonto ?? 0);
            var orden = new OrdenCompra
            {
                Estado                  = EstadoCompra.Pendiente,
                ProveedorId             = formProveedorId,
                UbicacionDestinoId      = sede,
                UsuarioId               = GlobalState.UsuarioActual?.Id ?? 1,
                FechaEstimadaRecepcion  = formFechaEstimada,
                CondicionesPago         = formCondiciones,
                SubtotalMonto           = subtotal,
                TotalMonto              = subtotal,
                ItemsOrdenCompra        = items,
            };

            await OrdenCompraService.CrearAsync(orden);
            todasOrdenes = await OrdenCompraService.ObtenerTodasAsync();
            Filtrar();
            exitoForm   = true;
            mensajeForm = $"Orden {orden.Numero} creada correctamente.";
            formItems   = new();
        }
        catch (Exception ex) { exitoForm = false; mensajeForm = $"Error: {ex.Message}"; }
        finally { guardando = false; }
    }

    // â”€â”€â”€ Detalle â”€â”€â”€
    private OrdenCompra? ordenDetalle;

    private async Task AbrirDetalle(OrdenCompra o)
    {
        ordenDetalle = await OrdenCompraService.ObtenerPorIdAsync(o.Id);
    }

    // â”€â”€â”€ Cancelar â”€â”€â”€
    private async Task CancelarOrdenAsync(int id)
    {
        await OrdenCompraService.CambiarEstadoAsync(id, EstadoCompra.Cancelada);
        todasOrdenes = await OrdenCompraService.ObtenerTodasAsync();
        Filtrar();
    }

    // â”€â”€â”€ Recepción â”€â”€â”€
    private bool mostrarRecepcion    = false;
    private bool guardandoRecepcion  = false;
    private bool exitoRecepcion      = false;
    private string mensajeRecepcion  = "";
    private string observacionesRecepcion = "";
    private OrdenCompra? ordenRecepcion;
    private List<ItemRecepcion> recepcionItems = new();

    private class ItemRecepcion
    {
        public int    ItemId            { get; init; }
        public int    VarianteId        { get; init; }
        public string NombreProducto    { get; init; } = "";
        public int    CantidadOrdenada  { get; init; }
        public int    CantidadRecibida  { get; set; }
        public int    CantidadAhora     { get; set; }
    }

    private async Task AbrirRecepcion(OrdenCompra o)
    {
        ordenRecepcion = await OrdenCompraService.ObtenerPorIdAsync(o.Id);
        if (ordenRecepcion is null) return;
        recepcionItems = ordenRecepcion.ItemsOrdenCompra.Select(it => new ItemRecepcion
        {
            ItemId           = it.Id,
            VarianteId       = it.VarianteId,
            NombreProducto   = $"{it.Variante?.Producto?.Nombre} {(it.Variante?.Talla != null ? $"· {it.Variante.Talla}" : "")} {(it.Variante?.Color != null ? $"· {it.Variante.Color}" : "")}".Trim(),
            CantidadOrdenada = it.CantidadOrdenada,
            CantidadRecibida = it.CantidadRecibida,
            CantidadAhora    = 0,
        }).ToList();
        observacionesRecepcion = "";
        mensajeRecepcion       = "";
        exitoRecepcion         = false;
        mostrarRecepcion       = true;
    }

    private void CerrarRecepcion() { mostrarRecepcion = false; ordenRecepcion = null; }

    private async Task ConfirmarRecepcionAsync()
    {
        mensajeRecepcion = "";
        guardandoRecepcion = true;
        try
        {
            var userId = GlobalState.UsuarioActual?.Id ?? 1;
            foreach (var it in recepcionItems.Where(i => i.CantidadAhora > 0))
            {
                // Entrada de inventario
                await InventarioService.AjustarStockAsync(
                    existenciaId: await ObtenerExistenciaIdAsync(it.VarianteId),
                    cantidad: it.CantidadAhora,
                    tipoMovimiento: TipoMovimiento.Entrada,
                    usuarioId: userId,
                    observaciones: $"Recepción OC {ordenRecepcion!.Numero}" + (string.IsNullOrEmpty(observacionesRecepcion) ? "" : $" · {observacionesRecepcion}")
                );

                // Actualizar CantidadRecibida en item
                var item = ordenRecepcion!.ItemsOrdenCompra.First(i => i.Id == it.ItemId);
                item.CantidadRecibida += it.CantidadAhora;
            }

            // Recalcular estado
            var todosCompletos = ordenRecepcion!.ItemsOrdenCompra.All(i => i.CantidadRecibida >= i.CantidadOrdenada);
            var algunoRecibido = ordenRecepcion.ItemsOrdenCompra.Any(i => i.CantidadRecibida > 0);
            ordenRecepcion.Estado = todosCompletos ? EstadoCompra.Recibida
                                  : algunoRecibido ? EstadoCompra.Parcial
                                  : EstadoCompra.Pendiente;
            await OrdenCompraService.ActualizarAsync(ordenRecepcion);

            todasOrdenes = await OrdenCompraService.ObtenerTodasAsync();
            Filtrar();
            exitoRecepcion   = true;
            mensajeRecepcion = $"Recepción registrada. Estado: {ordenRecepcion.Estado}.";
        }
        catch (Exception ex) { exitoRecepcion = false; mensajeRecepcion = $"Error: {ex.Message}"; }
        finally { guardandoRecepcion = false; }
    }

    private async Task<int> ObtenerExistenciaIdAsync(int varianteId)
    {
        var existencias = await InventarioService.ObtenerExistenciasAsync();
        return existencias.FirstOrDefault(e => e.VarianteId == varianteId)?.Id ?? 0;
    }

    private async Task ExportarOcPdfAsync(OrdenCompra? orden)
    {
        if (orden is null) return;
        var empresa = await EmpresaService.ObtenerAsync();
        var ruta    = await PdfService.GenerarOrdenCompraAsync(orden, empresa);
        try { await Share.Default.RequestAsync(new ShareFileRequest { Title = "Orden de Compra PDF", File = new ShareFile(ruta) }); }
        catch { }
    }

    private async Task ExportarCsvAsync()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Número,Fecha,Proveedor,Estado,Items,Subtotal,Total,Fecha Estimada");
        foreach (var o in ordenesFiltradas)
        {
            var proveedor = $"{o.Proveedor?.PrimerNombre} {o.Proveedor?.PrimerApellido}".Trim();
            sb.AppendLine($"{Csv(o.Numero)},{o.FechaCreacion:yyyy-MM-dd},{Csv(proveedor)},{Csv(o.Estado)},{o.ItemsOrdenCompra?.Count ?? 0},{o.SubtotalMonto ?? 0:F2},{o.TotalMonto ?? 0:F2},{o.FechaEstimadaRecepcion?.ToString("yyyy-MM-dd") ?? ""}");
        }
        var dir = Path.Combine(FileSystem.AppDataDirectory, "exports");
        Directory.CreateDirectory(dir);
        var ruta = Path.Combine(dir, $"compras_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        await File.WriteAllTextAsync(ruta, sb.ToString(), System.Text.Encoding.UTF8);
        try { await Share.Default.RequestAsync(new ShareFileRequest { Title = "Exportar compras", File = new ShareFile(ruta) }); }
        catch { }
    }

    private static string Csv(string? s) => s is null ? "" : $"\"{s.Replace("\"", "\"\"")}\"";
}
