using Arkon_ONE.Components.Shared;
using Entidades;
using LogicaNegocio.Constantes;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;

namespace Arkon_ONE.Components.Pages;

public partial class Cotizaciones
{
    private record ClienteOpcion(int Id, string Nombre);

    private List<OrdenTrabajo> cotizaciones = new();
    private int totalCotizaciones;
    private List<Producto> productos = new();
    private List<Cliente> clientes = new();
    private List<ClienteOpcion> clientesOpciones = new();
    private bool mostrarForm = false;
    private bool procesando = false;
    private string mensajeError = "";
    private string mensajeExito = "";
    private string busquedaProducto = "";
    private string busquedaCliente = "";
    private int clienteSeleccionadoId = 0;
    private DateTime? validaHasta = DateTime.Today.AddDays(15);
    private string notas = "Precios expresados en pesos colombianos (COP). Entrega en 3-5 días hábiles. Validez de la cotización indicada en el encabezado.";
    private List<ItemCotizacion> items = new();
    private OrdenTrabajo? cotizacionVista;
    private ConfiguracionEmpresa? empresaData;
    private Ubicacion? sedeData;

    // Variant picker
    private bool mostrarVariante = false;
    private Producto? productoVariante = null;
    private List<ExistenciaInventario> variantesDisponibles = new();
    private Dictionary<int, List<ExistenciaInventario>> existenciasPorProducto = new();
    private Dictionary<int, int> stockPorVariante = new();
    private Dictionary<int, int> stockPorProducto = new();

    // Agotado si requiere inventario y no tiene stock (existencias en 0 o sin filas registradas)
    private bool EstaAgotado(Producto p) => p.RequiereInventario
                                         && (!stockPorProducto.ContainsKey(p.Id)
                                             || stockPorProducto[p.Id] <= 0);

    private async Task ConfirmarEliminarAsync(int id)
    {
        if (await Confirmacion.Confirmar("¿Eliminar cotización?", "La cotización quedará cancelada. Esta acción no se puede deshacer.", "Eliminar"))
            await EliminarAsync(id);
    }

    private async Task ConfirmarConvertirAsync(int id)
    {
        if (await Confirmacion.Confirmar("¿Convertir en venta/encargo?", "Se creará una nueva orden a partir de esta cotización.", "Convertir"))
            await ConvertirEnVentaAsync(id);
    }

    private IEnumerable<Producto> ProductosFiltrados =>
        string.IsNullOrWhiteSpace(busquedaProducto)
            ? FiltrarYOrdenarProductos(productos).Take(20)
            : FiltrarYOrdenarProductos(
                productos.Where(p => p.Nombre.Contains(busquedaProducto, StringComparison.OrdinalIgnoreCase)
                                  || (p.CodigoSku ?? "").Contains(busquedaProducto, StringComparison.OrdinalIgnoreCase))
              ).Take(20);

    private bool MostrarAgotados { get; set; } = false;

    private IEnumerable<Producto> FiltrarYOrdenarProductos(IEnumerable<Producto> fuente)
    {
        var q = fuente;
        if (!MostrarAgotados)
            q = q.Where(p => !EstaAgotado(p));

        // Disponibles primero; luego por nombre para UX
        return q
            .OrderBy(p => EstaAgotado(p) ? 1 : 0)
            .ThenBy(p => p.Nombre);
    }

