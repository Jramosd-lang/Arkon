using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Arkon.Tests;

/// <summary>
/// Base de datos SQLite en memoria compartida por cada clase de pruebas:
/// esquema creado con EnsureCreated (incluye seeds de roles/permisos/catálogos)
/// y datos mínimos (sede, usuario admin, cliente, producto+variante+stock).
/// </summary>
public sealed class TestDb : IAsyncDisposable
{
    public TestFactory Factory { get; }
    private readonly SqliteConnection _conn;

    public int UsuarioId { get; private set; }
    public int UbicacionId { get; private set; }
    public int ClienteId { get; private set; }
    public int ProductoId { get; private set; }
    public int VarianteId { get; private set; }
    public int ExistenciaId { get; private set; }

    private TestDb(TestFactory factory, SqliteConnection conn)
    {
        Factory = factory;
        _conn = conn;
    }

    public static async Task<TestDb> CrearAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        var options = new DbContextOptionsBuilder<SistemaGestionContext>()
            .UseSqlite(conn)
            .Options;

        var db = new TestDb(new TestFactory(options), conn);

        await using (var ctx = await db.Factory.CreateDbContextAsync())
        {
            // Migraciones reales: valida que la app pueda actualizar una BD existente
            // y que el modelo/snapshot estén sincronizados (EnsureCreated no lo detecta).
            await ctx.Database.MigrateAsync();

            // Sede (ZonaHoraria → Pais → Departamento → Ciudad → Direccion → Ubicacion)
            var zona = new ZonaHoraria { NombreIana = "America/Bogota" };
            ctx.ZonasHorarias.Add(zona);
            await ctx.SaveChangesAsync();

            var pais = new Pais { Nombre = "Colombia" };
            ctx.Paises.Add(pais);
            await ctx.SaveChangesAsync();

            var dep = new Departamento { Nombre = "Cundinamarca", PaisId = pais.Id };
            ctx.Departamentos.Add(dep);
            await ctx.SaveChangesAsync();

            var ciu = new Ciudad { Nombre = "Bogotá", DepartamentoId = dep.Id, ZonaHorariaId = zona.Id };
            ctx.Ciudades.Add(ciu);
            await ctx.SaveChangesAsync();

            var dir = new Direccion { Linea1 = "Cra 1 #1-01", CiudadId = ciu.Id };
            ctx.Direcciones.Add(dir);
            await ctx.SaveChangesAsync();

            var ubi = new Ubicacion
            {
                Nombre = "Sede Principal",
                TipoUbicacion = "sede",
                Estado = Estado.Activo,
                EsPrincipal = true,
                DireccionId = dir.Id
            };
            ctx.Ubicaciones.Add(ubi);
            await ctx.SaveChangesAsync();
            db.UbicacionId = ubi.Id;

            // Usuario admin (rol seed Id=1)
            var admin = new Usuario
            {
                PrimerNombre = "Admin",
                PrimerApellido = "Test",
                Correo = "admin@test.local",
                Telefono = "3001234567",
                ContrasenaHash = "hash",
                RolId = 1,
                Estado = Estado.Activo,
                FechaCreacion = DateTime.Now
            };
            ctx.Usuarios.Add(admin);
            await ctx.SaveChangesAsync();
            db.UsuarioId = admin.Id;

            // Cliente
            var cli = new Cliente
            {
                TipoCliente = TipoCliente.Individual,
                PrimerNombre = "Juan",
                PrimerApellido = "Pérez",
                Correo = "juan@test.local",
                Telefono = "3007654321",
                Estado = Estado.Activo,
                FechaAfiliacion = DateTime.Now
            };
            ctx.Clientes.Add(cli);
            await ctx.SaveChangesAsync();
            db.ClienteId = cli.Id;

            // Producto + variante + existencia con 10 unidades
            var cat = new CategoriaProducto { Nombre = "Test" };
            ctx.CategoriasProductos.Add(cat);
            await ctx.SaveChangesAsync();

            var prod = new Producto
            {
                Nombre = "Camiseta Test",
                UnidadMedida = "unidad",
                PrecioBase = 100m,
                CostoEstimado = 50m,
                RequiereInventario = true,
                Estado = Estado.Activo,
                FechaAdicion = DateTime.Now,
                CategoriaId = cat.Id,
                CodigoSku = "CAT-001"
            };
            ctx.Productos.Add(prod);
            await ctx.SaveChangesAsync();
            db.ProductoId = prod.Id;

            var variante = new VarianteProducto
            {
                ProductoId = prod.Id,
                Nombre = "Estándar",
                CodigoVariante = "STD",
                Estado = Estado.Activo
            };
            ctx.VariantesProductos.Add(variante);
            await ctx.SaveChangesAsync();
            db.VarianteId = variante.Id;

            var exi = new ExistenciaInventario
            {
                VarianteId = variante.Id,
                UbicacionId = ubi.Id,
                CantidadDisponible = 10,
                FechaActualizacion = DateTime.Now
            };
            ctx.ExistenciasInventario.Add(exi);
            await ctx.SaveChangesAsync();
            db.ExistenciaId = exi.Id;
        }

        return db;
    }

    public ValueTask DisposeAsync()
    {
        _conn.Dispose();
        return ValueTask.CompletedTask;
    }
}

/// <summary>Fábrica de contextos simple para pruebas.</summary>
public sealed class TestFactory : IDbContextFactory<SistemaGestionContext>
{
    private readonly DbContextOptions<SistemaGestionContext> _options;

    public TestFactory(DbContextOptions<SistemaGestionContext> options)
    {
        _options = options;
    }

    public SistemaGestionContext CreateDbContext()
        => new(_options);

    public Task<SistemaGestionContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<SistemaGestionContext>(new SistemaGestionContext(_options));
}
