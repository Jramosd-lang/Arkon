using AccesoDatos.Contexto;
using Arkon_ONE.Services;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Storage;

namespace Arkon_ONE.Components.Pages;

public partial class Configuracion
{
    private record CategoriaOpcion(int Id, string Nombre);

    // Secciones reales sincronizadas con el seed de PermisosRol y AuthGuard
    private static readonly (string Codigo, string Etiqueta)[] SeccionesSistema =
    {
        ("home", "Inicio"), ("pedidos", "Pedidos"), ("ventas", "Ventas"),
        ("cotizaciones", "Cotizaciones"), ("inventario", "Inventario"), ("clientes", "Clientes"),
        ("metricas", "Métricas"), ("caja", "Caja"), ("compras", "Compras"), ("configuracion", "Configuración"),
    };

    private static string EtiquetaSeccion(string codigo)
        => SeccionesSistema.FirstOrDefault(s => s.Codigo == codigo).Etiqueta ?? codigo;


    // ─── Firebase config ───
    private string firebaseUrl     = "";
    private string firebaseSecret  = "";
    private string mensajeFirebase = "";
    private bool   exitoFirebase   = false;

    private async Task GuardarFirebaseConfigAsync()
    {
        await SecureStorage.Default.SetAsync("firebase_db_url",    firebaseUrl.Trim());
        await SecureStorage.Default.SetAsync("firebase_db_secret", firebaseSecret.Trim());
        exitoFirebase   = true;
        mensajeFirebase = "Configuración guardada. Reinicia la app para que Caja use los nuevos valores.";
    }

    private async Task ProbarFirebaseAsync()
    {
        if (string.IsNullOrWhiteSpace(firebaseUrl))
        {
            exitoFirebase   = false;
            mensajeFirebase = "Ingresa la URL de Firebase antes de probar.";
            return;
        }
        mensajeFirebase  = "";
        try
        {
            // Prueba: escribe un documento de test
            var testReporte = new ReporteDiario
            {
                Fecha           = "test",
                NombreEmpresa   = "Arkon ONE Test",
                TotalDiario     = 0,
                CantidadOrdenes = 0,
                HoraCierre      = DateTime.Now.ToString("HH:mm"),
                CerradoPor      = "Prueba de conexión"
            };
            var urlAnterior    = await SecureStorage.Default.GetAsync("firebase_db_url")    ?? "";
            var secretAnterior = await SecureStorage.Default.GetAsync("firebase_db_secret") ?? "";
            await SecureStorage.Default.SetAsync("firebase_db_url",    firebaseUrl.Trim());
            await SecureStorage.Default.SetAsync("firebase_db_secret", firebaseSecret.Trim());

            var ok  = await FirebaseSvc.EnviarReporteDiarioAsync(testReporte);

            if (urlAnterior != firebaseUrl.Trim())
            {
                await SecureStorage.Default.SetAsync("firebase_db_url",    urlAnterior);
                await SecureStorage.Default.SetAsync("firebase_db_secret", secretAnterior);
            }

            exitoFirebase   = ok;
            mensajeFirebase = ok
                ? "Conexión exitosa. Firebase recibió el documento de prueba."
                : "Firebase rechazó la solicitud. Revisa la URL, el secreto y las reglas de seguridad de la BD.";
        }
        catch
        {
            exitoFirebase   = false;
            mensajeFirebase = "No se pudo conectar con Firebase. Revisa la URL, el secreto y las reglas de seguridad.";
        }
        finally
        {
        }
    }

    private void IrACambiarPin() => NavigationManager.NavigateTo("/pin-setup?esCambio=true");

    private string ImagenSrc(string? url)
    {
        var src = ImagenCache.Obtener(url);
        if (src != "" || string.IsNullOrWhiteSpace(url)) return src;

        try { return new Uri(url).AbsoluteUri; }
        catch { return url; }
    }

    private async Task OnNuevoProductoImagenChange(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null) return;

        if (file.Size > ServicioImagenes.TamanoMaximoCarga)
        {
            Notificacion.MostrarAdvertencia($"La imagen supera el límite de 6 MB ({file.Size / 1_048_576.0:0.0} MB). Elige una más ligera o comprímela.");
            return;
        }

        try
        {
            nuevoProducto.UrlImagen = await Imagenes.GuardarOptimizadaAsync(file, "productos", "prod");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo cargar la imagen. Inténtalo de nuevo o elige otro archivo.");
        }

