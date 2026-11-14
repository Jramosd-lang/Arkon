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
    private decimal constructorPrecio = 0;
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
    private bool guardandoClienteRapido = false;
    private string nuevoClienteTipo = "individual";
    private string nuevoClienteNombre = "";
    private string nuevoClienteSegundoNombre = "";
    private string nuevoClienteApellido = "";
    private string nuevoClienteSegundoApellido = "";
    private string nuevoClienteTipoIdentificacion = "RUI";
    private string nuevoClienteNumeroIdentificacion = "";
    private string nuevoClienteIdentificacionFiscal = "";
    private string nuevoClienteCorreo = "";
    private string nuevoClienteTelefono = "";
    private string nuevoClienteNombreComercial = "";
    private string errorClienteRapido = "";

    private static readonly string[] TiposIdentificacion =
    {
        "RUI", "Cédula de ciudadanía", "NIT", "Cédula de extranjería", "Pasaporte"
    };

    private sealed record MetodoPagoOpcion(string Value, string Text);
    private static readonly MetodoPagoOpcion[] MetodosPagoOpciones =
    {
        new(MetodoPago.Efectivo, "Efectivo"),
        new(MetodoPago.Tarjeta, "Tarjeta"),
        new(MetodoPago.Transferencia, "Transferencia"),
        new(MetodoPago.Otro, "Otro"),
    };

    private decimal _ivaTasa = Impuestos.IvaTasaPredeterminada;

// Subtotal incluye los bordados agregados a productos con inventario y los
// servicios de bordado directos (que no se cobran como producto).
private decimal Subtotal => carrito.Sum(i => i.Producto.PrecioBase * i.Cantidad
                                         + (i.ConBordado ? i.PrecioBordado * i.Cantidad : 0m)
                                         + (i.EsServicioBordado ? i.PrecioServicio * i.Cantidad : 0m));
