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

    private async Task OnProductoEditImagenChange(InputFileChangeEventArgs e)
    {
        if (productoEditando is null) return;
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
            productoEditando.UrlImagen = ruta;
        }
        catch
        {
            productoEditando.UrlImagen = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
        }

        await InvokeAsync(StateHasChanged);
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

    private async Task OnVarianteImagenChange(InputFileChangeEventArgs e, VarianteProducto v)
    {
        if (productoEditando is null) return;
        var file = e.File;
        if (file is null) return;

        using var ms = new MemoryStream();
        using var stream = file.OpenReadStream(maxAllowedSize: 6_291_456);
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        string? rutaFinal;
        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "imagenes", "variantes");
            Directory.CreateDirectory(dir);
            var ext = Path.GetExtension(file.Name).TrimStart('.').ToLower();
            if (string.IsNullOrEmpty(ext)) ext = "png";
            var nombre = $"var_{v.Id}_{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}.{ext}";
            var ruta = Path.Combine(dir, nombre);
            await File.WriteAllBytesAsync(ruta, bytes);
            rutaFinal = ruta;
        }
        catch
        {
            rutaFinal = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
        }

        try
        {
            await ProductoService.ActualizarImagenVarianteAsync(v.Id, rutaFinal);
            v.UrlImagen = rutaFinal;
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al guardar la imagen de la variante: " + ex.Message;
        }
        await InvokeAsync(StateHasChanged);
    }

    private async Task QuitarImagenVarianteAsync(VarianteProducto v)
    {
        try
        {
            await ProductoService.ActualizarImagenVarianteAsync(v.Id, null);
            v.UrlImagen = null;
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al quitar la imagen de la variante: " + ex.Message;
        }
    }

    // ─── Fin Firebase config ───

    private List<Usuario> usuarios = new();
    private List<Producto> productos = new();
    private List<CategoriaProducto> categorias = new();
    private List<CategoriaOpcion> categoriasProductoOpciones = new();
    private bool cargando = true;
    private bool mostrarFormUsuario = false;
    private bool mostrarFormProducto = false;
    private string nuevaCategoriaNombre = "";
    private string contrasenaUsuario = "";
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

    // ─── Variantes — editar producto (selección de catálogo) ───
    private List<CatalogoTalla> editTallasSeleccionadas  = new();
    private List<CatalogoColor> editColoresSeleccionados = new();
    private int  editTallaDropdownId  = 0;
    private int  editColorDropdownId  = 0;
    private bool guardandoVariantes   = false;

    private List<Entidades.Rol> rolesOpciones = new();

    private Usuario nuevoUsuario = new() { Estado = Estado.Activo, RolId = 2, Telefono = "" };
    private Producto nuevoProducto = new() { Estado = Estado.Activo, UnidadMedida = "unidad" };
    private int editandoUsuarioId = 0;

    // ─── Edición de productos ───
    private bool mostrarEditarProducto = false;
    private Producto? productoEditando = null;
    private bool guardandoEditarProducto = false;
    private string mensajeErrorEditarProducto = "";
    private static readonly string[] unidadesOpciones = { "unidad", "metro", "kilo", "gramo", "litro", "caja", "par", "rollo", "paquete" };

    private string TituloFormUsuario => editandoUsuarioId > 0 ? "Editar Usuario" : "Nuevo Usuario";
    private string TextoBotonUsuario => editandoUsuarioId > 0 ? "Guardar Cambios" : "Guardar";
    private string HintPassword => editandoUsuarioId > 0 ? "(dejar vacío para no cambiar)" : "";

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

    // ─── Empresa ───
    private ConfiguracionEmpresa empresa = new();
    private bool   guardandoEmpresa = false;
    private bool   exitoEmpresa     = false;
    private string mensajeEmpresa   = "";

    private async Task GuardarEmpresaAsync()
    {
        mensajeEmpresa = "";
        if (string.IsNullOrWhiteSpace(empresa.Nombre))
        {
            exitoEmpresa   = false;
            mensajeEmpresa = "El nombre de la empresa es obligatorio.";
            return;
        }
        if (empresa.IvaPorcentaje < 0 || empresa.IvaPorcentaje > 100)
        {
            exitoEmpresa   = false;
            mensajeEmpresa = "El IVA debe estar entre 0 y 100.";
            return;
        }
        guardandoEmpresa = true;
        try
        {
            await EmpresaService.GuardarAsync(empresa);
            exitoEmpresa   = true;
            mensajeEmpresa = "Datos guardados correctamente.";
            logEntradas.Insert(0, new() { Titulo = "Empresa actualizada", Descripcion = $"Datos de \"{empresa.Nombre}\" guardados" });
        }
        catch (Exception ex)
        {
            exitoEmpresa   = false;
            mensajeEmpresa = $"Error: {ex.Message}";
        }
        finally { guardandoEmpresa = false; }
    }

    protected override async Task OnInitializedAsync()
    {
        await CargarDatosAsync();
        empresa        = await EmpresaService.ObtenerAsync();
        firebaseUrl    = await SecureStorage.Default.GetAsync("firebase_db_url")    ?? "";
        firebaseSecret = await SecureStorage.Default.GetAsync("firebase_db_secret") ?? "";
        cargando = false;
    }

    private async Task CargarDatosAsync()
    {
        usuarios = await UsuarioService.ObtenerTodosAsync();
        productos = await ProductoService.ObtenerActivosAsync();
        await ImagenCache.PrecargarAsync(productos
            .Select(p => p.UrlImagen)
            .Concat(productos.SelectMany(p => p.Variantes ?? new List<VarianteProducto>()).Select(v => v.UrlImagen)));
        categorias = await CategoriaService.ObtenerTodasAsync();
        rolesOpciones = await AutorizacionService.ObtenerRolesAsync();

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

    private void CancelarFormUsuario()
    {
        mostrarFormUsuario = false;
        mensajeError = string.Empty;
        editandoUsuarioId = 0;
        nuevoUsuario = new() { Estado = "activo", RolId = 2, Telefono = "" };
        contrasenaUsuario = "";
    }

    private void AbrirNuevoUsuarioFab()
    {
        editandoUsuarioId = 0;
        nuevoUsuario = new() { Estado = "activo", RolId = 2, Telefono = "" };
        contrasenaUsuario = "";
        mostrarFormUsuario = true;
    }

    private void EditarUsuario(Usuario u)
    {
        editandoUsuarioId = u.Id;
        nuevoUsuario = new Usuario { Id = u.Id, PrimerNombre = u.PrimerNombre, PrimerApellido = u.PrimerApellido, Correo = u.Correo, Telefono = u.Telefono ?? "", RolId = u.RolId, Estado = u.Estado };
        contrasenaUsuario = "";
        mostrarFormUsuario = true;
        mensajeError = "";
    }

    private async Task GuardarUsuarioAsync()
    {
        try
        {
            mensajeError = "";
            if (string.IsNullOrWhiteSpace(nuevoUsuario.PrimerNombre) || string.IsNullOrWhiteSpace(nuevoUsuario.PrimerApellido) || string.IsNullOrWhiteSpace(nuevoUsuario.Correo))
            {
                mensajeError = "Nombre, apellido y correo son obligatorios.";
                return;
            }
            if (editandoUsuarioId == 0 && string.IsNullOrWhiteSpace(contrasenaUsuario))
            {
                mensajeError = "La contraseña es obligatoria para usuarios nuevos.";
                return;
            }
            if (editandoUsuarioId > 0)
            {
                await UsuarioService.ActualizarAsync(nuevoUsuario);
                if (!string.IsNullOrWhiteSpace(contrasenaUsuario))
                    await UsuarioService.CambiarContrasenaAsync(editandoUsuarioId, contrasenaUsuario);
                logEntradas.Insert(0, new() { Titulo = "Usuario actualizado", Descripcion = $"Se editaron los datos del usuario #{editandoUsuarioId}" });
            }
            else
            {
                await UsuarioService.CrearAsync(nuevoUsuario, contrasenaUsuario);
                logEntradas.Insert(0, new() { Titulo = "Usuario creado", Descripcion = "Nuevo usuario registrado" });
            }
            nuevoUsuario = new() { Estado = "activo", RolId = 2, Telefono = "" };
            contrasenaUsuario = "";
            editandoUsuarioId = 0;
            mostrarFormUsuario = false;
            usuarios = await UsuarioService.ObtenerTodosAsync();
        }
        catch (Exception ex)
        {
            mensajeError = "Error al guardar el usuario: " + ex.Message;
        }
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

    // ─── Selección catálogo — editar producto ───
    private void AgregarTallaAEdit()
    {
        var t = catTallas.FirstOrDefault(x => x.Id == editTallaDropdownId);
        if (t != null && !editTallasSeleccionadas.Any(s => s.Id == t.Id))
            editTallasSeleccionadas.Add(t);
        editTallaDropdownId = 0;
    }

    private void AgregarColorAEdit()
    {
        var c = catColores.FirstOrDefault(x => x.Id == editColorDropdownId);
        if (c != null && !editColoresSeleccionados.Any(s => s.Id == c.Id))
            editColoresSeleccionados.Add(c);
        editColorDropdownId = 0;
    }

    private async Task AgregarVariantesEditAsync()
    {
        if (productoEditando == null || !editTallasSeleccionadas.Any() || !editColoresSeleccionados.Any()) return;
        guardandoVariantes = true;
        try
        {
            var tallas  = editTallasSeleccionadas.Select(t => t.Nombre).ToList();
            var colores = editColoresSeleccionados.Select(c => c.Nombre).ToList();
            await ProductoService.AgregarVariantesAsync(productoEditando.Id, tallas, colores);
            var n = tallas.Count * colores.Count;
            editTallasSeleccionadas.Clear();
            editColoresSeleccionados.Clear();
            editTallaDropdownId = 0;
            editColorDropdownId = 0;
            productoEditando = await ProductoService.ObtenerPorIdAsync(productoEditando.Id);
            logEntradas.Insert(0, new() { Titulo = "Variantes agregadas", Descripcion = $"+{n} variantes en \"{productoEditando?.Nombre}\"" });
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al agregar las variantes: " + ex.Message;
        }
        finally { guardandoVariantes = false; }
    }

    private async Task EliminarVarianteEditAsync(int varianteId)
    {
        if (!await Confirmacion.Confirmar("¿Eliminar variante?", "La variante se eliminará junto con su inventario asociado.", "Eliminar")) return;
        try
        {
            await ProductoService.EliminarVarianteAsync(varianteId);
            if (productoEditando != null)
                productoEditando = await ProductoService.ObtenerPorIdAsync(productoEditando.Id);
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al eliminar la variante: " + ex.Message;
        }
    }

    private async Task OnEnterCategoria(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") await AgregarCategoriaAsync();
    }

    // ─── Editar producto ───
    private async Task AbrirEditarProductoAsync(int productoId)
    {
        try
        {
            productoEditando = await ProductoService.ObtenerPorIdAsync(productoId);
            mensajeErrorEditarProducto = "";
            mostrarEditarProducto = true;
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al cargar el producto: " + ex.Message;
        }
    }

    private void CancelarEditarProducto()
    {
        mostrarEditarProducto = false;
        productoEditando = null;
        mensajeErrorEditarProducto = "";
        editTallasSeleccionadas.Clear();
        editColoresSeleccionados.Clear();
        editTallaDropdownId = 0;
        editColorDropdownId = 0;
        guardandoVariantes = false;
    }

    private async Task GuardarEditarProductoAsync()
    {
        mensajeErrorEditarProducto = "";
        if (productoEditando == null) return;
        if (string.IsNullOrWhiteSpace(productoEditando.Nombre))
        {
            mensajeErrorEditarProducto = "El nombre del producto es obligatorio.";
            return;
        }
        if (productoEditando.CategoriaId == 0)
        {
            mensajeErrorEditarProducto = "Selecciona una categoría.";
            return;
        }
        if (productoEditando.PrecioBase <= 0)
        {
            mensajeErrorEditarProducto = "El precio base debe ser mayor a 0.";
            return;
        }

        guardandoEditarProducto = true;
        try
        {
            await ProductoService.ActualizarAsync(productoEditando);
            productos = await ProductoService.ObtenerActivosAsync();
            logEntradas.Insert(0, new() { Titulo = "Producto actualizado", Descripcion = $"Se editó \"{productoEditando.Nombre}\"" });
            mostrarEditarProducto = false;
            productoEditando = null;
        }
        catch (Exception ex)
        {
            mensajeErrorEditarProducto = "Error al guardar el producto: " + ex.Message;
        }
        finally
        {
            guardandoEditarProducto = false;
        }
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
