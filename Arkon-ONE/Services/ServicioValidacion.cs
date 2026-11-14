namespace Arkon_ONE.Services
{
    public record ErrorValidacion(string Mensaje, string? ElementoId = null, string? NombreCampo = null);

    public class ServicioValidacion
    {
        public event Action? OnCambio;

        public bool EstaVisible { get; private set; }
        public IReadOnlyList<ErrorValidacion> Errores { get; private set; } = Array.Empty<ErrorValidacion>();

        private TaskCompletionSource? _tcs;

        public Task MostrarAsync(IEnumerable<ErrorValidacion> errores)
        {
            var lista = errores.ToList();
            if (lista.Count == 0) return Task.CompletedTask;

            Errores = lista;
            EstaVisible = true;
            _tcs = new TaskCompletionSource();
            OnCambio?.Invoke();
            return _tcs.Task;
        }

        public Task MostrarAsync(string mensaje, string? elementoId = null, string? nombreCampo = null)
            => MostrarAsync(new[] { new ErrorValidacion(mensaje, elementoId, nombreCampo) });

        public void Cerrar()
        {
            EstaVisible = false;
            var tcs = _tcs;
            _tcs = null;
            OnCambio?.Invoke();
            tcs?.TrySetResult();
        }
    }
}
