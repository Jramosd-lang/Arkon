using Entidades;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class ClienteServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private ClienteService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new ClienteService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task CrearYObtener_Cliente()
    {
        var cliente = await _service.CrearAsync(new Cliente
        {
            TipoCliente = "empresa",
            PrimerNombre = "María",
            PrimerApellido = "Gómez",
            Correo = "maria@test.local",
            Telefono = "3011112222",
            Estado = "activo",
            NombreComercial = "Bordados María"
        });

        var obtenido = await _service.ObtenerPorIdAsync(cliente.Id);
        Assert.NotNull(obtenido);
        Assert.Equal("Bordados María", obtenido!.NombreComercial);
        Assert.True(obtenido.FechaAfiliacion > DateTime.MinValue);
    }

    [Fact]
    public async Task EliminarCliente_DejaInactivo_PreservaRegistro()
    {
        var cliente = await _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Pedro",
            PrimerApellido = "Ruiz",
            Correo = "pedro@test.local",
            Telefono = "3022223333",
            Estado = "activo"
        });

        await _service.EliminarAsync(cliente.Id);

        var obtenido = await _service.ObtenerPorIdAsync(cliente.Id);
        Assert.NotNull(obtenido); // no se borra: queda inactivo (para futuros "clientes eliminados")
        Assert.Equal(LogicaNegocio.Constantes.Estado.Inactivo, obtenido!.Estado);
    }

    [Fact]
    public async Task ObtenerActivos_ExcluyeInactivos()
    {
        var antes = (await _service.ObtenerActivosAsync()).Count;

        var inactivo = await _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Ana",
            PrimerApellido = "López",
            Correo = "ana@test.local",
            Telefono = "3033334444",
            Estado = LogicaNegocio.Constantes.Estado.Activo
        });
        await _service.InactivarAsync(inactivo.Id, _db.UsuarioId, "Prueba");

        var activos = await _service.ObtenerActivosAsync();
        Assert.Equal(antes, activos.Count);
        Assert.All(activos, c => Assert.Equal("activo", c.Estado));
    }

    [Fact]
    public async Task Buscar_EncuentraPorNombreYCorreo()
    {
        await _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Carolina",
            PrimerApellido = "Sánchez",
            Correo = "carolina@empresa.co",
            Telefono = "3044445555",
            Estado = "activo"
        });

        Assert.NotEmpty(await _service.BuscarAsync("Carolina"));
        Assert.NotEmpty(await _service.BuscarAsync("carolina@empresa"));
        Assert.NotEmpty(await _service.BuscarAsync("Sánchez"));
        Assert.Empty(await _service.BuscarAsync("zzz-inexistente"));
    }

    [Fact]
    public async Task ActualizarCliente_PreservaIdentificacionYFechaAfiliacion()
    {
        var creado = await _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Luisa",
            SegundoNombre = "María",
            PrimerApellido = "Rojas",
            SegundoApellido = "Díaz",
            TipoIdentificacion = "RUI",
            NumeroIdentificacion = "1234567890",
            IdentificacionFiscal = "900123456-7",
            Correo = "luisa@test.local",
            Telefono = "3055556666",
            Estado = "activo"
        });
        var fechaAfiliacion = creado.FechaAfiliacion;

        var editado = await _service.ObtenerPorIdAsync(creado.Id);
        Assert.NotNull(editado);
        editado!.PrimerNombre = "Luisa Fernanda";
        // Simula un formulario que no reenvía la fecha histórica
        editado.FechaAfiliacion = DateTime.MinValue;

        await _service.ActualizarAsync(editado);

        var despues = await _service.ObtenerPorIdAsync(creado.Id);
        Assert.NotNull(despues);
        Assert.Equal("Luisa Fernanda", despues!.PrimerNombre);
        Assert.Equal("María", despues.SegundoNombre);
        Assert.Equal("Díaz", despues.SegundoApellido);
        Assert.Equal("RUI", despues.TipoIdentificacion);
        Assert.Equal("1234567890", despues.NumeroIdentificacion);
        Assert.Equal("900123456-7", despues.IdentificacionFiscal);
        Assert.Equal(fechaAfiliacion, despues.FechaAfiliacion);
    }

    [Fact]
    public async Task CrearCliente_CorreoDuplicado_LanzaMensajeClaro()
    {
        await _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Correo",
            PrimerApellido = "Repetido",
            Correo = "repetido@test.local",
            Telefono = "3066667777",
            Estado = "activo"
        });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Otro",
            PrimerApellido = "Cliente",
            Correo = "REPETIDO@test.local",
            Telefono = "3077778888",
            Estado = "activo"
        }));

        Assert.Equal("Este cliente ya existe: el correo ya está registrado.", error.Message);
    }

    [Fact]
    public async Task CrearCliente_TelefonoDuplicadoConFormatoDistinto_LanzaMensajeClaro()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearAsync(new Cliente
        {
            TipoCliente = "individual",
            PrimerNombre = "Duplicado",
            PrimerApellido = "Prueba",
            Correo = "duplicado@test.local",
            Telefono = "+57 300 765 4321"
        }));

        Assert.Equal("Este cliente ya existe: el número de celular ya está registrado.", error.Message);
    }
}
