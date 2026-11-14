namespace Arkon_ONE.Services
{
    /// Confirmación modal centralizada: await Confirmacion.Confirmar(...) desde cualquier página.
    public class ServicioConfirmacion
    {
        private TaskCompletionSource<bool>? _tcs;

        public string Titulo { get; private set; } = "";
        public string Mensaje { get; private set; } = "";
        public string TextoConfirmar { get; private set; } = "Confirmar";
        public string TextoCancelar { get; private set; } = "Cancelar";
        public bool Visible { get; private set; }

        public event Action? OnSolicitud;

        public Task<bool> Confirmar(string titulo, string? mensaje = null, string textoConfirmar = "Confirmar", string textoCancelar = "Cancelar")
        {
            _tcs?.TrySetResult(false);
            Titulo = titulo;
            Mensaje = mensaje ?? "";
            TextoConfirmar = textoConfirmar;
            TextoCancelar = textoCancelar;
            Visible = true;
            _tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            OnSolicitud?.Invoke();
            return _tcs.Task;
        }

        public void Responder(bool confirmado)
        {
            Visible = false;
            _tcs?.TrySetResult(confirmado);
            _tcs = null;
            OnSolicitud?.Invoke();
        }
    }
}
