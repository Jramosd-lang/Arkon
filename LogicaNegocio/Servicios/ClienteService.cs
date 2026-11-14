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

        public async Task<(List<Cliente> Items, int Total)> ObtenerPaginaAsync(
            string? estado, string? termino, int pagina, int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
            await using var context = await _contextFactory.CreateDbContextAsync();
            var query = context.Clientes.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(c => c.Estado == estado);
            if (!string.IsNullOrWhiteSpace(termino))
            {
                var patron = $"%{termino.Trim()}%";
                query = query.Where(c => EF.Functions.Like(c.PrimerNombre, patron)
                    || EF.Functions.Like(c.PrimerApellido, patron)
                    || EF.Functions.Like(c.Correo, patron)
                    || EF.Functions.Like(c.Telefono, patron)
                    || (c.NombreComercial != null && EF.Functions.Like(c.NombreComercial, patron)));
            }

            var total = await query.CountAsync();
            var items = await query.OrderBy(c => c.PrimerApellido).ThenBy(c => c.PrimerNombre)
                .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync();
            return (items, total);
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
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            cliente.Telefono = NormalizarTelefono(cliente.Telefono);
            cliente.Correo = (cliente.Correo ?? string.Empty).Trim();
            await ValidarTelefonoUnicoAsync(context, cliente.Telefono, null);
            await ValidarCorreoUnicoAsync(context, cliente.Correo, null);
            cliente.FechaAfiliacion = DateTime.Now;
            cliente.FechaUltimaOperacion = cliente.FechaAfiliacion;
            cliente.Estado = Estado.Activo;
            cliente.EstadoTratamiento = "activo";
            context.Clientes.Add(cliente);
            await context.SaveChangesAsync();
            return cliente;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        public async Task<Cliente> ActualizarAsync(Cliente cliente)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            cliente.Telefono = NormalizarTelefono(cliente.Telefono);
            await ValidarTelefonoUnicoAsync(context, cliente.Telefono, cliente.Id);
            await ValidarCorreoUnicoAsync(context, cliente.Correo, cliente.Id);

            var existente = await context.Clientes.FirstOrDefaultAsync(c => c.Id == cliente.Id);
            if (existente is null)
                throw new InvalidOperationException("El cliente que intentas actualizar no existe.");

            // Copia campo por campo. Nunca se pisa la fecha de afiliación (dato histórico)
            // y se evita que un objeto parcial borre datos que la UI no expone.
            existente.TipoCliente = cliente.TipoCliente;
            existente.PrimerNombre = cliente.PrimerNombre;
            existente.SegundoNombre = cliente.SegundoNombre;
            existente.PrimerApellido = cliente.PrimerApellido;
            existente.SegundoApellido = cliente.SegundoApellido;
            existente.CostoUnitario = cliente.CostoUnitario;
            existente.TipoReferencia = cliente.TipoReferencia;
            existente.Notas = cliente.Notas;
            existente.NombreComercial = cliente.NombreComercial;
            existente.IdentificacionFiscal = cliente.IdentificacionFiscal;
            existente.TipoIdentificacion = cliente.TipoIdentificacion;
            existente.NumeroIdentificacion = cliente.NumeroIdentificacion;
            existente.Correo = cliente.Correo;
            existente.Telefono = cliente.Telefono;
            existente.NotasInternas = cliente.NotasInternas;
            existente.DescuentoPorcentaje = cliente.DescuentoPorcentaje;
            existente.Estado = cliente.Estado;
            existente.FechaInactivacion = cliente.FechaInactivacion;
            existente.MotivoInactivacion = cliente.MotivoInactivacion;
            existente.InactivadoPorUsuarioId = cliente.InactivadoPorUsuarioId;
            existente.FechaUltimaOperacion = cliente.FechaUltimaOperacion;
            existente.FechaRevisionRetencion = cliente.FechaRevisionRetencion;
            existente.EstadoTratamiento = cliente.EstadoTratamiento;
            existente.FechaAutorizacionDatos = cliente.FechaAutorizacionDatos;
            existente.BloqueadoComercial = cliente.BloqueadoComercial;
            existente.FechaSolicitudSupresion = cliente.FechaSolicitudSupresion;

            await context.SaveChangesAsync();
            return existente;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        /// <summary>Convierte formatos colombianos equivalentes a los diez dígitos del celular.</summary>
        private static string NormalizarTelefono(string? telefono)
        {
            var digitos = new string((telefono ?? string.Empty).Where(char.IsDigit).ToArray());
            return digitos.Length == 12 && digitos.StartsWith("57", StringComparison.Ordinal)
                ? digitos[2..]
                : digitos;
        }

        /// <summary>
        /// La comparación se hace normalizada para bloquear duplicados aunque un
        /// registro histórico tenga espacios, guiones o el prefijo +57.
        /// </summary>
        private static async Task ValidarTelefonoUnicoAsync(
            SistemaGestionContext context, string telefonoNormalizado, int? clienteIdExcluido)
        {
            if (string.IsNullOrWhiteSpace(telefonoNormalizado))
                throw new InvalidOperationException("El teléfono es obligatorio.");

            var telefonos = await context.Clientes
                .AsNoTracking()
                .Where(c => !clienteIdExcluido.HasValue || c.Id != clienteIdExcluido.Value)
                .Select(c => c.Telefono)
                .ToListAsync();

            if (telefonos.Any(t => NormalizarTelefono(t) == telefonoNormalizado))
                throw new InvalidOperationException("Este cliente ya existe: el número de celular ya está registrado.");
        }

        /// <summary>
        /// El correo es opcional en el cliente rápido (se guarda vacío); cuando
        /// viene informado se compara sin distinguir mayúsculas/minúsculas.
        /// </summary>
        private static async Task ValidarCorreoUnicoAsync(
            SistemaGestionContext context, string? correo, int? clienteIdExcluido)
        {
            var normalizado = (correo ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(normalizado)) return;

            var existe = await context.Clientes
                .AsNoTracking()
                .Where(c => !clienteIdExcluido.HasValue || c.Id != clienteIdExcluido.Value)
                .AnyAsync(c => c.Correo.ToLower() == normalizado);

            if (existe)
                throw new InvalidOperationException("Este cliente ya existe: el correo ya está registrado.");
        }

        public async Task EliminarAsync(int id)
        {
            await InactivarAsync(id, null, "Inactivación solicitada desde el sistema.");
        }

        public async Task InactivarAsync(int id, int? usuarioId, string? motivo = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var cliente = await context.Clientes.FindAsync(id);
            if (cliente is null) return;
            var ahora = DateTime.Now;
            cliente.Estado = Estado.Inactivo;
            cliente.EstadoTratamiento = "inactivo";
            cliente.BloqueadoComercial = true;
            cliente.FechaInactivacion = ahora;
            cliente.InactivadoPorUsuarioId = usuarioId;
            cliente.MotivoInactivacion = string.IsNullOrWhiteSpace(motivo) ? "Inactivación administrativa." : motivo.Trim();
            // Regla configurable posteriormente: 10 años desde la última operación.
            cliente.FechaRevisionRetencion = (cliente.FechaUltimaOperacion ?? ahora).AddYears(10);
            await context.SaveChangesAsync();
        }

        public async Task ReactivarAsync(int id, int? usuarioId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var cliente = await context.Clientes.FindAsync(id);
            if (cliente is null) return;
            cliente.Estado = Estado.Activo;
            cliente.EstadoTratamiento = "activo";
            cliente.BloqueadoComercial = false;
            cliente.FechaInactivacion = null;
            cliente.MotivoInactivacion = null;
            cliente.InactivadoPorUsuarioId = null;
            cliente.FechaRevisionRetencion = null;
            await context.SaveChangesAsync();
        }
    }
}
