using AccesoDatos.Contexto;
using Arkon_ONE.Components.Shared;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using LogicaNegocio.Servicios;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;

namespace Arkon_ONE.Components.Pages;

public partial class Pedidos
{
    [Parameter] public int? OrdenId { get; set; }

    private bool modoEdicion => OrdenId.HasValue && OrdenId.Value > 0;
    private OrdenTrabajo? ordenEditando;

    private record CategoriaOpcion(int Id, string Nombre);
    private record ClienteOpcion(int Id, string Nombre);

    // ─── Atajos de teclado (arkon-keys) ───
    private DotNetObjectReference<Pedidos>? _keyRef;
    private bool _busquedaEnFoco;

    // ─── Constructor prenda personalizada ───
    private bool mostrarConstructor = false;
    private string constructorTipoPrenda = "camisa";
    private string constructorColorHex = "#FFFFFF";
    private string constructorColorNombre = "Blanco";
    private int constructorCantBordados = 1;
    private List<BordadoSlot> constructorBordados = new();
    private string constructorClienteNombre = "";
    private string constructorClienteTelefono = "";
    private string constructorClienteCorreo = "";
    private string constructorError = "";

    private static readonly (string Nombre, string Hex)[] ColoresPrenda =
    {
        ("Blanco", "#FFFFFF"), ("Negro", "#222222"), ("Azul", "#3B82F6"),
        ("Rojo", "#EF4444"), ("Verde", "#22C55E"), ("Gris", "#9CA3AF"),
        ("Amarillo", "#FCD34D"), ("Naranja", "#F97316"), ("Morado", "#8B5CF6"),
        ("Rosado", "#F472B6"), ("Azul Marino", "#1E3A5F"), ("Café", "#92400E")
    };

    private string[] PosicionesActuales => constructorTipoPrenda switch
    {
        "pantalon" => new[] { "Pierna izquierda", "Pierna derecha", "Bolsillo izquierdo", "Bolsillo derecho" },
        "gorra"    => new[] { "Frontal", "Lateral izquierdo", "Lateral derecho", "Visera" },
        _          => new[] { "Pecho izquierdo", "Pecho derecho", "Manga izquierda", "Manga derecha", "Cuello", "Espalda" }
    };

    // ─── Factura state ───
    private bool mostrarFactura = false;
    private OrdenTrabajo? facturaOrden;
    private Cliente? facturaCliente;
    private ConfiguracionEmpresa? facturaEmpresa;
    private Ubicacion? facturaSede;

    private Dictionary<int, int> stockPorProducto = new();
    private Dictionary<int, int> stockPorVariante = new();
    private Dictionary<int, List<ExistenciaInventario>> existenciasPorProducto = new();

    private int StockTotal(Producto p)   => stockPorProducto.GetValueOrDefault(p.Id, 0);
    // Agotado solo si requiere inventario, tiene al menos 1 existencia registrada, y está en 0
    private bool EstaAgotado(Producto p) => p.RequiereInventario
                                         && stockPorProducto.ContainsKey(p.Id)
                                         && stockPorProducto[p.Id] <= 0;

    // ─── Variant picker modal ───
    private bool mostrarVariante = false;
    private Producto? productoVariante = null;
    private List<ExistenciaInventario> variantesDisponibles = new();

    private List<Producto> productosOriginal = new();
    private List<Producto> productosFiltrados = new();
    private List<Cliente> clientes = new();
    private List<CategoriaProducto> categorias = new();
    private List<ItemCarrito> carrito = new();
    private List<CategoriaOpcion> categoriasOpciones = new();
    private List<ClienteOpcion> clientesOpciones = new();

    private bool cargando = true;
    private bool procesando = false;
    private bool panelAbierto = false;
    private string terminoBusqueda = "";
    private int categoriaFiltroId = 0;
    private int clienteSeleccionadoId = 0;
    private string metodoPago = "efectivo";
    private string metodoAnticipo = MetodoPago.Efectivo;
    private string tipoOrden = "venta";
    private DateTime? fechaCompromiso = DateTime.Today.AddDays(7);
    private decimal anticipo = 0;
    private string mensajeError = "";
    private string mensajeExito = "";
    private string numeroOrdenPreview = "OT-NUEVA";

