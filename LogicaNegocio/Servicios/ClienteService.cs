using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class ClienteService : IClienteService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public ClienteService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<Cliente>> ObtenerTodosAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.PrimerApellido)
                .ThenBy(c => c.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Cliente?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Clientes
                .AsNoTracking()
                .Include(c => c.OrdenesTrabajo)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<Cliente>> BuscarAsync(string termino)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            termino = termino.ToLower();
            return await context.Clientes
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Clientes
                .AsNoTracking()
                .Where(c => c.Estado == Estado.Activo)
                .OrderBy(c => c.PrimerApellido)
                .ThenBy(c => c.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Cliente> CrearAsync(Cliente cliente)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            cliente.FechaAfiliacion = DateTime.Now;
            context.Clientes.Add(cliente);
            await context.SaveChangesAsync();
            return cliente;
        }

        public async Task<Cliente> ActualizarAsync(Cliente cliente)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var tracked = context.ChangeTracker.Entries<Cliente>()
                .FirstOrDefault(e => e.Entity.Id == cliente.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            context.Clientes.Update(cliente);
            await context.SaveChangesAsync();
            return cliente;
        }

        public async Task EliminarAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var cliente = await context.Clientes.FindAsync(id);
            if (cliente is null) return;
            cliente.Estado = Estado.Inactivo;
            await context.SaveChangesAsync();
        }
    }
}
