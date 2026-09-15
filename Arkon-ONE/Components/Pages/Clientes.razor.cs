using Entidades;
using LogicaNegocio.Constantes;

namespace Arkon_ONE.Components.Pages;

public partial class Clientes
{
    private List<Cliente> clientes = new();
    private List<Cliente> clientesFiltrados = new();
    private bool cargando = true;
    private bool mostrarFormCliente = false;
    private string filtroEstado = "";
    private string terminoBusqueda = "";
    private string mensajeError = "";

    private Cliente nuevoCliente = new() { Estado = "activo", TipoCliente = "individual" };
    private int editandoId = 0;
    private string mensajeTelefono = "";
    private bool telefonoValido = false;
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
    private string TextoBotonGuardar => editandoId > 0 ? "Guardar Cambios" : "Guardar Cliente";

    private record EstadoOpcion(string Label, string Value);
    private static readonly List<EstadoOpcion> estadosOpciones = new()
    {
        new("Estado: Todos", ""),
        new("Activo", "activo"),
        new("Inactivo", "inactivo")
    };

    protected override async Task OnInitializedAsync()
    {
        await CargarClientesAsync();
        cargando = false;
    }

    private async Task CargarClientesAsync()
    {
        clientes = await ClienteService.ObtenerTodosAsync();
        FiltrarClientes();
    }

    private void FiltrarClientes()
    {
        clientesFiltrados = clientes;
        if (!string.IsNullOrWhiteSpace(filtroEstado))
            clientesFiltrados = clientesFiltrados.Where(c => c.Estado == filtroEstado).ToList();
        if (!string.IsNullOrWhiteSpace(terminoBusqueda))
        {
            var t = terminoBusqueda.ToLower();
            clientesFiltrados = clientesFiltrados.Where(c =>
                c.PrimerNombre.ToLower().Contains(t) ||
                c.PrimerApellido.ToLower().Contains(t) ||
                c.Correo.ToLower().Contains(t) ||
                c.Telefono.Contains(t) ||
                (c.NombreComercial ?? "").ToLower().Contains(t)
            ).ToList();
        }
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
        mostrarFormCliente = false;
        mensajeError = string.Empty;
        mensajeTelefono = "";
        telefonoValido  = false;
        editandoId = 0;
        nuevoCliente = new() { Estado = "activo", TipoCliente = "individual" };
    }

    private async Task GuardarClienteAsync()
    {
        mensajeError = "";
        if (string.IsNullOrWhiteSpace(nuevoCliente.PrimerNombre) ||
            string.IsNullOrWhiteSpace(nuevoCliente.PrimerApellido) ||
            string.IsNullOrWhiteSpace(nuevoCliente.Correo) ||
            string.IsNullOrWhiteSpace(nuevoCliente.Telefono))
        {
            mensajeError = "Los campos marcados con * son obligatorios.";
            return;
        }
        if (editandoId > 0)
        {
            nuevoCliente.Id = editandoId;
            await ClienteService.ActualizarAsync(nuevoCliente);
        }
        else
        {
            await ClienteService.CrearAsync(nuevoCliente);
        }
        nuevoCliente = new() { Estado = "activo", TipoCliente = "individual" };
        editandoId = 0;
        mostrarFormCliente = false;
        await CargarClientesAsync();
    }

    private void EditarCliente(Cliente c)
    {
        editandoId = c.Id;
        nuevoCliente = new Cliente
        {
            Id = c.Id, PrimerNombre = c.PrimerNombre, PrimerApellido = c.PrimerApellido,
            Correo = c.Correo, Telefono = c.Telefono, NombreComercial = c.NombreComercial,
            TipoCliente = c.TipoCliente, Estado = c.Estado
        };
        mostrarFormCliente = true;
        mensajeError = "";
    }

    private async Task VerClienteAsync(Cliente c)
    {
        clienteDetalle = c;
        ordenesCliente = await OrdenTrabajoService.ObtenerPorClienteAsync(c.Id);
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
        c.Estado = c.Estado == Estado.Activo ? Estado.Inactivo : Estado.Activo;
        await ClienteService.ActualizarAsync(c);
        FiltrarClientes();
    }

    private async Task EliminarClienteAsync(int id)
    {
        await ClienteService.EliminarAsync(id);
        await CargarClientesAsync();
    }
}
