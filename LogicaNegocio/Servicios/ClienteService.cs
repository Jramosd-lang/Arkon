using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class ClienteService : IClienteService
    {
        private readonly SistemaGestionContext _context;

        public ClienteService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<Cliente>> ObtenerTodosAsync()
        {
            return await _context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.PrimerApellido)
                .ThenBy(c => c.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Cliente?> ObtenerPorIdAsync(int id)
        {
            return await _context.Clientes
                .AsNoTracking()
                .Include(c => c.OrdenesTrabajo)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<Cliente>> BuscarAsync(string termino)
        {
            termino = termino.ToLower();
            return await _context.Clientes
                .AsNoTracking()
                .Where(c => c.PrimerNombre.ToLower().Contains(termino)
                         || c.PrimerApellido.ToLower().Contains(termino)
                         || c.Correo.ToLower().Contains(termino)
                         || c.Telefono.Contains(termino)
                         || (c.NombreComercial != null && c.NombreComercial.ToLower().Contains(termino)))
                .OrderBy(c => c.PrimerApellido)
                .ToListAsync();
        }

        public async Task<List<Cliente>> ObtenerActivosAsync()
        {
            return await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Estado == Estado.Activo)
                .OrderBy(c => c.PrimerApellido)
                .ThenBy(c => c.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Cliente> CrearAsync(Cliente cliente)
        {
            cliente.FechaAfiliacion = DateTime.UtcNow;
            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();
            return cliente;
        }

        public async Task<Cliente> ActualizarAsync(Cliente cliente)
        {
            var tracked = _context.ChangeTracker.Entries<Cliente>()
                .FirstOrDefault(e => e.Entity.Id == cliente.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            _context.Clientes.Update(cliente);
            await _context.SaveChangesAsync();
            return cliente;
        }

        public async Task EliminarAsync(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente is null) return;
            cliente.Estado = Estado.Inactivo;
            await _context.SaveChangesAsync();
        }
    }
}
