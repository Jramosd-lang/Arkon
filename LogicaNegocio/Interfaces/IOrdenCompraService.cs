using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IOrdenCompraService
    {
        Task<List<OrdenCompra>> ObtenerTodasAsync();
        Task<(List<OrdenCompra> Items, int Total)> ObtenerPaginaAsync(string? estado, string? termino, int pagina, int tamanoPagina);
        Task<OrdenCompra?> ObtenerPorIdAsync(int id);
        Task<OrdenCompra> CrearAsync(OrdenCompra orden);
        Task<OrdenCompra> ActualizarAsync(OrdenCompra orden);
        Task<OrdenCompra> RegistrarRecepcionAsync(int ordenId, IEnumerable<(int ItemId, int Cantidad)> recepciones, int usuarioId, string? observaciones = null);
        Task CambiarEstadoAsync(int id, string estado);
        Task<List<Proveedor>> ObtenerProveedoresAsync();
        Task<List<ProveedorProducto>> ObtenerTodosProductosProveedoresAsync();
        Task<List<ProveedorProducto>> ObtenerProductosProveedorAsync(int proveedorId);
        /// <summary>Crea o actualiza un proveedor junto con su catálogo de productos (mínimo 1). Transaccional.</summary>
        Task<Proveedor> GuardarProveedorAsync(Proveedor proveedor, IReadOnlyCollection<ProveedorProducto> productos);
        Task DesactivarProveedorAsync(int id, bool activar);
    }
}