    private decimal _ivaTasa = Impuestos.IvaTasaPredeterminada;
    private decimal TotalForm    => items.Sum(i => i.PrecioUnitario * i.Cantidad);
    private decimal IvaForm      => Math.Round(TotalForm * _ivaTasa, 2, MidpointRounding.AwayFromZero);
    private decimal TotalConIva  => TotalForm + IvaForm;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var emp = await EmpresaService.ObtenerAsync();
            _ivaTasa = emp.IvaPorcentaje / 100m;
        }
        catch
        {
            Notificacion.MostrarAdvertencia($"No se pudo leer la configuración de IVA de la empresa; se usa {Impuestos.IvaTasaPredeterminada * 100m:0.#}% por defecto.");
        }

        productos = await ProductoService.ObtenerTodosAsync();
        clientes  = await ClienteService.ObtenerTodosAsync();
        var exs   = await InventarioService.ObtenerExistenciasAsync();
        await CargarAsync();

        stockPorVariante = exs
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.VarianteId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.CantidadDisponible));
        stockPorProducto = exs
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.CantidadDisponible));
        existenciasPorProducto = exs
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.ToList());

        clientesOpciones = new List<ClienteOpcion> { new ClienteOpcion(0, "— Consumidor final —") };
        clientesOpciones.AddRange(clientes.Select(c => new ClienteOpcion(c.Id, $"{c.PrimerNombre} {c.PrimerApellido}")));
    }

    private async Task CargarAsync()
    {
        var resultado = await OrdenTrabajoService.ObtenerCotizacionesPaginaAsync(paginaActual, CotPorPagina, busquedaCliente);
        cotizaciones = resultado.Items;
        totalCotizaciones = resultado.Total;

        // Auto-expirar cotizaciones vencidas
        var hoy = DateTime.Now.Date;
        var vencidas = cotizaciones
            .Where(c => c.Estado == EstadoOrden.Cotizacion
                     && c.FechaCompromisoEntrega.HasValue
                     && c.FechaCompromisoEntrega.Value.Date < hoy)
            .ToList();
        foreach (var c in vencidas)
        {
            await OrdenTrabajoService.CambiarEstadoAsync(c.Id, EstadoOrden.Expirada);
            c.Estado = EstadoOrden.Expirada;
        }
    }

    private void NuevaCotizacion()
    {
        mostrarForm = true;
        items = new();
        clienteSeleccionadoId = 0;
        validaHasta = DateTime.Today.AddDays(15);
        mensajeError = "";
    }

    private void CerrarForm()
    {
        mostrarForm = false;
        items.Clear();
    }

    private void AgregarItem(Producto p)
    {
        if (EstaAgotado(p))
        {
            mensajeError = $"Producto agotado: {p.Nombre}.";
            return;
        }

        if (p.RequiereInventario)
        {
            var disponibles = existenciasPorProducto
                .GetValueOrDefault(p.Id, new())
                .Where(e => e.CantidadDisponible > 0)
                .ToList();

            if (disponibles.Count > 0)
            {
                productoVariante      = p;
                variantesDisponibles  = disponibles;
                mostrarVariante       = true;
                return;
            }
            // Sin stock registrado → añadir sin variante
        }
        AgregarDirectoItem(p, null, null, null);
    }

    private void AgregarDirectoItem(Producto p, int? varianteId, string? talla, string? color)
    {
        var existe = items.FirstOrDefault(i => i.ProductoId == p.Id && i.VarianteProductoId == varianteId);
        if (existe is not null)
        {
            existe.Cantidad++;
        }
        else
        {
            items.Add(new ItemCotizacion
            {
                ProductoId        = p.Id,
                Nombre            = p.Nombre,
                PrecioUnitario    = p.PrecioBase,
                Cantidad          = 1,
                VarianteProductoId = varianteId,
                Talla             = talla,
                Color             = color
            });
        }
    }

    private void OnVarianteConfirmada(SelectorVariante.VarianteElegida v)
    {
        if (productoVariante is null) return;
        AgregarDirectoItem(productoVariante, v.VarianteId, v.Talla, v.Color);
        CerrarVariante();
    }

    private void CerrarVariante()
    {
        mostrarVariante      = false;
        productoVariante     = null;
        variantesDisponibles = new();
    }

    private async Task GuardarCotizacionAsync()
    {
        if (procesando) return;
        if (GlobalState.UsuarioActual is null)
        {
            mensajeError = "Tu sesión expiró. Inicia sesión de nuevo.";
            return;
        }
        mensajeError = "";
        if (!items.Any()) { mensajeError = "Agrega al menos un producto."; return; }
        procesando = true;
        try
        {
            var orden = new OrdenTrabajo
            {
                ClienteId = clienteSeleccionadoId == 0 ? null : clienteSeleccionadoId,
                UsuarioId = GlobalState.UsuarioActual?.Id ?? 0,
                TipoOrden = "cotizacion",
                Estado = "cotizacion",
                Prioridad = "normal",
                MetodoPago = null,
                SubtotalMonto  = TotalForm,
                DescuentoMonto = 0,
                IvaPorcentaje  = _ivaTasa * 100m,
                IvaMonto       = IvaForm,
                AnticipoPagado = 0,
                TotalMonto     = TotalConIva,
                FechaCompromisoEntrega = validaHasta,
                Descripcion = notas,
                ItemsOrdenTrabajo = items.Select(i => new ItemOrdenTrabajo
                {
                    Descripcion        = string.IsNullOrWhiteSpace(i.Talla) && string.IsNullOrWhiteSpace(i.Color)
                                          ? i.Nombre
                                          : $"{i.Nombre} ({string.Join(" · ", new[] { !string.IsNullOrWhiteSpace(i.Talla) ? $"Talla {i.Talla}" : null, !string.IsNullOrWhiteSpace(i.Color) ? i.Color : null }.Where(x => x is not null))})",
                    Cantidad           = i.Cantidad,
                    PrecioUnitario     = i.PrecioUnitario,
                    DescuentoMonto     = 0,
                    SubtotalMonto      = i.PrecioUnitario * i.Cantidad,
                    Estado             = "cotizacion",
                    ProductoId         = i.ProductoId,
                    VarianteProductoId = i.VarianteProductoId,
                    Talla              = i.Talla,
                    Color              = i.Color
                }).ToList()
            };
            var creada = await OrdenTrabajoService.CrearAsync(orden);
            mensajeExito = $"Cotización {creada.Numero} guardada.";
            CerrarForm();
            await CargarAsync();
            Notificacion.MostrarExito($"Cotización {creada.Numero} guardada correctamente.");
        }
        catch
        {
            mensajeError = "No se pudo guardar la cotización. Verifica los datos e inténtalo de nuevo.";
            Notificacion.MostrarError(mensajeError);
        }
        finally { procesando = false; }
    }

    private async Task AbrirVistaAsync(int id)
    {
        cotizacionVista = await OrdenTrabajoService.ObtenerPorIdAsync(id);
        try {
            empresaData = await EmpresaService.ObtenerAsync();
            await using var db = await DbFactory.CreateDbContextAsync();
            sedeData = await db.Ubicaciones.Include(u => u.Direccion).ThenInclude(d => d.Ciudad).AsNoTracking().FirstOrDefaultAsync();
        }
        catch {
            empresaData = null;
            sedeData = null;
        }
    }

    private async Task ImprimirCotizacionAsync()
    {
        try { await JS.InvokeVoidAsync("arkonPrint.printElementById", "cotizacion-imprimible", $"Cotización {cotizacionVista?.Numero}"); }
        catch { }
    }

    private async Task ExportarCotizacionPdfAsync()
    {
        if (cotizacionVista is null) return;
        try
        {
            var emp = empresaData ?? new ConfiguracionEmpresa();
            var ruta = await PdfService.GenerarCotizacionPdfAsync(cotizacionVista, emp);
            var bytes = await File.ReadAllBytesAsync(ruta);
            File.Delete(ruta);
            var guardada = await Archivos.GuardarPdfAsync($"Cotizacion_{cotizacionVista.Numero}", bytes);
            if (guardada is null) { Notificacion.MostrarInfo("Exportación cancelada."); return; }
            Notificacion.MostrarExito($"PDF guardado: {Path.GetFileName(guardada)}");
        }
        catch (Exception)
        {

            Notificacion.MostrarError("No se pudo generar el PDF de la cotización.");
        }
    }

    private async Task ConvertirEnVentaAsync(int id)
    {
        if (procesando) return;
        mensajeError = "";
        procesando = true;
        try
        {
            var orig = await OrdenTrabajoService.ObtenerPorIdAsync(id);
            if (orig is null) return;
            if (orig.Estado != EstadoOrden.Cotizacion)
            {
                Notificacion.MostrarAdvertencia("La cotización ya no está abierta.");
                return;
            }

            // Usar los datos congelados de la cotización: el total convertido debe
            // coincidir con lo que el cliente vio impreso (no re-precio con la tasa actual).
            var subtotal  = orig.SubtotalMonto ?? orig.ItemsOrdenTrabajo.Sum(i => i.PrecioUnitario * i.Cantidad);
            var descuento = orig.DescuentoMonto ?? 0;
            decimal ivaTasa;
            if (orig.IvaPorcentaje.HasValue)
                ivaTasa = orig.IvaPorcentaje.Value / 100m;
            else
            {
                ivaTasa = Impuestos.IvaTasaPredeterminada;
                try { var emp = await EmpresaService.ObtenerAsync(); ivaTasa = emp.IvaPorcentaje / 100m; }
                catch { Notificacion.MostrarAdvertencia($"No se pudo leer la configuración de IVA de la empresa; se usa {Impuestos.IvaTasaPredeterminada * 100m:0.#}% por defecto."); }
            }
            var ivaMonto = Math.Round((subtotal - descuento) * ivaTasa, 2, MidpointRounding.AwayFromZero);
            var nueva = new OrdenTrabajo
            {
                ClaveOperacion         = $"COT-{orig.Id}",
                ClienteId              = orig.ClienteId,
                UsuarioId              = GlobalState.UsuarioActual?.Id ?? orig.UsuarioId,
                TipoOrden              = orig.ClienteId.HasValue ? "encargo" : "venta",
                Estado                 = "pendiente",
                Prioridad              = orig.Prioridad,
                MetodoPago             = null,
                SubtotalMonto          = subtotal,
                DescuentoMonto         = descuento,
                IvaPorcentaje          = ivaTasa * 100m,
                IvaMonto               = ivaMonto,
                AnticipoPagado         = 0,
                TotalMonto             = subtotal - descuento + ivaMonto,
                FechaCompromisoEntrega = orig.FechaCompromisoEntrega,
                Descripcion            = $"Convertida desde cotización {orig.Numero}",
                ItemsOrdenTrabajo      = orig.ItemsOrdenTrabajo.Select(i => new ItemOrdenTrabajo
                {
                    Descripcion      = i.Descripcion,
                    Cantidad         = i.Cantidad,
                    PrecioUnitario   = i.PrecioUnitario,
                    DescuentoMonto   = i.DescuentoMonto,
                    SubtotalMonto    = i.SubtotalMonto,
                    Estado           = "pendiente",
                    ProductoId       = i.ProductoId,
                    VarianteProductoId = i.VarianteProductoId,
                    Color            = i.Color,
                    Talla            = i.Talla,
                    UrlImagenBordado = i.UrlImagenBordado,
                    Observaciones    = i.Observaciones,
                    EsServicio       = i.EsServicio
                }).ToList()
            };

            var creada = await OrdenTrabajoService.CrearAsync(nueva);
            orig.Estado = "convertida";
            await OrdenTrabajoService.ActualizarAsync(orig);
            Notificacion.MostrarExito($"Cotización convertida a la orden {creada.Numero}.");
            await CargarAsync();
        }
        catch
        {
            mensajeError = "No se pudo convertir la cotización en venta.";
            Notificacion.MostrarError(mensajeError);
        }
        finally { procesando = false; }
    }

    private async Task EliminarAsync(int id)
    {
        try
        {
            await OrdenTrabajoService.EliminarAsync(id);
            Notificacion.MostrarExito("Cotización eliminada.");
            await CargarAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar la cotización.");
        }
    }

    private string ImagenSrc(string? url)
    {
        var src = ImagenCache.Obtener(url);
        if (src != "" || string.IsNullOrWhiteSpace(url)) return src;

        try { return new Uri(url).AbsoluteUri; }
        catch { return url; }
    }

    private List<(string, string, string, string)> GetCotizacionesStats()
    {
        return new List<(string, string, string, string)>
        {
            ("Total", cotizaciones.Count.ToString(), "", ""),
            ("Abiertas", cotizaciones.Count(c => c.Estado == "cotizacion").ToString(), "", "var(--color-warning)"),
            ("Convertidas", cotizaciones.Count(c => c.Estado == "convertida").ToString(), "", "var(--color-success)"),
            ("Valor total", Moneda.Monto(cotizaciones.Sum(c => c.TotalMonto ?? 0)), "", ""),
        };
    }

    private const int CotPorPagina = 12;
    private int paginaActual = 1;
    private List<OrdenTrabajo> cotizacionesPagina => cotizaciones;
    private int TotalPaginas => Math.Max(1, (int)Math.Ceiling(totalCotizaciones / (double)CotPorPagina));

    private async Task IrAPagina(int pagina)
    {
        paginaActual = Math.Clamp(pagina, 1, TotalPaginas);
        await CargarAsync();
    }

    private async Task BuscarClienteAsync()
    {
        paginaActual = 1;
        await CargarAsync();
    }

    private class ItemCotizacion
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public decimal PrecioUnitario { get; set; }
        public int Cantidad { get; set; }
        public int? VarianteProductoId { get; set; }
        public string? Talla { get; set; }
        public string? Color { get; set; }
    }
}
