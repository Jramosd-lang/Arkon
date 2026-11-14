namespace Arkon_ONE.Services
{
    public enum TipoNotificacion { Info, Exito, Advertencia, Error }

    public record NotificacionApp(
        string Mensaje,
        TipoNotificacion Tipo = TipoNotificacion.Error,
        int DuracionMs = 5000);

    public class ServicioNotificacion
    {
        public event Action? OnCambio;

        private readonly Queue<NotificacionApp> _cola = new();

        public NotificacionApp? Actual => _cola.TryPeek(out var n) ? n : null;
        public bool HayNotificacion => _cola.Count > 0;

        public void Mostrar(string mensaje, TipoNotificacion tipo = TipoNotificacion.Error, int duracionMs = 5000)
        {
            _cola.Enqueue(new NotificacionApp(mensaje, tipo, duracionMs));
            OnCambio?.Invoke();
        }

        public void MostrarExito(string mensaje) => Mostrar(mensaje, TipoNotificacion.Exito, 3000);
        public void MostrarError(string mensaje) => Mostrar(mensaje, TipoNotificacion.Error, 6000);
        public void MostrarAdvertencia(string mensaje) => Mostrar(mensaje, TipoNotificacion.Advertencia, 5000);
        public void MostrarInfo(string mensaje) => Mostrar(mensaje, TipoNotificacion.Info, 4000);

        public void Cerrar()
        {
            if (_cola.Count > 0) _cola.Dequeue();
            OnCambio?.Invoke();
        }
    }
}