// IVA opcional: el checkbox "Cobrar IVA" del panel decide si la venta lleva IVA
private bool cobrarIva = true;
private decimal Iva => cobrarIva ? Math.Round(Subtotal * _ivaTasa, 2, MidpointRounding.AwayFromZero) : 0m;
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

        await CargarStockAsync();

        categoriasOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Todas las categorías") };
        categoriasOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));

        RefrescarClientesOpciones();
        Nav.LocationChanged += OnNavegacion;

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
            Nav.LocationChanged -= OnNavegacion;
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

            if (item.EsServicio && !item.ProductoId.HasValue)
            {
                carrito.Add(new ItemCarrito
                {
                    Producto = new Producto { Id = 0, Nombre = item.Descripcion ?? "Servicio de bordado", PrecioBase = 0, RequiereInventario = false },
                    Cantidad = item.Cantidad,
                    Color = item.Color,
                    UrlImagenBordado = item.UrlImagenBordado,
                    Observaciones = item.Observaciones,
                    EsServicioBordado = true,
                    PrecioServicio = item.PrecioUnitario,
                });
                continue;
            }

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

    /// <summary>
    /// Mapea el carrito a ítems de la orden. Los bordados agregados a productos
    /// con inventario se crean como LÍNEA DE SERVICIO aparte (EsServicio): no
    /// descuentan stock, su precio completo es margen y llevan el ProductoId del
    /// producto decorado para atribuir la ganancia en los informes.
    /// </summary>
    private List<ItemOrdenTrabajo> CrearItemsDesdeCarrito()
    {
        var estadoItems = tipoOrden == TipoOrden.Encargo ? EstadoOrden.Pendiente : EstadoOrden.Entregado;

        var items = carrito.Where(i => !i.EsServicioBordado).Select(i => new ItemOrdenTrabajo
        {
            Descripcion = string.IsNullOrEmpty(i.VariantLabel)
                            ? i.Producto.Nombre
                            : $"{i.Producto.Nombre} ({i.VariantLabel})",
            Cantidad = i.Cantidad,
            PrecioUnitario = i.Producto.PrecioBase,
            DescuentoMonto = 0,
            SubtotalMonto = i.Producto.PrecioBase * i.Cantidad,
            Estado = estadoItems,
            ProductoId = i.Producto.Id > 0 ? i.Producto.Id : (int?)null,
            VarianteProductoId = i.VarianteProductoId,
            Talla = i.Talla,
            Color = !string.IsNullOrEmpty(i.Color) ? i.Color : null,
            UrlImagenBordado = tipoOrden == TipoOrden.Encargo ? i.UrlImagenBordado : null,
            Observaciones = i.Observaciones
        }).ToList();

        foreach (var i in carrito.Where(c => c.ConBordado && c.PrecioBordado > 0))
        {
            var posicion = string.IsNullOrWhiteSpace(i.PosicionBordado) ? "" : $" - {i.PosicionBordado}";
            items.Add(new ItemOrdenTrabajo
            {
                Descripcion = $"Bordado {i.Producto.Nombre}{posicion}",
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioBordado,
                DescuentoMonto = 0,
                SubtotalMonto = i.PrecioBordado * i.Cantidad,
                Estado = estadoItems,
                ProductoId = i.Producto.Id > 0 ? i.Producto.Id : (int?)null,
                UrlImagenBordado = i.UrlImagenBordado,
                Observaciones = i.Observaciones,
                EsServicio = true
            });
        }

        // El servicio de bordado directo no lleva producto: el ítem es un servicio
        // (ProductoId null, valor de producto 0) y su precio va como servicio.
        foreach (var i in carrito.Where(c => c.EsServicioBordado && c.PrecioServicio > 0))
        {
            items.Add(new ItemOrdenTrabajo
            {
                Descripcion = i.Producto.Nombre,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioServicio,
                DescuentoMonto = 0,
                SubtotalMonto = i.PrecioServicio * i.Cantidad,
                Estado = estadoItems,
                ProductoId = null,
                Color = !string.IsNullOrEmpty(i.Color) ? i.Color : null,
                UrlImagenBordado = tipoOrden == TipoOrden.Encargo ? i.UrlImagenBordado : null,
                Observaciones = i.Observaciones,
                EsServicio = true
            });
        }

        return items;
    }

    /// <summary>Recarga los diccionarios de stock desde la BD (tras vender, ajustar o navegar de vuelta).</summary>
    private async Task CargarStockAsync()
    {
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
    }

    private void OnNavegacion(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        try
        {
            var ruta = new Uri(e.Location).AbsolutePath;
            if (ruta.Equals("/pedidos", StringComparison.OrdinalIgnoreCase))
            {
                _ = InvokeAsync(async () =>
                {
                    try
                    {
                        await CargarStockAsync();
                        StateHasChanged();
                    }
                    catch (Exception ex) { Services.CrashLogger.Registrar("[Pedidos] Recarga de stock", ex); }
                });
            }
        }
        catch (Exception ex) { Services.CrashLogger.Registrar("[Pedidos] OnNavegacion", ex); }
    }

    private async Task ProcesarOrdenAsync()
    {
        if (procesando) return;
        if (GlobalState.UsuarioActual is null)
        {
            mensajeError = "Tu sesión expiró. Inicia sesión de nuevo para registrar la orden.";return;
        }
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

           // Bordados agregados sin precio: no se pueden registrar.
        foreach (var item in carrito.Where(c => c.ConBordado && c.PrecioBordado <= 0))
        {
            mensajeError = $"Ingresa el precio del bordado de {item.Producto.Nombre}.";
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
                IvaPorcentaje = cobrarIva ? _ivaTasa * 100m : 0m,
                IvaMonto = Iva,
                DescuentoMonto = 0,
                AnticipoPagado = tipoOrden == TipoOrden.Encargo ? anticipo : Total,
                TotalMonto = Total,
                FechaCompromisoEntrega = tipoOrden == TipoOrden.Encargo ? fechaCompromiso : null,
                FechaEntrega = tipoOrden == TipoOrden.Venta ? DateTime.Now : null,
                Descripcion = $"{(tipoOrden == TipoOrden.Encargo ? "Encargo" : "Venta")} con {carrito.Sum(i => i.Cantidad)} producto(s)",
                ItemsOrdenTrabajo = CrearItemsDesdeCarrito(),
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

            // El stock cambió (venta registrada o edición): refrescar el panel
            await CargarStockAsync();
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
        guardandoClienteRapido = false;
        nuevoClienteTipo = "individual";
        nuevoClienteNombre = "";
        nuevoClienteSegundoNombre = "";
        nuevoClienteApellido = "";
        nuevoClienteSegundoApellido = "";
        nuevoClienteTipoIdentificacion = "RUI";
        nuevoClienteNumeroIdentificacion = "";
        nuevoClienteIdentificacionFiscal = "";
        nuevoClienteCorreo = "";
        nuevoClienteTelefono = "";
        nuevoClienteNombreComercial = "";
        errorClienteRapido = "";
    }

    private void CerrarFormClienteRapido()
    {
        if (guardandoClienteRapido) return;
        mostrarFormClienteRapido = false;
        errorClienteRapido = "";
    }

    private static string NormalizarTelefono(string? telefono)
    {
        var digitos = new string((telefono ?? string.Empty).Where(char.IsDigit).ToArray());
        return digitos.Length == 12 && digitos.StartsWith("57", StringComparison.Ordinal)
            ? digitos[2..]
            : digitos;
    }

    private static string? TextoOpcional(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private async Task GuardarClienteRapidoAsync()
    {
        if (guardandoClienteRapido) return;
        errorClienteRapido = "";

        if (string.IsNullOrWhiteSpace(nuevoClienteNombre) || string.IsNullOrWhiteSpace(nuevoClienteApellido))
        {
            errorClienteRapido = "Nombre y apellido son obligatorios.";
            return;
        }
        if (string.IsNullOrWhiteSpace(nuevoClienteTelefono))
        {
            errorClienteRapido = "El teléfono es obligatorio.";
            return;
        }

        var telefono = NormalizarTelefono(nuevoClienteTelefono);
        if (telefono.Length != 10 || !telefono.StartsWith('3'))
        {
            errorClienteRapido = "El teléfono debe tener 10 dígitos e iniciar con 3 (ej: 3001234567).";
            return;
        }
        if (!string.IsNullOrWhiteSpace(nuevoClienteCorreo)
            && (!nuevoClienteCorreo.Contains('@') || !nuevoClienteCorreo.Contains('.')))
        {
            errorClienteRapido = "El correo no tiene un formato válido.";
            return;
        }

        guardandoClienteRapido = true;
        try
        {
            var numeroId = TextoOpcional(nuevoClienteNumeroIdentificacion);
            var nuevo = new Cliente
            {
                TipoCliente = nuevoClienteTipo,
                PrimerNombre = nuevoClienteNombre.Trim(),
                SegundoNombre = TextoOpcional(nuevoClienteSegundoNombre),
                PrimerApellido = nuevoClienteApellido.Trim(),
                SegundoApellido = TextoOpcional(nuevoClienteSegundoApellido),
                TipoIdentificacion = TextoOpcional(nuevoClienteTipoIdentificacion),
                NumeroIdentificacion = numeroId,
                IdentificacionFiscal = TextoOpcional(nuevoClienteIdentificacionFiscal) ?? numeroId,
                Correo = nuevoClienteCorreo.Trim(),
                Telefono = telefono,
                NombreComercial = TextoOpcional(nuevoClienteNombreComercial),
                Estado = "activo",
                EstadoTratamiento = "activo",
                FechaAutorizacionDatos = DateTime.Now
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
        finally
        {
            guardandoClienteRapido = false;
        }
    }

    private class BordadoSlot
    {
        public int Numero { get; set; }
        public string Posicion { get; set; } = "";
        public string? Base64 { get; set; }
        public string? NombreArchivo { get; set; }
        public string? RutaArchivo { get; set; }
        public string? Observaciones { get; set; }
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
        // Bordado agregado a un producto (línea de servicio aparte, no descuenta stock)
        public bool ConBordado { get; set; }
        public decimal PrecioBordado { get; set; }
        public string PosicionBordado { get; set; } = "";
        // Servicio de bordado directo: no hay producto, el valor del producto es 0.
        public bool EsServicioBordado { get; set; }
        public decimal PrecioServicio { get; set; }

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
        string? ruta = null;
        try
        {
            var emp = facturaEmpresa ?? new ConfiguracionEmpresa();
            ruta = await PdfService.GenerarFacturaAsync(facturaOrden, emp);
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
        finally
        {
            if (ruta is not null)
            {
                try { File.Delete(ruta); } catch { /* compartido o en uso: la limpieza diaria lo retira */ }
            }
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
        constructorPrecio = 0;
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
        if (constructorPrecio <= 0)
        {
            constructorError = "Ingresa el precio del servicio de bordado.";
            return;
        }

        var tipoPrendaLabel = constructorTipoPrenda switch
        {
            "pantalon" => "Pantalón",
            "gorra"    => "Gorra",
            _          => "Camisa"
        };

        var detalles = constructorBordados
            .Where(b => !string.IsNullOrWhiteSpace(b.Posicion) || !string.IsNullOrWhiteSpace(b.Observaciones))
            .Select(b => $"#{b.Numero} {b.Posicion}{(!string.IsNullOrWhiteSpace(b.Observaciones) ? $": {b.Observaciones}" : "")}");

        var obs = $"{tipoPrendaLabel} · Color: {constructorColorNombre} · " +
                  string.Join(", ", detalles);
        if (obs.Length > 490) obs = obs[..490];

        var primerSlot = constructorBordados.FirstOrDefault(b => !string.IsNullOrEmpty(b.Base64) || !string.IsNullOrEmpty(b.RutaArchivo));
        var primeraImg = primerSlot?.RutaArchivo ?? primerSlot?.Base64;

        // El valor del producto es 0: el cobro va íntegro como servicio de bordado.
        var prodVirtual = new Producto
        {
            Id = 0,
            Nombre = $"Servicio de bordado - {tipoPrendaLabel}",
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
            EsProductoPersonalizado = true,
            EsServicioBordado = true,
            PrecioServicio = constructorPrecio
        });

        mostrarConstructor = false;
        panelAbierto = true;
    }
}
