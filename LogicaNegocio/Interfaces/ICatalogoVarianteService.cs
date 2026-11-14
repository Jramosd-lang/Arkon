using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface ICatalogoVarianteService
    {
        Task<List<CatalogoTalla>> ObtenerTallasAsync();
        Task<List<CatalogoColor>> ObtenerColoresAsync();
        Task<CatalogoTalla> CrearTallaAsync(string nombre);
        Task<CatalogoColor> CrearColorAsync(string nombre);
        Task EliminarTallaAsync(int id);
        Task EliminarColorAsync(int id);
    }
}
