using AccesoDatos.Contexto;

namespace Arkon_ONE
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();

            Services = serviceProvider;

            // 🔥 Crear la base de datos
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SistemaGestionContext>();

            db.Database.EnsureCreated();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new MainPage()) { Title = "Arkon-ONE" };
        }
    }
}