using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface ICategoriaService
    {
        Task<List<CategoriaProducto>> ObtenerTodasAsync();
        Task<CategoriaProducto> CrearAsync(CategoriaProducto categoria);
        Task EliminarAsync(int id);
    }
}
