using AccesoDatos.Contexto;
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

            // 🔥 Ruta simple (desarrollo)
            var dbPath = @"C:\proyectos\Arkon\sistema_gestion.db";

            builder.Services.AddDbContext<SistemaGestionContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"));


            return builder.Build();
        }
    }
}