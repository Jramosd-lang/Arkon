using AccesoDatos.Contexto;
using Arkon_ONE.Services;
using LogicaNegocio.Constantes;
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
        /// <summary>Handle de la ventana principal (necesario para los pickers de WinRT).</summary>
        public static IntPtr HwndVentana { get; private set; }

#if WINDOWS
        private static Mutex? _mutexInstancia;

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string texto, string titulo, uint tipo);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string? clase, string titulo);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private static void LiberarMutex()
        {
            try { _mutexInstancia?.ReleaseMutex(); } catch { }
            try { _mutexInstancia?.Dispose(); } catch { }
            _mutexInstancia = null;
        }
#endif

        public static MauiApp CreateMauiApp()
        {
#if WINDOWS
            // Instancia única: dos procesos escribiendo a la misma SQLite corromperían datos
            _mutexInstancia = new Mutex(initiallyOwned: true, @"Local\ArkonONE_UnicaInstancia", out var nuevaInstancia);
            if (!nuevaInstancia)
            {
                // Traer la ventana existente al frente (por si quedó oculta o minimizada)
                var hwndExistente = FindWindowW(null, "Arkon-ONE");
                if (hwndExistente != IntPtr.Zero)
                {
                    ShowWindow(hwndExistente, 9); // SW_RESTORE
                    SetForegroundWindow(hwndExistente);
                }
                else
                {
                    MessageBoxW(IntPtr.Zero,
                        "Arkon ONE ya se está ejecutando pero su ventana no aparece.\nCierre la instancia desde el Administrador de tareas y vuelva a intentarlo.",
                        "Arkon ONE", 0x30);
                }
                Environment.Exit(0);
            }
#endif

            try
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
                        HwndVentana = hWnd;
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
            builder.Services.AddTransient<ILogService, LogService>();
            builder.Services.AddTransient<IReporteService, ReporteService>();
            builder.Services.AddTransient<IGastoService, GastoService>();
            builder.Services.AddTransient<MantenimientoService>();
            builder.Services.AddSingleton<GlobalState>();
            builder.Services.AddSingleton<ServicioValidacion>();
            builder.Services.AddSingleton<ServicioNotificacion>();
            builder.Services.AddSingleton<ServicioConfirmacion>();
            builder.Services.AddSingleton<ServicioBorradorPedido>();
            builder.Services.AddSingleton<CacheImagenes>();
            builder.Services.AddSingleton<ServicioImagenes>();
            builder.Services.AddSingleton<IServicioArchivos, ServicioArchivos>();
            builder.Services.AddTransient<PdfService>();

            var app = builder.Build();
            ServiciosGlobales = app.Services;

            // Registro global de errores no manejados → {AppData}/logs/crash_*.log
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                CrashLogger.Registrar("AppDomain.UnhandledException",
                    e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString() ?? "desconocido"));
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                CrashLogger.Registrar("UnobservedTaskException", e.Exception);
                e.SetObserved(); // evita que una tarea fallida no observada mate el proceso
            };
#if WINDOWS
            Microsoft.UI.Xaml.Application.Current.UnhandledException += (_, e) =>
                CrashLogger.Registrar("WinUI.UnhandledException", e.Exception);
