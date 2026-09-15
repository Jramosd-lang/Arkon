using AccesoDatos.Contexto;
using Arkon_ONE.Services;
using LogicaNegocio.Interfaces;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.Extensions.Logging;
#if WINDOWS
using Microsoft.UI.Windowing;
using WinRT.Interop;
#endif

namespace Arkon_ONE
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

#if WINDOWS
            builder.ConfigureLifecycleEvents(events =>
            {
                events.AddWindows(windows =>
                {
                    windows.OnWindowCreated(window =>
                    {
                        var hWnd = WindowNative.GetWindowHandle(window);
                        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
                        var appWindow = AppWindow.GetFromWindowId(windowId);

                        if (appWindow?.Presenter is OverlappedPresenter presenter)
                            presenter.Maximize();
                    });
                });
            });
#endif

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            // Base de datos SQLite
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "arkon_one.db");
            builder.Services.AddDbContextFactory<SistemaGestionContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"));

            // Servicios de negocio
            builder.Services.AddTransient<IProductoService, ProductoService>();
            builder.Services.AddTransient<IClienteService, ClienteService>();
            builder.Services.AddTransient<IUsuarioService, UsuarioService>();
            builder.Services.AddTransient<IOrdenTrabajoService, OrdenTrabajoService>();
            builder.Services.AddTransient<IInventarioService, InventarioService>();
            builder.Services.AddTransient<ICajaService, CajaService>();
            builder.Services.AddTransient<IDashboardService, DashboardService>();
            builder.Services.AddTransient<ICategoriaService, CategoriaService>();
            builder.Services.AddTransient<IEmpresaService, EmpresaService>();
            builder.Services.AddTransient<IFirebaseService, FirebaseService>();
            builder.Services.AddTransient<IAutorizacionService, AutorizacionService>();
            builder.Services.AddTransient<ICatalogoVarianteService, CatalogoVarianteService>();
            builder.Services.AddTransient<IOrdenCompraService, OrdenCompraService>();
            builder.Services.AddSingleton<GlobalState>();
            builder.Services.AddSingleton<ServicioValidacion>();
            builder.Services.AddSingleton<ServicioNotificacion>();
            builder.Services.AddSingleton<ServicioConfirmacion>();
            builder.Services.AddSingleton<CacheImagenes>();
            builder.Services.AddTransient<PdfService>();

            var app = builder.Build();

            // Migrar la base de datos al iniciar
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SistemaGestionContext>();

                // Bootstrap del historial para DBs legacy creadas con EnsureCreated():
                // tienen tablas pero no __EFMigrationsHistory. Solo en ese caso se
                // registra Initial como ya aplicada; en una DB fresca Migrate() la
                // ejecuta de verdad.
                if (db.Database.CanConnect())
                {
                    db.Database.ExecuteSqlRaw(
                        "CREATE TABLE IF NOT EXISTS \"__EFMigrationsHistory\" " +
                        "(\"MigrationId\" TEXT NOT NULL CONSTRAINT \"PK___EFMigrationsHistory\" PRIMARY KEY, " +
                        "\"ProductVersion\" TEXT NOT NULL)");

                    var connection = db.Database.GetDbConnection();
                    connection.Open();
                    try
                    {
                        using (var cmd = connection.CreateCommand())
                        {
                            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' " +
                                              "AND name NOT LIKE 'sqlite_%' AND name <> '__EFMigrationsHistory'";
                            var tablas = Convert.ToInt32(cmd.ExecuteScalar());

                            if (tablas > 0)
                            {
                                db.Database.ExecuteSqlRaw(
                                    "INSERT OR IGNORE INTO \"__EFMigrationsHistory\" VALUES " +
                                    "('20260417170430_Initial', '8.0.25')");
                            }
                        }
                    }
                    finally
                    {
                        connection.Close();
                    }
                }

                try
                {
                    db.Database.Migrate();
                }
                catch (Exception ex)
                {
                    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("MauiProgram");
                    logger.LogError(ex, "Fallo aplicando migraciones de base de datos");
                    throw;
                }
            }

            return app;
        }
    }
}
