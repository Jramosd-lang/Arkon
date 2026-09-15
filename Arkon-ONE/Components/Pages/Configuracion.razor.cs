using Arkon_ONE.Services;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Maui.Storage;

namespace Arkon_ONE.Components.Pages;

public partial class Configuracion
{
    private record CategoriaOpcion(int Id, string Nombre);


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

            var svc = new FirebaseService();
            var ok  = await svc.EnviarReporteDiarioAsync(testReporte);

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
        catch (Exception ex)
        {
            exitoFirebase   = false;
            mensajeFirebase = $"Error de conexión: {ex.Message}";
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
            nuevoProducto.UrlImagen = ruta;
        }
        catch
        {
            nuevoProducto.UrlImagen = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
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
    private string mensajeError = "";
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

    private Producto nuevoProducto = new() { Estado = Estado.Activo, UnidadMedida = "unidad" };

    // ─── Modal editar producto ───
    private bool mostrarEditarProducto = false;
    private int editarProductoId = 0;

    private List<PermisoRolConfig> permisos = new()
    {
        new() { Rol = "Administradores", Descripcion = "Control operacional completo", Dashboard = true, Inventario = true, Finanzas = true, Configuracion = true },
        new() { Rol = "Vendedores", Descripcion = "Tareas operativas diarias", Dashboard = true, Inventario = true, Finanzas = false, Configuracion = false },
        new() { Rol = "Bodegueros", Descripcion = "Gestión de inventario", Dashboard = true, Inventario = true, Finanzas = false, Configuracion = false },
    };

    private List<LogEntrada> logEntradas = new()
    {
        new() { Titulo = "Configuración cargada", Descripcion = "Sistema iniciado correctamente" },
        new() { Titulo = "Base de datos", Descripcion = "SQLite conectado y operativo" },
        new() { Titulo = "Servicios", Descripcion = "Todos los servicios registrados" },
    };

    protected override async Task OnInitializedAsync()
    {
        await CargarDatosAsync();
        firebaseUrl    = await SecureStorage.Default.GetAsync("firebase_db_url")    ?? "";
        firebaseSecret = await SecureStorage.Default.GetAsync("firebase_db_secret") ?? "";
        cargando = false;
    }

    private async Task EmpresaGuardadaAsync(string nombreEmpresa)
    {
        logEntradas.Insert(0, new() { Titulo = "Empresa actualizada", Descripcion = $"Datos de \"{nombreEmpresa}\" guardados" });
    }

    private async Task CargarDatosAsync()
    {
        usuarios = await UsuarioService.ObtenerTodosAsync();
        productos = await ProductoService.ObtenerActivosAsync();
        await ImagenCache.PrecargarAsync(productos
            .Select(p => p.UrlImagen)
            .Concat(productos.SelectMany(p => p.Variantes ?? new List<VarianteProducto>()).Select(v => v.UrlImagen)));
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
            await CategoriaService.CrearAsync(new CategoriaProducto { Nombre = nuevaCategoriaNombre.Trim() });
            nuevaCategoriaNombre = "";
            categorias = await CategoriaService.ObtenerTodasAsync();
            categoriasProductoOpciones = new List<CategoriaOpcion> { new CategoriaOpcion(0, "Seleccionar categoría...") };
            categoriasProductoOpciones.AddRange(categorias.Select(c => new CategoriaOpcion(c.Id, c.Nombre)));
            logEntradas.Insert(0, new() { Titulo = "Categoría creada", Descripcion = "Se agregó nueva categoría" });
        }
        catch (Exception ex)
        {
            mensajeError = "Error al agregar la categoría: " + ex.Message;
        }
    }

    private async Task EliminarCategoriaAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar categoría?", "La categoría se eliminará permanentemente.", "Eliminar")) return;
        try
        {
            await CategoriaService.EliminarAsync(id);
            categorias = await CategoriaService.ObtenerTodasAsync();
        }
        catch (Exception ex)
        {
            mensajeError = "Error al eliminar la categoría: " + ex.Message;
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
        logEntradas.Insert(0, args.EsEdicion
            ? new() { Titulo = "Usuario actualizado", Descripcion = $"Se editaron los datos del usuario #{args.UsuarioId}" }
            : new() { Titulo = "Usuario creado", Descripcion = "Nuevo usuario registrado" });
    }

