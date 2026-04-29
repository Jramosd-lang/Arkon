using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IOrdenCompraService
    {
        Task<List<OrdenCompra>> ObtenerTodasAsync();
        Task<OrdenCompra?> ObtenerPorIdAsync(int id);
        Task<OrdenCompra> CrearAsync(OrdenCompra orden);
        Task<OrdenCompra> ActualizarAsync(OrdenCompra orden);
        Task CambiarEstadoAsync(int id, string estado);
        Task<List<Proveedor>> ObtenerProveedoresAsync();
        Task<Proveedor> CrearProveedorAsync(Proveedor proveedor);
    }
}
