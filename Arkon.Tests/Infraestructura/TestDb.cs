using System.Data.Common;
using AccesoDatos.Contexto;
using LogicaNegocio.Servicios;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arkon.Tests.Infraestructura
{
    /// <summary>
    /// Base de datos SQLite en memoria aislada por prueba: la conexión se abre en el
    /// constructor y se mantiene abierta mientras exista la instancia (xUnit crea una
    /// instancia por método de prueba). El esquema (con seed HasData: roles 1-4,
    /// permisos, catálogos) se genera con EnsureCreated, sin migraciones.
    /// </summary>
    public sealed class TestDb : IDisposable
    {
        public SqliteConnection Conexion { get; }
        public ServiceProvider Proveedor { get; }

        public TestDb()
        {
            Conexion = new SqliteConnection("DataSource=:memory:");
            Conexion.Open();

            var servicios = new ServiceCollection();
            servicios.AddDbContextFactory<SistemaGestionContext>(opciones => opciones.UseSqlite(Conexion));
            servicios.AddTransient<OrdenTrabajoService>();
            servicios.AddTransient<CajaService>();
            servicios.AddTransient<UsuarioService>();
            servicios.AddTransient<ProductoService>();
            servicios.AddTransient<InventarioService>();
            Proveedor = servicios.BuildServiceProvider();

            using var db = CrearContexto();
            db.Database.EnsureCreated();
        }

        /// <summary>Contexto nuevo por llamada (siempre vía factory, nunca el contexto scoped del root).</summary>
        public SistemaGestionContext CrearContexto()
        {
            var factory = Proveedor.GetRequiredService<IDbContextFactory<SistemaGestionContext>>();
            return factory.CreateDbContext();
        }

        public T Servicio<T>() where T : notnull => Proveedor.GetRequiredService<T>();

        public void Dispose()
        {
            Proveedor.Dispose();
            Conexion.Dispose();
        }
    }

    public abstract class TestBase : IDisposable
    {
        protected TestBase() => Db = new TestDb();

        protected TestDb Db { get; }

        public void Dispose() => Db.Dispose();
    }
}
