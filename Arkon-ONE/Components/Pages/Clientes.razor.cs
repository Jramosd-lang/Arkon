using Entidades;
using LogicaNegocio.Constantes;
using Arkon_ONE.Services;
using Radzen;

namespace Arkon_ONE.Components.Pages;

public partial class Clientes
{
    private List<Cliente> clientes = new();
    private List<Cliente> clientesFiltrados = new();
    private int totalClientes;
    private const int TamanoPagina = 10;
    private bool cargando = true;
    private bool mostrarFormCliente = false;
    private string filtroEstado = Estado.Activo;
    private string terminoBusqueda = "";
    private string mensajeError = "";

    private Cliente nuevoCliente = new() { Estado = "activo", TipoCliente = "individual", TipoIdentificacion = "RUI" };
    private static readonly string[] TiposIdentificacion =
    {
        "RUI", "Cédula de ciudadanía", "NIT", "Cédula de extranjería", "Pasaporte"
    };
    private int editandoId = 0;
    private bool guardandoCliente = false;
    private string mensajeTelefono = "";
    private bool telefonoValido = false;
    private bool aceptaTratamientoDatos;
    private Cliente? clienteDetalle;
    private List<OrdenTrabajo> ordenesCliente = new();

    // ─── Validación teléfono colombiano ───
    private static bool ValidarTelefono(string tel)
    {
        var t = tel.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        if (t.StartsWith("+57"))  t = t[3..];
        else if (t.StartsWith("57") && t.Length == 12) t = t[2..];
        return t.Length == 10 && t.StartsWith("3") && t.All(char.IsDigit);
    }

    private void ValidarTelefonoActual()
    {
        if (string.IsNullOrWhiteSpace(nuevoCliente.Telefono))
        {
            mensajeTelefono = "";
            telefonoValido  = false;
            return;
        }
        telefonoValido  = ValidarTelefono(nuevoCliente.Telefono);
        mensajeTelefono = telefonoValido
            ? "Número válido."
            : "Formato no reconocido. Verifica que sea un número colombiano de 10 dígitos (ej: 3001234567).";
    }
    // ─────────────────────────────────────

    private string TituloForm => editandoId > 0 ? "Editar Cliente" : "Nuevo Cliente";
    private string TextoBotonGuardar => guardandoCliente ? "Guardando…" : (editandoId > 0 ? "Guardar Cambios" : "Guardar Cliente");

