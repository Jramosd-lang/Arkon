using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IUsuarioService
    {
        Task<List<Usuario>> ObtenerTodosAsync();
        Task<Usuario?> ObtenerPorIdAsync(int id);
        Task<Usuario?> AutenticarAsync(string correo, string contrasena);
        Task<Usuario> CrearAsync(Usuario usuario, string contrasena);
        Task<Usuario> ActualizarAsync(Usuario usuario);
        Task CambiarContrasenaAsync(int id, string nuevaContrasena);
        Task EliminarAsync(int id);
    }
}
