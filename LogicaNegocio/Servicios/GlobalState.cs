using Entidades;

namespace LogicaNegocio.Servicios
{
    public class GlobalState
    {
        public Usuario? UsuarioActual { get; private set; }

        // RolId 1 = Administrador (seed fijo)
        public bool EsAdmin    => UsuarioActual?.RolId == 1;
        public bool EsGerente  => UsuarioActual?.RolId == 4;
        public bool EsAdminOGerente => EsAdmin || EsGerente;
        public string NombreRol => UsuarioActual?.Rol?.Nombre ?? "";

        public event Action? OnChange;

        public void SetUsuario(Usuario? usuario)
        {
            UsuarioActual = usuario;
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