    // Quick-add cliente
    private bool mostrarFormClienteRapido = false;
    private string nuevoClienteNombre = "";
    private string nuevoClienteApellido = "";
    private string nuevoClienteTelefono = "";
    private string errorClienteRapido = "";

    private decimal _ivaTasa = Impuestos.IvaTasaPredeterminada;

    private decimal Subtotal => carrito.Sum(i => i.Producto.PrecioBase * i.Cantidad);
    private decimal Iva => Math.Round(Subtotal * _ivaTasa, 2, MidpointRounding.AwayFromZero);
    private decimal Total => Subtotal + Iva;
    private decimal SaldoFinal => tipoOrden == TipoOrden.Encargo ? Total - anticipo : Total;
    private string IvaPct => (_ivaTasa * 100m).ToString("0");

    protected override async Task OnInitializedAsync()
    {
        productosOriginal = await ProductoService.ObtenerActivosAsync();
        productosFiltrados = productosOriginal;
        await ImagenCache.PrecargarAsync(productosOriginal.Select(p => p.UrlImagen));
        clientes = await ClienteService.ObtenerActivosAsync();
        categorias = await CategoriaService.ObtenerTodasAsync();

        try
        {
            var empresa = await EmpresaService.ObtenerAsync();
            _ivaTasa = empresa.IvaPorcentaje / 100m;
        }
        catch { /* fallback 19 % */ }

        // Build stock dict
        var existencias = await InventarioService.ObtenerExistenciasAsync();
        stockPorProducto = existencias
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.CantidadDisponible));
        stockPorVariante = existencias
            .GroupBy(e => e.VarianteId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.CantidadDisponible));
        existenciasPorProducto = existencias
            .Where(e => e.Variante is not null)
            .GroupBy(e => e.Variante!.ProductoId)
            .ToDictionary(g => g.Key, g => g.ToList());

        categoriasOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Todas las categorías") };
        categoriasOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));

        RefrescarClientesOpciones();

        cargando = false;

        if (modoEdicion)
            await CargarOrdenParaEdicionAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _keyRef = DotNetObjectReference.Create(this);
        try
        {
            await JS.InvokeVoidAsync("arkonKeys.registerPage", _keyRef);
        }
        catch (JSDisconnectedException) { }
        catch (JSException ex)
        {
            Console.Error.WriteLine($"Pedidos: no se pudo registrar el teclado: {ex.Message}");
        }
    }

    [JSInvokable]
    public async Task OnFunctionKey(string key)
    {
        try
        {
            switch (key)
            {
                case "F1":
                    await JS.InvokeVoidAsync("arkonKeys.focusElement", "pos-busqueda");
                    break;
                case "F4":
                    await ProcesarOrdenAsync();
                    break;
                // F3 / F9: reservadas, sin acción en el POS
            }
            StateHasChanged();
        }
        catch (Exception ex)
        {
            mensajeError = $"Error al procesar la tecla {key}: {ex.Message}";
            Console.Error.WriteLine($"Pedidos.OnFunctionKey({key}): {ex}");
            StateHasChanged();
        }
    }

    [JSInvokable]
    public async Task OnEscape()
    {
        try
        {
            if (mostrarConstructor) CerrarConstructor();
            else if (mostrarFactura) CerrarFactura();
            else if (mostrarFormClienteRapido) mostrarFormClienteRapido = false;
            else if (mostrarVariante) CerrarVariante();
            else return; // nada abierto: la palette maneja su propio Esc
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Pedidos.OnEscape: {ex}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("arkonKeys.unregisterPage");
        }
        catch (JSDisconnectedException) { }
        catch (JSException) { }
        _keyRef?.Dispose();
        _keyRef = null;
    }

    private async Task CargarOrdenParaEdicionAsync()
    {
        ordenEditando = await OrdenTrabajoService.ObtenerPorIdAsync(OrdenId!.Value);
        if (ordenEditando is null) return;

        tipoOrden = ordenEditando.TipoOrden ?? "encargo";
        clienteSeleccionadoId = ordenEditando.ClienteId ?? 0;
        metodoPago = ordenEditando.MetodoPago ?? "efectivo";
        anticipo = ordenEditando.AnticipoPagado ?? 0;
        fechaCompromiso = ordenEditando.FechaCompromisoEntrega ?? DateTime.Today.AddDays(7);

        carrito.Clear();
        foreach (var item in ordenEditando.ItemsOrdenTrabajo ?? new List<ItemOrdenTrabajo>())
        {
            var prod = productosOriginal.FirstOrDefault(p => p.Id == item.ProductoId)
                    ?? new Producto { Id = item.ProductoId ?? 0, Nombre = item.Descripcion ?? "", PrecioBase = item.PrecioUnitario };
            carrito.Add(new ItemCarrito
            {
                Producto = prod,
                Cantidad = item.Cantidad,
                VarianteProductoId = item.VarianteProductoId,
                Talla = item.Talla,
                Color = item.Color,
                UrlImagenBordado = item.UrlImagenBordado,
                Observaciones = item.Observaciones,
            });
        }
    }

    private string ImagenSrc(string? url)
    {
        var src = ImagenCache.Obtener(url);
        if (src != "" || string.IsNullOrWhiteSpace(url)) return src;

        try { return new Uri(url).AbsoluteUri; }
        catch { return url; }
    }

    private void RefrescarClientesOpciones()
    {
        clientesOpciones = new List<ClienteOpcion> { new ClienteOpcion(0, "Seleccionar cliente...") };
        clientesOpciones.AddRange(clientes.Select(c =>
        {
            var nombre = $"{c.PrimerNombre} {c.PrimerApellido}";
            if (!string.IsNullOrEmpty(c.NombreComercial)) nombre += $" ({c.NombreComercial})";
            return new ClienteOpcion(c.Id, nombre);
        }));
    }

    private void OnBusquedaInput(ChangeEventArgs e)
    {
        terminoBusqueda = e.Value?.ToString() ?? "";
        AplicarFiltros();
    }

    private void OnBusquedaKeyDown(KeyboardEventArgs e)
    {
        if (e.Key != "Enter" || !_busquedaEnFoco) return;
        if (productosFiltrados.Count == 0) return;
        IniciarAgregar(productosFiltrados[0]);
    }

    private void CambiarTipo(string nuevo)
    {
        tipoOrden = nuevo;
        mensajeError = "";
        mensajeExito = "";
    }

    private void AplicarFiltros()
    {
        IEnumerable<Producto> q = productosOriginal;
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

    private void IniciarAgregar(Producto p)
    {
        if (EstaAgotado(p)) return;

        // Si requiere inventario, abrir modal para elegir variante (talla/color)
        if (p.RequiereInventario)
        {
            var disponibles = existenciasPorProducto
                .GetValueOrDefault(p.Id, new())
                .Where(e => e.CantidadDisponible > 0)
                .ToList();

            // Si no hay variantes registradas, fallback a flujo antiguo (sin variante)
            if (disponibles.Count == 0)
            {
                AgregarDirecto(p, null, null, null);
                return;
            }
            // Aun con una sola variante, mostramos modal para consistencia de UX
            productoVariante = p;
            variantesDisponibles = disponibles;
            mostrarVariante = true;
            return;
        }

        // Producto de servicio / sin inventario
        AgregarDirecto(p, null, null, null);
    }

    private void AgregarDirecto(Producto p, int? varianteId, string? talla, string? color)
    {
        var existente = carrito.FirstOrDefault(i =>
            i.Producto.Id == p.Id && i.VarianteProductoId == varianteId);

        if (existente is not null)
        {
            // Validar no exceder stock disponible de esa variante
            if (varianteId.HasValue)
            {
                var stockVar = stockPorVariante.GetValueOrDefault(varianteId.Value, 0);
                if (existente.Cantidad + 1 > stockVar)
                {
                    mensajeError = $"Stock insuficiente para esta variante (máx {stockVar}).";
                    return;
                }
            }
            existente.Cantidad++;
        }
        else
        {
            carrito.Add(new ItemCarrito
            {
                Producto = p,
                Cantidad = 1,
                VarianteProductoId = varianteId,
                Talla = talla,
                Color = color
            });
        }
        mensajeError = "";
        mensajeExito = "";
    }

    private void OnVarianteConfirmada(SelectorVariante.VarianteElegida v)
    {
        if (productoVariante is null) return;
        AgregarDirecto(productoVariante, v.VarianteId, v.Talla, v.Color);
        CerrarVariante();
    }

    private void CerrarVariante()
    {
        mostrarVariante = false;
        productoVariante = null;
        variantesDisponibles = new();
    }

    private void AumentarCantidad(ItemCarrito item)
    {
        if (item.VarianteProductoId.HasValue)
        {
            var stockVar = stockPorVariante.GetValueOrDefault(item.VarianteProductoId.Value, 0);
            if (item.Cantidad + 1 > stockVar)
            {
                mensajeError = $"Stock insuficiente para {item.Producto.Nombre} {item.VariantLabel} (máx {stockVar}).";
                return;
            }
        }
        item.Cantidad++;
        mensajeError = "";
    }

    private void DisminuirCantidad(ItemCarrito item)
    {
        if (item.Cantidad > 1) item.Cantidad--;
        else carrito.Remove(item);
    }

    private void RemoverDelCarrito(ItemCarrito item) => carrito.Remove(item);

    private async Task ProcesarOrdenAsync()
    {
        if (procesando) return;
        mensajeError = "";
        mensajeExito = "";

        if (!carrito.Any())
        {
            mensajeError = "El carrito está vacío.";
            return;
        }
        if (tipoOrden == TipoOrden.Encargo && clienteSeleccionadoId == 0)
        {
            mensajeError = "El encargo requiere seleccionar un cliente.";
            return;
        }
        if (tipoOrden == TipoOrden.Encargo && anticipo > Total)
        {
            mensajeError = $"El anticipo (${anticipo:N0}) no puede ser mayor al total (${Total:N0}).";
            return;
        }

        // Pre-validar stock en UI antes de llamar al servicio
        if (tipoOrden != TipoOrden.Cotizacion)
        {
            foreach (var item in carrito.Where(i => i.VarianteProductoId.HasValue))
            {
                var stockVar = stockPorVariante.GetValueOrDefault(item.VarianteProductoId!.Value, 0);
                if (item.Cantidad > stockVar)
                {
                    mensajeError = $"Stock insuficiente: {item.Producto.Nombre} {item.VariantLabel} — disponible {stockVar}, solicitado {item.Cantidad}.";
                    return;
                }
            }
        }

        procesando = true;
        try
        {
            // Snapshot para factura (antes de limpiar carrito)
            var snapClienteId = clienteSeleccionadoId;
            var snapTipo      = tipoOrden;
            var snapAnticipo  = anticipo;
            var snapFecha     = fechaCompromiso;
            var snapMetodo    = metodoPago;

            var orden = new OrdenTrabajo
            {
                ClienteId = clienteSeleccionadoId == 0 ? null : clienteSeleccionadoId,
                UsuarioId = GlobalState.UsuarioActual?.Id ?? 0,
                TipoOrden = tipoOrden,
                Estado = tipoOrden == TipoOrden.Encargo ? EstadoOrden.Pendiente : EstadoOrden.Completado,
                Prioridad = Prioridad.Normal,
                MetodoPago = tipoOrden == TipoOrden.Venta ? metodoPago : null,
                SubtotalMonto = Subtotal,
                IvaPorcentaje = _ivaTasa * 100m,
                IvaMonto = Iva,
                DescuentoMonto = 0,
                AnticipoPagado = tipoOrden == TipoOrden.Encargo ? anticipo : Total,
                TotalMonto = Total,
                FechaCompromisoEntrega = tipoOrden == TipoOrden.Encargo ? fechaCompromiso : null,
                FechaEntrega = tipoOrden == TipoOrden.Venta ? DateTime.Now : null,
                Descripcion = $"{(tipoOrden == TipoOrden.Encargo ? "Encargo" : "Venta")} con {carrito.Sum(i => i.Cantidad)} producto(s)",
                ItemsOrdenTrabajo = carrito.Select(i => new ItemOrdenTrabajo
                {
                    Descripcion = string.IsNullOrEmpty(i.VariantLabel)
                                    ? i.Producto.Nombre
                                    : $"{i.Producto.Nombre} ({i.VariantLabel})",
                    Cantidad = i.Cantidad,
                    PrecioUnitario = i.Producto.PrecioBase,
                    DescuentoMonto = 0,
                    SubtotalMonto = i.Producto.PrecioBase * i.Cantidad,
                    Estado = tipoOrden == TipoOrden.Encargo ? EstadoOrden.Pendiente : EstadoOrden.Entregado,
                    ProductoId = i.Producto.Id > 0 ? i.Producto.Id : (int?)null,
                    VarianteProductoId = i.VarianteProductoId,
                    Talla = i.Talla,
                    Color = !string.IsNullOrEmpty(i.Color) ? i.Color : (tipoOrden == TipoOrden.Encargo ? i.Color : null),
                    UrlImagenBordado = tipoOrden == TipoOrden.Encargo ? i.UrlImagenBordado : null,
                    Observaciones = tipoOrden == TipoOrden.Encargo ? i.Observaciones : null
                }).ToList()
            };

            OrdenTrabajo creada;
            if (modoEdicion && ordenEditando is not null)
            {
                orden.Id = ordenEditando.Id;
                orden.Numero = ordenEditando.Numero;
                orden.FechaCreacion = ordenEditando.FechaCreacion;
                orden.Estado = ordenEditando.Estado;
                creada = await OrdenTrabajoService.ActualizarAsync(orden);
                mensajeExito = $"{(tipoOrden == "encargo" ? "Encargo" : "Venta")} {creada.Numero} actualizado correctamente.";
            }
            else
            {
                creada = await OrdenTrabajoService.CrearAsync(orden);
                mensajeExito = $"{(tipoOrden == "encargo" ? "Encargo" : "Venta")} {creada.Numero} registrado correctamente.";

                if (tipoOrden == TipoOrden.Encargo && anticipo > 0)
                {
                    await OrdenTrabajoService.RegistrarPagoAsync(creada.Id, anticipo, metodoAnticipo, GlobalState.UsuarioActual?.Id ?? 1, "Anticipo inicial");
                }
            }
            numeroOrdenPreview = creada.Numero;

            // ─── Preparar Factura ───
            facturaOrden  = creada;
            facturaCliente = snapClienteId > 0 ? clientes.FirstOrDefault(c => c.Id == snapClienteId) : null;
            try {
                facturaEmpresa = await EmpresaService.ObtenerAsync();
                await using var db = await DbFactory.CreateDbContextAsync();
                facturaSede = await db.Ubicaciones.Include(u => u.Direccion).ThenInclude(d => d.Ciudad).AsNoTracking().FirstOrDefaultAsync();
            }
            catch {
                facturaEmpresa = null;
                facturaSede = null;
            }
            mostrarFactura = true;

            carrito.Clear();
            clienteSeleccionadoId = 0;
            anticipo = 0;
        }
        catch (Exception ex)
        {
            mensajeError = $"Error: {ex.Message}";
        }
        finally
        {
            procesando = false;
        }
    }

    private void AbrirFormClienteRapido()
    {
        mostrarFormClienteRapido = true;
        nuevoClienteNombre = "";
        nuevoClienteApellido = "";
        nuevoClienteTelefono = "";
        errorClienteRapido = "";
    }

    private async Task GuardarClienteRapidoAsync()
    {
        errorClienteRapido = "";
        if (string.IsNullOrWhiteSpace(nuevoClienteNombre) || string.IsNullOrWhiteSpace(nuevoClienteApellido) || string.IsNullOrWhiteSpace(nuevoClienteTelefono))
        {
            errorClienteRapido = "Nombre, apellido y teléfono son obligatorios.";
            return;
        }
        try
        {
            var nuevo = new Cliente
            {
                PrimerNombre = nuevoClienteNombre.Trim(),
                PrimerApellido = nuevoClienteApellido.Trim(),
                Telefono = nuevoClienteTelefono.Trim(),
                Correo = "",
                TipoCliente = "individual",
                Estado = "activo"
            };
            var creado = await ClienteService.CrearAsync(nuevo);
            clientes = await ClienteService.ObtenerTodosAsync();
            RefrescarClientesOpciones();
            clienteSeleccionadoId = creado.Id;
            mostrarFormClienteRapido = false;
        }
        catch (Exception ex)
        {
            errorClienteRapido = "No se pudo guardar: " + ex.Message;
        }
    }

    private class BordadoSlot
    {
        public int Numero { get; set; }
        public string Posicion { get; set; } = "";
        public string? Base64 { get; set; }
        public string? NombreArchivo { get; set; }
        public string? RutaArchivo { get; set; }
    }

    private class ItemCarrito
    {
        public Producto Producto { get; set; } = null!;
        public int Cantidad { get; set; }
        public int? VarianteProductoId { get; set; }
        public string? Talla { get; set; }
        public string? Color { get; set; }
        public string? UrlImagenBordado { get; set; }
        public string? Observaciones { get; set; }
        public bool EsProductoPersonalizado { get; set; }

        public string VariantLabel
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(Talla))  parts.Add($"Talla {Talla}");
                if (!string.IsNullOrWhiteSpace(Color))  parts.Add(Color!);
                return string.Join(" · ", parts);
            }
        }
    }

    private void CerrarFactura()
    {
        mostrarFactura = false;
        facturaOrden   = null;
        facturaCliente = null;
    }

    private async Task ExportarFacturaPdf()
    {
        if (facturaOrden is null) return;
        try
        {
            var emp = facturaEmpresa ?? new ConfiguracionEmpresa();
            var ruta = await PdfService.GenerarFacturaAsync(facturaOrden, emp);
            try
            {
                await Share.Default.RequestAsync(new ShareFileRequest { Title = $"Factura {facturaOrden.Numero}", File = new ShareFile(ruta) });
            }
            catch { }
            Notificacion.MostrarExito($"PDF generado: {Path.GetFileName(ruta)}");
        }
        catch (Exception ex)
        {
            mensajeError = "Error generando PDF: " + ex.Message;
        }
    }

    private async Task ImprimirFactura()
    {
        try
        {
            await JS.InvokeVoidAsync("arkonPrint.printTicket", "factura-ticket", facturaEmpresa?.TicketAnchoMm ?? 80);
        }
        catch (Exception ex)
        {
            mensajeError = "Error al imprimir: " + ex.Message;
        }
    }

    private MarkupString RenderSvgMarkers(
        List<BordadoSlot> slots,
        Dictionary<string, (double cx, double cy)> coords,
        string[] colors)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var b in slots)
        {
            var idx = slots.IndexOf(b);
            var mc = colors[idx % colors.Length];
            if (coords.TryGetValue(b.Posicion, out var coord))
            {
                sb.Append($"<circle cx=\"{coord.cx}\" cy=\"{coord.cy}\" r=\"10\" fill=\"{mc}\" fill-opacity=\"0.85\" stroke=\"white\" stroke-width=\"1.5\"/>");
                sb.Append($"<text x=\"{coord.cx}\" y=\"{coord.cy + 4}\" text-anchor=\"middle\" fill=\"white\" font-size=\"9\" font-weight=\"bold\">{b.Numero}</text>");
            }
        }
        return new MarkupString(sb.ToString());
    }

    // ─── Constructor métodos ───
    private void AbrirConstructor()
    {
        constructorTipoPrenda = "camisa";
        constructorColorHex = "#FFFFFF";
        constructorColorNombre = "Blanco";
        constructorCantBordados = 1;
        constructorBordados = new List<BordadoSlot> { new BordadoSlot { Numero = 1 } };
        constructorClienteNombre = "";
        constructorClienteTelefono = "";
        constructorClienteCorreo = "";
        constructorError = "";
        mostrarConstructor = true;
    }

    private void CerrarConstructor() => mostrarConstructor = false;

    private void CambiarTipoPrenda(string tipo)
    {
        constructorTipoPrenda = tipo;
        foreach (var b in constructorBordados) b.Posicion = "";
    }

    private void SeleccionarColor(string nombre, string hex)
    {
        constructorColorNombre = nombre;
        constructorColorHex = hex;
    }

    private void OnCantBordadosChanged(int val)
    {
        constructorCantBordados = Math.Clamp(val, 1, 6);
        while (constructorBordados.Count < constructorCantBordados)
            constructorBordados.Add(new BordadoSlot { Numero = constructorBordados.Count + 1 });
        while (constructorBordados.Count > constructorCantBordados)
            constructorBordados.RemoveAt(constructorBordados.Count - 1);
    }

    private async Task OnBordadoImageChange(InputFileChangeEventArgs e, BordadoSlot slot)
    {
        var file = e.File;
        if (file is null) return;

        using var ms = new MemoryStream();
        using var stream = file.OpenReadStream(maxAllowedSize: 5_242_880);
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        // Preview inmediato vía base64
        slot.Base64 = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
        slot.NombreArchivo = file.Name;

        // Persistir en disco — ruta relativa guardada en UrlImagenBordado
        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "bordados");
            Directory.CreateDirectory(dir);
            var ext  = Path.GetExtension(file.Name).TrimStart('.').ToLower();
            var nombre = $"brd_{DateTime.Now:yyyyMMddHHmmssfff}_{slot.Numero}.{ext}";
            var ruta = Path.Combine(dir, nombre);
            await File.WriteAllBytesAsync(ruta, bytes);
            slot.RutaArchivo = ruta;
        }
        catch { /* si falla, quedará base64 como fallback */ }

        StateHasChanged();
    }

    private async Task OnItemBordadoImageChange(InputFileChangeEventArgs e, ItemCarrito item)
    {
        var file = e.File;
        if (file is null) return;

        using var ms = new MemoryStream();
        using var stream = file.OpenReadStream(maxAllowedSize: 5_242_880);
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "bordados");
            Directory.CreateDirectory(dir);
            var ext = Path.GetExtension(file.Name).TrimStart('.').ToLower();
            if (string.IsNullOrEmpty(ext)) ext = "png";
            var nombre = $"brd_item_{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}.{ext}";
            var ruta = Path.Combine(dir, nombre);
            await File.WriteAllBytesAsync(ruta, bytes);
            item.UrlImagenBordado = ruta;
        }
        catch
        {
            // Fallback a base64 si falla escritura
            item.UrlImagenBordado = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
        }

        await InvokeAsync(StateHasChanged);
    }

    private void AgregarConstructorAlCarrito()
    {
        constructorError = "";
        if (string.IsNullOrWhiteSpace(constructorClienteNombre) || string.IsNullOrWhiteSpace(constructorClienteTelefono))
        {
            constructorError = "Nombre y teléfono del cliente son requeridos.";
            return;
        }

        tipoOrden = "encargo";

        var tipoPrendaLabel = constructorTipoPrenda switch
        {
            "pantalon" => "Pantalón",
            "gorra"    => "Gorra",
            _          => "Camisa"
        };

        var posiciones = constructorBordados
            .Where(b => !string.IsNullOrWhiteSpace(b.Posicion))
            .Select(b => $"#{b.Numero} {b.Posicion}");

        var obs = $"{tipoPrendaLabel} · Color: {constructorColorNombre} · " +
                  string.Join(", ", posiciones) +
                  $" | {constructorClienteNombre} | Tel: {constructorClienteTelefono}";
        if (!string.IsNullOrEmpty(constructorClienteCorreo))
            obs += $" | {constructorClienteCorreo}";
        if (obs.Length > 490) obs = obs[..490];

        var primerSlot = constructorBordados.FirstOrDefault(b => !string.IsNullOrEmpty(b.Base64) || !string.IsNullOrEmpty(b.RutaArchivo));
        var primeraImg = primerSlot?.RutaArchivo ?? primerSlot?.Base64;

        var prodVirtual = new Producto
        {
            Id = 0,
            Nombre = $"Bordado - {tipoPrendaLabel}",
            PrecioBase = 0,
            RequiereInventario = false,
            UnidadMedida = "un",
            Estado = "activo",
            CategoriaId = 0
        };

        carrito.Add(new ItemCarrito
        {
            Producto = prodVirtual,
            Cantidad = 1,
            UrlImagenBordado = primeraImg,
            Observaciones = obs,
            Color = constructorColorNombre,
            EsProductoPersonalizado = true
        });

        mostrarConstructor = false;
        panelAbierto = true;
    }
}
