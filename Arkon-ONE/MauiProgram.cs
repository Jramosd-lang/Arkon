using AccesoDatos.Contexto;
using LogicaNegocio.Interfaces;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            // Base de datos SQLite
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "arkon_one.db");
            builder.Services.AddDbContext<SistemaGestionContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"),
                ServiceLifetime.Transient);

            // Servicios de negocio
            builder.Services.AddTransient<IProductoService, ProductoService>();
            builder.Services.AddTransient<IClienteService, ClienteService>();
            builder.Services.AddTransient<IUsuarioService, UsuarioService>();
            builder.Services.AddTransient<IOrdenTrabajoService, OrdenTrabajoService>();
            builder.Services.AddTransient<IInventarioService, InventarioService>();
            builder.Services.AddTransient<ICajaService, CajaService>();
            builder.Services.AddTransient<IDashboardService, DashboardService>();
            builder.Services.AddTransient<ICategoriaService, CategoriaService>();
            builder.Services.AddSingleton<GlobalState>();

            var app = builder.Build();

            // Crear/migrar la base de datos al iniciar
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SistemaGestionContext>();
                db.Database.EnsureCreated();
            }

            return app;
        }
    }
}