    private async Task EliminarUsuarioAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar usuario?", "El usuario quedará inactivo y no podrá iniciar sesión.", "Eliminar")) return;
        try
        {
            await UsuarioService.EliminarAsync(id);
            usuarios = await UsuarioService.ObtenerTodosAsync();
            logEntradas.Insert(0, new() { Titulo = "Usuario eliminado", Descripcion = $"Se desactivó el usuario #{id}" });
        }
        catch (Exception ex)
        {
            mensajeError = "Error al eliminar el usuario: " + ex.Message;
        }
    }

    private async Task EliminarProductoAsync(int id)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar producto?", "El producto quedará inactivo y dejará de venderse.", "Eliminar")) return;
        try
        {
            await ProductoService.EliminarAsync(id);
            productos = await ProductoService.ObtenerActivosAsync();
            logEntradas.Insert(0, new() { Titulo = "Producto desactivado", Descripcion = $"Producto #{id} eliminado del catálogo" });
        }
        catch (Exception ex)
        {
            mensajeErrorProducto = "Error al eliminar el producto: " + ex.Message;
        }
    }

    private void CancelarFormProducto()
    {
        mostrarFormProducto = false;
        mensajeErrorProducto = string.Empty;
        mensajeExitoProducto = string.Empty;
        nuevoProducto = new() { Estado = "activo", UnidadMedida = "unidad" };
        prodTallasSeleccionadas.Clear();
        prodColoresSeleccionados.Clear();
        prodTallaDropdownId = 0;
        prodColorDropdownId = 0;
    }

    private async Task GuardarProductoAsync()
    {
        try
        {
            mensajeErrorProducto = "";
            mensajeExitoProducto = "";
            if (string.IsNullOrWhiteSpace(nuevoProducto.Nombre)) { mensajeErrorProducto = "El nombre del producto es obligatorio."; return; }
            if (nuevoProducto.CategoriaId == 0) { mensajeErrorProducto = "Selecciona una categoría."; return; }
            if (nuevoProducto.PrecioBase <= 0) { mensajeErrorProducto = "El precio base debe ser mayor a 0."; return; }

            var tallas  = prodTallasSeleccionadas.Select(t => t.Nombre).ToList();
            var colores = prodColoresSeleccionados.Select(c => c.Nombre).ToList();
            await ProductoService.CrearConVariantesAsync(nuevoProducto, tallas, colores);
            var nombreGuardado = nuevoProducto.Nombre;
            var variantesMsg   = tallas.Any() && colores.Any()
                ? $" con {tallas.Count}×{colores.Count} variantes"
                : "";
            nuevoProducto = new() { Estado = "activo", UnidadMedida = "unidad" };
            prodTallasSeleccionadas.Clear();
            prodColoresSeleccionados.Clear();
            prodTallaDropdownId = 0;
            prodColorDropdownId = 0;
            productos = await ProductoService.ObtenerActivosAsync();
            mensajeExitoProducto = $"Producto \"{nombreGuardado}\" creado{variantesMsg}.";
            logEntradas.Insert(0, new() { Titulo = "Producto creado", Descripcion = $"Se agregó \"{nombreGuardado}\" al catálogo{variantesMsg}" });
        }
        catch (Exception ex)
        {
            mensajeErrorProducto = "Error al guardar el producto: " + ex.Message;
        }
    }

    // ─── Catálogo variantes ───
    private async Task AgregarTallaCatalogoAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nuevaTallaCatalogo)) return;
            await CatalogoVarianteService.CrearTallaAsync(nuevaTallaCatalogo.Trim());
            nuevaTallaCatalogo = "";
            catTallas = await CatalogoVarianteService.ObtenerTallasAsync();
            logEntradas.Insert(0, new() { Titulo = "Talla agregada", Descripcion = "Nueva talla en catálogo global" });
        }
        catch (Exception ex)
        {
            mensajeError = "Error al agregar la talla: " + ex.Message;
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
        catch (Exception ex)
        {
            mensajeError = "Error al eliminar la talla: " + ex.Message;
        }
    }

    private async Task AgregarColorCatalogoAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nuevoColorCatalogo)) return;
            await CatalogoVarianteService.CrearColorAsync(nuevoColorCatalogo.Trim());
            nuevoColorCatalogo = "";
            catColores = await CatalogoVarianteService.ObtenerColoresAsync();
            logEntradas.Insert(0, new() { Titulo = "Color agregado", Descripcion = "Nuevo color en catálogo global" });
        }
        catch (Exception ex)
        {
            mensajeError = "Error al agregar el color: " + ex.Message;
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
        catch (Exception ex)
        {
            mensajeError = "Error al eliminar el color: " + ex.Message;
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
        logEntradas.Insert(0, new() { Titulo = "Producto actualizado", Descripcion = $"Se editó \"{nombreProducto}\"" });
        mostrarEditarProducto = false;
    }

    private async Task AgregarLogConfigAsync((string Titulo, string Descripcion) entrada)
    {
        logEntradas.Insert(0, new() { Titulo = entrada.Titulo, Descripcion = entrada.Descripcion });
    }

    private async Task OnEnterCategoria(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await AgregarCategoriaAsync();
    }

    private class PermisoRolConfig
    {
        public string Rol { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public bool Dashboard { get; set; }
        public bool Inventario { get; set; }
        public bool Finanzas { get; set; }
        public bool Configuracion { get; set; }
    }

    private class LogEntrada
    {
        public string Titulo { get; set; } = "";
        public string Descripcion { get; set; } = "";
    }
}
