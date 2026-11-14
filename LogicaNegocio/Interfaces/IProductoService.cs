using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IProductoService
    {
        Task<List<Producto>> ObtenerTodosAsync();
        Task<(List<Producto> Items, int Total)> ObtenerPaginaAsync(string? termino, int? categoriaId, int pagina, int tamanoPagina);
        Task<Producto?> ObtenerPorIdAsync(int id);
        Task<List<Producto>> BuscarAsync(string termino);
        Task<List<Producto>> ObtenerActivosAsync();
        Task<List<Producto>> ObtenerActivosConVariantesAsync();
        Task<Producto> CrearAsync(Producto producto);
        Task<Producto> CrearConVariantesAsync(Producto producto, List<string> tallas, List<string> colores);
        Task<Producto> ActualizarAsync(Producto producto);
        Task ActualizarImagenVarianteAsync(int varianteId, string? urlImagen);
        Task EliminarAsync(int id);
        Task AgregarVariantesAsync(int productoId, List<string> tallasNombres, List<string> coloresNombres);
        Task EliminarVarianteAsync(int varianteId);
    }
}