#endif

            // Las migraciones NO bloquean aquí: se ejecutan desde MainLayout al
            // iniciar, así la ventana aparece de inmediato y los fallos de arranque
            // muestran la pantalla de error/reintento en vez de colgar el proceso.
            ArranquePendiente = true;
            return app;
            }
            catch (Exception ex)
            {
                CrashLogger.Registrar("CreateMauiApp", ex);
                LiberarMutex();
                MessageBoxW(IntPtr.Zero, "Error fatal al iniciar la aplicación. Reinstale la aplicación. El detalle quedó en el log de la aplicación.", "Arkon ONE", 0x10);
                Environment.Exit(1);
                return null!; // inalcanzable: Exit cierra el proceso
            }
        }

        /// <summary>Error de migración pendiente (fuente de la pantalla de arranque en MainLayout).</summary>
        public static string? ErrorMigracion { get; private set; }

        /// <summary>True hasta que el arranque (migraciones + moneda + respaldo) se ejecute desde MainLayout.</summary>
        public static bool ArranquePendiente { get; private set; } = false;

        /// <summary>Servicios raíz para reintentos desde la UI.</summary>
        public static IServiceProvider? ServiciosGlobales { get; private set; }

        private static async Task EjecutarArranqueAsync(IServiceScope scope)
        {
            var app = scope.ServiceProvider;
            var db = app.GetRequiredService<SistemaGestionContext>();

            CrashLogger.Registrar("Arranque", new Exception("Paso 1: conectando a la base de datos"));
            try
            {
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

                    // WAL: tolerancia a escrituras concurrentes y menor riesgo de
                    // corrupción ante cierres forzados (persistente por archivo)
                    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
                }

                CrashLogger.Registrar("Arranque", new Exception("Paso 2: aplicando migraciones"));
                db.Database.Migrate();
                ErrorMigracion = null;
            }
            catch (Exception ex)
            {
                var logger = app.GetRequiredService<ILoggerFactory>().CreateLogger("MauiProgram");
                logger.LogError(ex, "Fallo aplicando migraciones de base de datos");
                CrashLogger.Registrar("Migraciones", ex);
                ErrorMigracion = "No se pudo actualizar la base de datos. La aplicación no puede continuar hasta resolverlo.";
                return; // no cargamos moneda ni hacemos respaldo si la BD está rota
            }

            CrashLogger.Registrar("Arranque", new Exception("Paso 3: respaldo automático"));
            // Respaldo automático rotativo: 1 copia por día, se conservan los últimos 30
            try
            {
                await RespaldarAutomaticoAsync(db);
            }
            catch (Exception ex)
            {
                CrashLogger.Registrar("RespaldoAutomatico", ex);
            }

            // Elimina imágenes abandonadas por formularios cancelados, como máximo
            // una vez al día; evita crecimiento de disco durante jornadas largas.
            try
            {
                await app.GetRequiredService<MantenimientoService>()
                    .LimpiarImagenesDiarioAsync(FileSystem.AppDataDirectory);
            }
            catch (Exception ex)
            {
                CrashLogger.Registrar("MantenimientoImagenes", ex);
            }

            CrashLogger.Registrar("Arranque", new Exception("Paso 4: configuración inicial"));
            // Cargar el símbolo de moneda desde ConfiguracionEmpresa (usado por Moneda.Monto en toda la UI)
            try
            {
                var empresa = await app.GetRequiredService<IEmpresaService>().ObtenerAsync();
                Moneda.SetSimbolo(empresa.SimboloMoneda);
            }
            catch (Exception ex)
            {
                var logger = app.GetRequiredService<ILoggerFactory>().CreateLogger("MauiProgram");
                logger.LogError(ex, "No se pudo cargar el símbolo de moneda; se usa '$' por defecto");
            }
            finally
            {
                ArranquePendiente = false;
            }
        }

        private static async Task RespaldarAutomaticoAsync(SistemaGestionContext db)
        {
            var connStr = db.Database.GetConnectionString() ?? "";
            var dbPath = connStr
                .Split(';')
                .Select(s => s.Trim())
                .FirstOrDefault(s => s.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
                ?.Substring("Data Source=".Length)
                .Trim();

            if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath)) return;

            // Checkpoint del WAL para que el .db copiado esté completo
            await db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL);");

            var dir = Path.Combine(Path.GetDirectoryName(dbPath)!, "backups_auto");
            Directory.CreateDirectory(dir);
            var destino = Path.Combine(dir, $"arkon_auto_{DateTime.Now:yyyyMMdd}.db");
            if (!File.Exists(destino))
            {
                File.Copy(dbPath, destino, overwrite: false);
                var verificacion = await VerificadorRespaldoSqlite.VerificarAsync(destino);
                if (!verificacion.EsValido)
                {
                    File.Delete(destino);
                    throw new InvalidOperationException($"El respaldo automático no superó la verificación: {verificacion.Mensaje}");
                }
            }

            // Rotación: conservar los últimos 30 respaldos diarios.
            var antiguos = Directory.GetFiles(dir, "arkon_auto_*.db")
                .OrderByDescending(f => f)
                .Skip(30);
            foreach (var viejo in antiguos)
            {
                try { File.Delete(viejo); } catch { /* en uso: se limpiará otro día */ }
            }
        }

        /// <summary>Reintenta el arranque (migraciones) desde la pantalla de error.</summary>
        public static async Task<bool> ReintentarArranqueAsync()
        {
            if (ServiciosGlobales is null) return false;
            using var scope = ServiciosGlobales.CreateScope();
            await EjecutarArranqueAsync(scope);
            return ErrorMigracion is null;
        }
    }
}