    private record EstadoOpcion(string Label, string Value);
    private static readonly List<EstadoOpcion> estadosOpciones = new()
    {
        new("Activo", "activo"),
        new("Todos (administrativo)", ""),
        new("Inactivo", "inactivo")
    };
    private IEnumerable<EstadoOpcion> EstadosDisponibles => GlobalState.EsAdminOGerente
        ? estadosOpciones : estadosOpciones.Where(e => e.Value == Estado.Activo);

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await CargarClientesAsync();
        }
        catch (Exception)
        {
            Notificacion.MostrarError("No se pudieron cargar los clientes.");
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task CargarClientesAsync()
    {
        await CargarPaginaClientesAsync(new LoadDataArgs { Skip = 0, Top = TamanoPagina });
    }

    private async Task CargarPaginaClientesAsync(LoadDataArgs args)
    {
        var tamano = Math.Clamp(args.Top ?? TamanoPagina, 1, 200);
        var pagina = (args.Skip ?? 0) / tamano + 1;
        var resultado = await ClienteService.ObtenerPaginaAsync(filtroEstado, terminoBusqueda, pagina, tamano);
        clientes = resultado.Items;
        clientesFiltrados = clientes;
        totalClientes = resultado.Total;
    }

    private async Task CambiarFiltroAsync()
    {
        if (!GlobalState.EsAdminOGerente && filtroEstado != Estado.Activo)
            filtroEstado = Estado.Activo;
        await CargarClientesAsync();
    }

    private async Task FiltrarClientes()
    {
        await CargarClientesAsync();
    }

    private List<(string, string, string, string)> GetClientesStats()
    {
        var stats = new List<(string, string, string, string)>();
        var activos = clientes.Count(c => c.Estado == "activo");
        var empresas = clientes.Count(c => c.TipoCliente == "empresa");
        var individuales = clientes.Count(c => c.TipoCliente == "individual");
        stats.Add(("Total Clientes", clientes.Count.ToString(), activos + " activos", ""));
        stats.Add(("Tipo Empresa", empresas.ToString(), "", ""));
        stats.Add(("Tipo Individual", individuales.ToString(), "", ""));
        return stats;
    }

    private void CancelarFormCliente()
    {
        if (guardandoCliente) return;
        mostrarFormCliente = false;
        mensajeError = string.Empty;
        mensajeTelefono = "";
        telefonoValido  = false;
        aceptaTratamientoDatos = false;
        editandoId = 0;
        nuevoCliente = new() { Estado = "activo", TipoCliente = "individual", TipoIdentificacion = "RUI" };
    }

    private async Task GuardarClienteAsync()
    {
        if (guardandoCliente) return;

        var errores = new List<ErrorValidacion>();
        if (editandoId == 0 && !aceptaTratamientoDatos)
            errores.Add(new ErrorValidacion("Debes registrar la autorización de tratamiento de datos.", "cli-autorizacion", "Autorización"));
        if (string.IsNullOrWhiteSpace(nuevoCliente.PrimerNombre))
            errores.Add(new ErrorValidacion("El primer nombre es obligatorio.", "cli-nombre", "Primer Nombre"));
        if (string.IsNullOrWhiteSpace(nuevoCliente.PrimerApellido))
            errores.Add(new ErrorValidacion("El primer apellido es obligatorio.", "cli-apellido", "Primer Apellido"));
        if (string.IsNullOrWhiteSpace(nuevoCliente.Correo))
            errores.Add(new ErrorValidacion("El correo es obligatorio.", "cli-correo", "Correo"));
        else if (!nuevoCliente.Correo.Contains('@') || !nuevoCliente.Correo.Contains('.'))
            errores.Add(new ErrorValidacion("El correo no tiene un formato válido (ej: correo@empresa.com).", "cli-correo", "Correo"));
        if (string.IsNullOrWhiteSpace(nuevoCliente.Telefono))
            errores.Add(new ErrorValidacion("El teléfono es obligatorio.", "cli-telefono", "Teléfono"));
        else if (!ValidarTelefono(nuevoCliente.Telefono))
            errores.Add(new ErrorValidacion("El teléfono debe ser un número colombiano de 10 dígitos que inicie con 3 (ej: 3001234567).", "cli-telefono", "Teléfono"));

        if (errores.Count > 0)
        {
            await Validacion.MostrarAsync(errores);
            return;
        }

        guardandoCliente = true;
        try
        {
            if (editandoId > 0)
            {
                nuevoCliente.Id = editandoId;
                await ClienteService.ActualizarAsync(nuevoCliente);
                Notificacion.MostrarExito("Cliente actualizado correctamente.");
            }
            else
            {
                nuevoCliente.FechaAutorizacionDatos = DateTime.Now;
                await ClienteService.CrearAsync(nuevoCliente);
                Notificacion.MostrarExito($"Cliente {nuevoCliente.PrimerNombre} {nuevoCliente.PrimerApellido} creado correctamente.");
            }
            CancelarFormCliente();
            await CargarClientesAsync();
        }
        catch (InvalidOperationException ex)
        {
            mensajeError = ex.Message;
            Notificacion.MostrarAdvertencia(mensajeError);
        }
        catch (Exception)
        {
            mensajeError = "No se pudo guardar el cliente. Revisa los datos e inténtalo de nuevo (el correo no debe estar registrado por otro cliente).";
            Notificacion.MostrarError(mensajeError);
        }
        finally
        {
            guardandoCliente = false;
        }
    }

    private void EditarCliente(Cliente c)
    {
        editandoId = c.Id;
        nuevoCliente = new Cliente
        {
            Id = c.Id,
            TipoCliente = c.TipoCliente,
            PrimerNombre = c.PrimerNombre,
            SegundoNombre = c.SegundoNombre,
            PrimerApellido = c.PrimerApellido,
            SegundoApellido = c.SegundoApellido,
            CostoUnitario = c.CostoUnitario,
            TipoReferencia = c.TipoReferencia,
            Notas = c.Notas,
            NombreComercial = c.NombreComercial,
            IdentificacionFiscal = c.IdentificacionFiscal,
            TipoIdentificacion = c.TipoIdentificacion,
            NumeroIdentificacion = c.NumeroIdentificacion,
            Correo = c.Correo,
            Telefono = c.Telefono,
            NotasInternas = c.NotasInternas,
            DescuentoPorcentaje = c.DescuentoPorcentaje,
            Estado = c.Estado,
            FechaAfiliacion = c.FechaAfiliacion,
            FechaAutorizacionDatos = c.FechaAutorizacionDatos,
            FechaInactivacion = c.FechaInactivacion,
            MotivoInactivacion = c.MotivoInactivacion,
            InactivadoPorUsuarioId = c.InactivadoPorUsuarioId,
            FechaUltimaOperacion = c.FechaUltimaOperacion,
            FechaRevisionRetencion = c.FechaRevisionRetencion,
            EstadoTratamiento = c.EstadoTratamiento,
            BloqueadoComercial = c.BloqueadoComercial,
            FechaSolicitudSupresion = c.FechaSolicitudSupresion
        };
        mostrarFormCliente = true;
        mensajeError = "";
        ValidarTelefonoActual();
    }

    private async Task VerClienteAsync(Cliente c)
    {
        clienteDetalle = c;
        if (c.Estado == Estado.Inactivo && GlobalState.EsAdminOGerente)
        {
            await LogService.RegistrarAsync(
                "Privacidad",
                "Consulta administrativa de cliente inactivo",
                $"Cliente #{c.Id}",
                GlobalState.UsuarioActual?.Id);
        }
        try
        {
            ordenesCliente = await OrdenTrabajoService.ObtenerPorClienteAsync(c.Id);
        }
        catch
        {
            ordenesCliente = new();
            Notificacion.MostrarError("No se pudo cargar el historial de órdenes del cliente.");
        }
    }

    private void CerrarDetalle()
    {
        clienteDetalle = null;
        ordenesCliente = new();
    }

    private void EditarClienteDesdeDetalle()
    {
        var c = clienteDetalle;
        CerrarDetalle();
        if (c is not null) EditarCliente(c);
    }

    private async Task ToggleEstadoAsync(Cliente c)
    {
        var desactivando = c.Estado == Estado.Activo;
        var confirmado = await Confirmacion.Confirmar(
            desactivando ? "Desactivar cliente" : "Activar cliente",
            desactivando
                ? $"El cliente {c.PrimerNombre} {c.PrimerApellido} quedará inactivo y no aparecerá en los listados de venta, pero su historial se conserva."
                : $"El cliente {c.PrimerNombre} {c.PrimerApellido} volverá a estar activo.",
            desactivando ? "Desactivar" : "Activar");

        if (!confirmado) return;

        try
        {
            if (desactivando)
                await ClienteService.InactivarAsync(c.Id, GlobalState.UsuarioActual?.Id, "Inactivación administrativa desde Clientes.");
            else
                await ClienteService.ReactivarAsync(c.Id, GlobalState.UsuarioActual?.Id);
            await LogService.RegistrarAsync("Privacidad", desactivando ? "Cliente inactivado y bloqueado para uso comercial" : "Cliente reactivado", $"Cliente #{c.Id}", GlobalState.UsuarioActual?.Id);
            Notificacion.MostrarExito(desactivando ? "Cliente desactivado." : "Cliente activado.");
            await CargarClientesAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo cambiar el estado del cliente.");
        }
    }
}