        await InvokeAsync(StateHasChanged);
    }

    // ─── Fin Firebase config ───

    private List<Usuario> usuarios = new();
    private List<Producto> productos = new();
    private List<CategoriaProducto> categorias = new();
    private List<CategoriaOpcion> categoriasProductoOpciones = new();
    private bool cargando = true;
    private bool mostrarFormUsuario = false;
    private Usuario? usuarioEditar = null;
    private bool mostrarFormProducto = false;
    private string nuevaCategoriaNombre = "";
    private string mensajeErrorProducto = "";
    private string mensajeExitoProducto = "";

    // ─── Catálogo variantes (sección global) ───
    private List<CatalogoTalla> catTallas  = new();
    private List<CatalogoColor> catColores = new();
    private string nuevaTallaCatalogo = "";
    private string nuevoColorCatalogo = "";

    // ─── Variantes — crear producto (selección de catálogo) ───
    private List<CatalogoTalla> prodTallasSeleccionadas  = new();
    private List<CatalogoColor> prodColoresSeleccionados = new();
    private int prodTallaDropdownId  = 0;
    private int prodColorDropdownId  = 0;

    private Producto nuevoProducto = new() { Estado = Estado.Activo, UnidadMedida = "unidad", RequiereInventario = true };

    // ─── Modal editar producto ───
    private bool mostrarEditarProducto = false;
    private int editarProductoId = 0;

    private List<PermisoRol> permisosDb = new();
    private List<Rol> rolesPermisos = new();
    private bool guardandoPermisos = false;
    private string mensajePermisos = "";

    private List<LogEvento> logEventos = new();
    private List<LogEvento> logEventosCompletos = new();
    private bool mostrarConsultaCambios;
    private bool exportandoCambios;
    private const int TamanoPaginaLog = 50;
    private int paginaLog = 1;
    private int totalLogEventos;
    private int TotalPaginasLog => Math.Max(1, (int)Math.Ceiling(totalLogEventos / (double)TamanoPaginaLog));

    // ─── Matriz de permisos (persistida en permisos_rol) ───
    private async Task CargarPermisosAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        rolesPermisos = await db.Roles.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Id).ToListAsync();
        permisosDb = await db.PermisosRol.AsNoTracking().ToListAsync();
    }

    private bool PuedeVer(int rolId, string seccion)
    {
        if (rolId == 1) return true; // Administrador siempre con acceso completo
        var p = permisosDb.FirstOrDefault(x => x.RolId == rolId && x.Seccion == seccion);
        return p?.PuedeVer ?? false;
    }

    private void CambiarPermiso(int rolId, string seccion, bool valor)
    {
        if (rolId == 1) return;
        var p = permisosDb.FirstOrDefault(x => x.RolId == rolId && x.Seccion == seccion);
        if (p is not null)
        {
            p.PuedeVer = valor;
            return;
        }
        var nuevo = new PermisoRol { RolId = rolId, Seccion = seccion, PuedeVer = valor };
        permisosDb.Add(nuevo);
    }

    private async Task GuardarPermisosAsync()
    {
        if (guardandoPermisos) return;
        guardandoPermisos = true;
        mensajePermisos = "";
        try
        {
            await using var db = await DbFactory.CreateDbContextAsync();
            foreach (var p in permisosDb.Where(x => x.RolId != 1))
            {
                var existente = await db.PermisosRol.FirstOrDefaultAsync(x => x.RolId == p.RolId && x.Seccion == p.Seccion);
                if (existente is null)
                    db.PermisosRol.Add(new PermisoRol { RolId = p.RolId, Seccion = p.Seccion, PuedeVer = p.PuedeVer });
                else
                    existente.PuedeVer = p.PuedeVer;
            }
            await db.SaveChangesAsync();
            mensajePermisos = "Permisos guardados correctamente.";
            Notificacion.MostrarExito("Matriz de permisos guardada.");
            await RegistrarLogAsync("Permisos", "Matriz de permisos actualizada");
        }
        catch
        {
            mensajePermisos = "No se pudieron guardar los permisos.";
            Notificacion.MostrarError(mensajePermisos);
        }
        finally
        {
            guardandoPermisos = false;
        }
    }

    // ─── Log de configuración (persistido en log_eventos) ───
    private async Task CargarLogAsync()
        => logEventos = await LogService.ObtenerRecientesAsync(5);

    private async Task AbrirConsultaCambiosAsync()
    {
        paginaLog = 1;
        await CargarPaginaLogAsync();
        mostrarConsultaCambios = true;
    }

    private async Task CargarPaginaLogAsync()
    {
        totalLogEventos = await LogService.ContarAsync();
        paginaLog = Math.Clamp(paginaLog, 1, TotalPaginasLog);
        logEventosCompletos = await LogService.ObtenerPaginaAsync(paginaLog, TamanoPaginaLog);
    }

    private async Task CambiarPaginaLogAsync(int pagina)
    {
        paginaLog = pagina;
        await CargarPaginaLogAsync();
    }

    private void CerrarConsultaCambios() => mostrarConsultaCambios = false;

    private async Task ExportarCambiosAExcelAsync()
    {
        if (exportandoCambios) return;
        exportandoCambios = true;
        try
        {
            var temporal = Path.Combine(FileSystem.CacheDirectory, $"cambios_{Guid.NewGuid():N}.csv");
            await using (var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await using (var escritor = new StreamWriter(archivo, new System.Text.UTF8Encoding(true)))
            {
                await CsvExporter.EscribirFilaAsync(escritor, new[] { "Fecha", "Categoría", "Cambio", "Detalle", "Usuario" });
                const int lote = 200;
                for (var pagina = 1; ; pagina++)
                {
                    var cambios = await LogService.ObtenerPaginaAsync(pagina, lote);
                    foreach (var l in cambios)
                        await CsvExporter.EscribirFilaAsync(escritor, new[]
                        {
                            CsvExporter.Fecha(l.FechaHora), l.Categoria, l.Mensaje, l.Detalle ?? "",
                            l.Usuario is null ? "" : $"{l.Usuario.PrimerNombre} {l.Usuario.PrimerApellido}"
                        });
                    if (cambios.Count < lote) break;
                }
            }
            var ruta = await Archivos.GuardarArchivoDesdeRutaAsync("arkon_cambios_configuracion", ".csv", "Archivo CSV", temporal);
            File.Delete(temporal);
            if (ruta is not null)
                Notificacion.MostrarExito("Cambios exportados en un archivo compatible con Excel.");
        }
        catch
        {
            Notificacion.MostrarError("No se pudieron exportar los cambios.");
        }
        finally
        {
            exportandoCambios = false;
        }
    }

    private async Task RegistrarLogAsync(string categoria, string mensaje)
    {
        await LogService.RegistrarAsync(categoria, mensaje, usuarioId: GlobalState.UsuarioActual?.Id);
        await CargarLogAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        await CargarDatosAsync();
        await CargarPermisosAsync();
        await CargarLogAsync();
        firebaseUrl    = await SecureStorage.Default.GetAsync("firebase_db_url")    ?? "";
        firebaseSecret = await SecureStorage.Default.GetAsync("firebase_db_secret") ?? "";
        cargando = false;
    }

    private async Task EmpresaGuardadaAsync(string nombreEmpresa)
    {
        await RegistrarLogAsync("Configuración", $"Datos de la empresa \"{nombreEmpresa}\" actualizados");
    }

    private async Task CargarDatosAsync()
    {
        usuarios = await UsuarioService.ObtenerTodosAsync();
        productos = await ProductoService.ObtenerActivosAsync();
        categorias = await CategoriaService.ObtenerTodasAsync();

        categoriasProductoOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Seleccionar categoría...") };
        categoriasProductoOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));

        catTallas  = await CatalogoVarianteService.ObtenerTallasAsync();
        catColores = await CatalogoVarianteService.ObtenerColoresAsync();
    }

    private async Task AgregarCategoriaAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nuevaCategoriaNombre)) return;
            var nombreCategoria = nuevaCategoriaNombre.Trim();
            await CategoriaService.CrearAsync(new CategoriaProducto { Nombre = nombreCategoria });
            nuevaCategoriaNombre = "";
            categorias = await CategoriaService.ObtenerTodasAsync();
            categoriasProductoOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Seleccionar categoría...") };
            categoriasProductoOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));
            Notificacion.MostrarExito("Categoría creada.");
            await RegistrarLogAsync("Catálogo", $"Categoría \"{nombreCategoria}\" creada");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo agregar la categoría.");
        }
    }

    private async Task EliminarCategoriaAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar categoría?", "La categoría se eliminará permanentemente.", "Eliminar")) return;
        try
        {
            await CategoriaService.EliminarAsync(id);
            categorias = await CategoriaService.ObtenerTodasAsync();
            Notificacion.MostrarExito("Categoría eliminada.");
            await RegistrarLogAsync("Catálogo", "Categoría eliminada");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar la categoría (puede estar en uso por productos).");
        }
    }

    private void CerrarFormUsuario()
    {
        mostrarFormUsuario = false;
    }

    private void AbrirNuevoUsuarioFab()
    {
        usuarioEditar = new Usuario { Estado = Estado.Activo, RolId = 2, Telefono = "" };
        mostrarFormUsuario = true;
    }

    private void EditarUsuario(Usuario u)
    {
        usuarioEditar = new Usuario { Id = u.Id, PrimerNombre = u.PrimerNombre, PrimerApellido = u.PrimerApellido, Correo = u.Correo, Telefono = u.Telefono ?? "", RolId = u.RolId, Estado = u.Estado };
        mostrarFormUsuario = true;
    }

    private async Task UsuarioGuardadoAsync((bool EsEdicion, int UsuarioId) args)
    {
        mostrarFormUsuario = false;
        usuarios = await UsuarioService.ObtenerTodosAsync();
        await RegistrarLogAsync("Usuarios", args.EsEdicion
            ? $"Usuario #{args.UsuarioId} actualizado"
            : "Nuevo usuario registrado");
        Notificacion.MostrarExito(args.EsEdicion ? "Usuario actualizado." : "Usuario creado.");
    }

    private async Task EliminarUsuarioAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar usuario?", "El usuario quedará inactivo y no podrá iniciar sesión.", "Eliminar")) return;
        try
        {
            await UsuarioService.EliminarAsync(id);
            usuarios = await UsuarioService.ObtenerTodosAsync();
            Notificacion.MostrarExito("Usuario desactivado.");
            await RegistrarLogAsync("Usuarios", $"Usuario #{id} desactivado");
        }
        catch (InvalidOperationException ex)
        {
            Notificacion.MostrarAdvertencia(ex.Message);
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar el usuario.");
        }
    }

    private Task RestablecerPinAsync(Usuario usuario)
    {
        // Exige reautenticación de un administrador/gerente y registra el evento.
        NavigationManager.NavigateTo($"/pin-setup?recuperar=true&usuarioObjetivo={usuario.Id}");
        return Task.CompletedTask;
    }

    private async Task EliminarProductoAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar producto?", "El producto quedará inactivo y dejará de venderse.", "Eliminar")) return;
        try
        {
            await ProductoService.EliminarAsync(id);
            productos = await ProductoService.ObtenerActivosAsync();
            Notificacion.MostrarExito("Producto desactivado.");
            await RegistrarLogAsync("Catálogo", $"Producto #{id} desactivado");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar el producto.");
        }
    }

    private void AbrirFormProducto()
    {
        mostrarFormProducto = true;
    }

    private void CancelarFormProducto()
    {
        mostrarFormProducto = false;
        mensajeErrorProducto = string.Empty;
        mensajeExitoProducto = string.Empty;
        nuevoProducto = new() { Estado = "activo", UnidadMedida = "unidad", RequiereInventario = true };
        prodTallasSeleccionadas.Clear();
        prodColoresSeleccionados.Clear();
        prodTallaDropdownId = 0;
        prodColorDropdownId = 0;
    }

    private bool guardandoProducto = false;

    private async Task GuardarProductoAsync()
    {
        if (guardandoProducto) return;

        var errores = new List<ErrorValidacion>();
        if (string.IsNullOrWhiteSpace(nuevoProducto.Nombre))
            errores.Add(new ErrorValidacion("El nombre del producto es obligatorio.", "cfg-prod-nombre", "Nombre"));
        if (nuevoProducto.CategoriaId == 0)
            errores.Add(new ErrorValidacion("Selecciona una categoría del catálogo.", "cfg-prod-categoria", "Categoría"));
        if (nuevoProducto.PrecioBase <= 0)
            errores.Add(new ErrorValidacion("El precio base debe ser mayor a 0.", "cfg-prod-precio", "Precio Base"));
        if (nuevoProducto.CostoEstimado > 0 && nuevoProducto.CostoEstimado >= nuevoProducto.PrecioBase)
            errores.Add(new ErrorValidacion(
                $"El costo estimado ({Moneda.Monto(nuevoProducto.CostoEstimado)}) no puede ser mayor o igual al precio de venta ({Moneda.Monto(nuevoProducto.PrecioBase)}). ¿Los pusiste al revés? Precio = lo que cobra el cliente; costo = lo que te cuesta a ti.",
                "cfg-prod-costo", "Costo Estimado"));
        if (!prodTallasSeleccionadas.Any() || !prodColoresSeleccionados.Any())
            errores.Add(new ErrorValidacion("Selecciona al menos una talla y un color para crear una variante válida.", "cfg-prod-variante", "Variantes"));

        if (errores.Count > 0)
        {
            await Validacion.MostrarAsync(errores);
            return;
        }

        guardandoProducto = true;
        try
        {
            var tallas  = prodTallasSeleccionadas.Select(t => t.Nombre).ToList();
            var colores = prodColoresSeleccionados.Select(c => c.Nombre).ToList();
            await ProductoService.CrearConVariantesAsync(nuevoProducto, tallas, colores);
            var nombreGuardado = nuevoProducto.Nombre;
            var variantesMsg   = tallas.Any() && colores.Any()
                ? $" con {tallas.Count}×{colores.Count} variantes"
                : "";
            CancelarFormProducto();
            productos = await ProductoService.ObtenerActivosAsync();
            mensajeExitoProducto = $"Producto \"{nombreGuardado}\" creado{variantesMsg}.";
            Notificacion.MostrarExito(mensajeExitoProducto);
            await RegistrarLogAsync("Catálogo", $"Producto \"{nombreGuardado}\" creado{variantesMsg}");
        }
        catch
        {
            mensajeErrorProducto = "No se pudo guardar el producto. Inténtalo de nuevo.";
            Notificacion.MostrarError(mensajeErrorProducto);
        }
        finally
        {
            guardandoProducto = false;
        }
    }

    // ─── Catálogo variantes ───
    private async Task AgregarTallaCatalogoAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nuevaTallaCatalogo)) return;
            var nombre = nuevaTallaCatalogo.Trim();
            await CatalogoVarianteService.CrearTallaAsync(nombre);
            nuevaTallaCatalogo = "";
            catTallas = await CatalogoVarianteService.ObtenerTallasAsync();
            Notificacion.MostrarExito("Talla agregada al catálogo.");
            await RegistrarLogAsync("Catálogo", $"Talla \"{nombre}\" agregada");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo agregar la talla.");
        }
    }

    private async Task EliminarTallaCatalogoAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar talla del catálogo?", "Se eliminará permanentemente.", "Eliminar")) return;
        try
        {
            await CatalogoVarianteService.EliminarTallaAsync(id);
            catTallas = await CatalogoVarianteService.ObtenerTallasAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar la talla.");
        }
    }

    private async Task AgregarColorCatalogoAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nuevoColorCatalogo)) return;
            var nombre = nuevoColorCatalogo.Trim();
            await CatalogoVarianteService.CrearColorAsync(nombre);
            nuevoColorCatalogo = "";
            catColores = await CatalogoVarianteService.ObtenerColoresAsync();
            Notificacion.MostrarExito("Color agregado al catálogo.");
            await RegistrarLogAsync("Catálogo", $"Color \"{nombre}\" agregado");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo agregar el color.");
        }
    }

    private async Task EliminarColorCatalogoAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar color del catálogo?", "Se eliminará permanentemente.", "Eliminar")) return;
        try
        {
            await CatalogoVarianteService.EliminarColorAsync(id);
            catColores = await CatalogoVarianteService.ObtenerColoresAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar el color.");
        }
    }

    private async Task OnTallaCatalogoKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await AgregarTallaCatalogoAsync();
    }

    private async Task OnColorCatalogoKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await AgregarColorCatalogoAsync();
    }

    // ─── Selección catálogo — crear producto ───
    private void AgregarTallaAProducto()
    {
        var t = catTallas.FirstOrDefault(x => x.Id == prodTallaDropdownId);
        if (t != null && !prodTallasSeleccionadas.Any(s => s.Id == t.Id))
            prodTallasSeleccionadas.Add(t);
        prodTallaDropdownId = 0;
    }

    private void AgregarColorAProducto()
    {
        var c = catColores.FirstOrDefault(x => x.Id == prodColorDropdownId);
        if (c != null && !prodColoresSeleccionados.Any(s => s.Id == c.Id))
            prodColoresSeleccionados.Add(c);
        prodColorDropdownId = 0;
    }

    // ─── Modal editar producto ───
    private void AbrirEditarProducto(int productoId)
    {
        editarProductoId = productoId;
        mostrarEditarProducto = true;
    }

    private void CerrarEditarProducto()
    {
        mostrarEditarProducto = false;
    }

    private async Task ProductoEditadoGuardadoAsync(string nombreProducto)
    {
        productos = await ProductoService.ObtenerActivosAsync();
        await RegistrarLogAsync("Catálogo", $"Producto \"{nombreProducto}\" actualizado");
        mostrarEditarProducto = false;
        Notificacion.MostrarExito("Producto actualizado.");
    }

    private async Task AgregarLogConfigAsync((string Titulo, string Descripcion) entrada)
    {
        await RegistrarLogAsync("Catálogo", $"{entrada.Titulo}: {entrada.Descripcion}");
    }

    private async Task OnEnterCategoria(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await AgregarCategoriaAsync();
    }

    // ─── Respaldos y mantenimiento ───
    private bool ocupadoMantenimiento = false;
    private string mensajeMantenimiento = "";
    private bool exitoMantenimiento = false;

    private async Task GenerarRespaldoAsync()
    {
        if (ocupadoMantenimiento) return;
        ocupadoMantenimiento = true;
        mensajeMantenimiento = "";
        try
        {
            var ruta = await EmpresaService.GenerarBackupAsync();
            var bytes = await File.ReadAllBytesAsync(ruta);
            var guardado = await Archivos.GuardarArchivoAsync("respaldo_arkon", ".db", "Base de datos Arkon ONE", bytes);
            if (guardado is null) { Notificacion.MostrarInfo("Respaldo cancelado."); return; }
            File.Delete(ruta); // el temporal ya no hace falta
            exitoMantenimiento = true;
            mensajeMantenimiento = $"Respaldo guardado: {Path.GetFileName(guardado)}";
            Notificacion.MostrarExito(mensajeMantenimiento);
            await RegistrarLogAsync("Respaldo", "Respaldo manual de base de datos generado");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo generar el respaldo.");
        }
        finally
        {
            ocupadoMantenimiento = false;
        }
    }

    private async Task RestaurarRespaldoAsync()
    {
        if (ocupadoMantenimiento) return;

        var primera = await Confirmacion.Confirmar(
            "¿Restaurar desde respaldo?",
            "Se REEMPLAZARÁ la base de datos actual por la del archivo que elijas. Se perderán los registros hechos después de ese respaldo.",
            "Continuar");
        if (!primera) return;

        var ruta = await Archivos.ElegirArchivoAsync("Selecciona el respaldo (.db)", ".db", "Base de datos Arkon ONE");
        if (ruta is null) return;

        var segunda = await Confirmacion.Confirmar(
            "Confirmación final",
            $"La base de datos actual será reemplazada por:\n{ruta}\n\nDespués de restaurar deberás reiniciar la aplicación.",
            "Restaurar ahora");
        if (!segunda) return;

        ocupadoMantenimiento = true;
        try
        {
            await EmpresaService.RestaurarBackupAsync(ruta);
            await RegistrarLogAsync("Respaldo", "Base de datos restaurada desde respaldo");
            Notificacion.MostrarExito("Base de datos restaurada. Cierra y vuelve a abrir la aplicación.");
            exitoMantenimiento = true;
            mensajeMantenimiento = "Restauración completada. Cierra y vuelve a abrir la aplicación.";
        }
        catch (InvalidOperationException ex)
        {
            Notificacion.MostrarError(ex.Message);
            mensajeMantenimiento = ex.Message;
            exitoMantenimiento = false;
        }
        catch
        {
            Notificacion.MostrarError("No se pudo restaurar el respaldo (cierra la app y reintenta si hay archivos en uso).");
        }
        finally
        {
            ocupadoMantenimiento = false;
        }
    }

    private async Task ExportarDatosCsvAsync()
    {
        if (ocupadoMantenimiento) return;
        var carpeta = await Archivos.ElegirCarpetaAsync();
        if (carpeta is null) return;

        ocupadoMantenimiento = true;
        try
        {
            await using var db = await DbFactory.CreateDbContextAsync();

            var clientes = CsvExporter.ConstruirCsv(
                new[] { "Id", "Nombre", "Apellido", "Correo", "Telefono", "Tipo", "Estado" },
                (await db.Clientes.AsNoTracking().ToListAsync()).Select(c => new[]
                {
                    $"{c.Id}", c.PrimerNombre, c.PrimerApellido, c.Correo, c.Telefono, c.TipoCliente, c.Estado
                }));

            var productos = CsvExporter.ConstruirCsv(
                new[] { "SKU", "Nombre", "Categoria", "Unidad", "Precio", "Costo", "RequiereInventario", "Estado" },
                (await db.Productos.Include(p => p.Categoria).AsNoTracking().ToListAsync()).Select(p => new[]
                {
                    p.CodigoSku ?? "", p.Nombre, p.Categoria?.Nombre ?? "", p.UnidadMedida,
                    CsvExporter.Num(p.PrecioBase), CsvExporter.Num(p.CostoEstimado),
                    p.RequiereInventario ? "Sí" : "No", p.Estado
                }));

            var ordenes = CsvExporter.ConstruirCsv(
                new[] { "Numero", "Fecha", "Tipo", "Estado", "Subtotal", "IVA", "Total" },
                (await db.OrdenesTrabajo.AsNoTracking().ToListAsync()).Select(o => new[]
                {
                    o.Numero, CsvExporter.Fecha(o.FechaCreacion), o.TipoOrden, o.Estado,
                    CsvExporter.Num(o.SubtotalMonto ?? 0), CsvExporter.Num(o.IvaMonto ?? 0),
                    CsvExporter.Num(o.TotalMonto ?? 0)
                }));

            var movimientos = CsvExporter.ConstruirCsv(
                new[] { "Fecha", "Cantidad", "Tipo", "Referencia", "Observaciones" },
                (await db.MovimientosInventario.AsNoTracking().ToListAsync()).Select(m => new[]
                {
                    CsvExporter.Fecha(m.FechaMovimiento), $"{m.Cantidad}", m.TipoMovimiento,
                    m.TipoReferencia ?? "", m.Observaciones ?? ""
                }));

            await File.WriteAllTextAsync(Path.Combine(carpeta, "arkon_clientes.csv"), clientes, new System.Text.UTF8Encoding(true));
            await File.WriteAllTextAsync(Path.Combine(carpeta, "arkon_productos.csv"), productos, new System.Text.UTF8Encoding(true));
            await File.WriteAllTextAsync(Path.Combine(carpeta, "arkon_ordenes.csv"), ordenes, new System.Text.UTF8Encoding(true));
            await File.WriteAllTextAsync(Path.Combine(carpeta, "arkon_movimientos.csv"), movimientos, new System.Text.UTF8Encoding(true));

            exitoMantenimiento = true;
            mensajeMantenimiento = $"4 archivos CSV exportados en {carpeta}";
            Notificacion.MostrarExito("Datos exportados (clientes, productos, órdenes, movimientos).");
            await RegistrarLogAsync("Respaldo", "Exportación completa de datos a CSV");
        }
        catch
        {
            Notificacion.MostrarError("No se pudieron exportar los datos.");
        }
        finally
        {
            ocupadoMantenimiento = false;
        }
    }

    private async Task LiberarEspacioAsync()
    {
        if (ocupadoMantenimiento) return;
        ocupadoMantenimiento = true;
        mensajeMantenimiento = "";
        try
        {
            var (archivos, bytes) = await Mantenimiento.LimpiarImagenesAsync(FileSystem.AppDataDirectory);
            if (archivos == 0)
            {
                mensajeMantenimiento = "No hay imágenes sin usar. Todo limpio.";
                Notificacion.MostrarInfo(mensajeMantenimiento);
            }
            else
            {
                mensajeMantenimiento = $"{archivos} imagen(es) eliminadas — {(bytes / 1_048_576.0):0.0} MB liberados.";
                Notificacion.MostrarExito(mensajeMantenimiento);
                await RegistrarLogAsync("Mantenimiento", $"Limpieza de imágenes: {archivos} archivos eliminados");
            }
            exitoMantenimiento = true;
        }
        catch
        {
            Notificacion.MostrarError("No se pudo ejecutar la limpieza de imágenes.");
        }
        finally
        {
            ocupadoMantenimiento = false;
        }
    }
}
