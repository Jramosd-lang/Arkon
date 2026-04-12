using Entidades;

namespace LogicaNegocio.Servicios
{
    public class GlobalState
    {
        public Usuario? UsuarioActual { get; private set; }

        public event Action? OnChange;

        public void SetUsuario(Usuario? usuario)
        {
            UsuarioActual = usuario;
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
