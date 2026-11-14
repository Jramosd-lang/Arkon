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

        public bool PuedeVer(string seccion) => TienePermiso(seccion, p => p.PuedeVer);
        public bool PuedeCrear(string seccion) => TienePermiso(seccion, p => p.PuedeCrear);
        public bool PuedeEditar(string seccion) => TienePermiso(seccion, p => p.PuedeEditar);
        public bool PuedeEliminar(string seccion) => TienePermiso(seccion, p => p.PuedeEliminar);

        public event Action? OnChange;

        public void SetUsuario(Usuario? usuario)
        {
            UsuarioActual = usuario;
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();

        private bool TienePermiso(string seccion, Func<PermisoRol, bool> selector)
        {
            var permisos = UsuarioActual?.Rol?.Permisos;
            return permisos?.Any(p => string.Equals(p.Seccion, seccion, StringComparison.OrdinalIgnoreCase)
                                   && selector(p)) == true;
        }
    }
}
