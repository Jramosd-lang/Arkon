using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;

namespace Arkon.Tests.Infraestructura
{
    /// <summary>
    /// Filas de apoyo para las pruebas. La cadena de FKs obligatoria es:
    /// Pais → Departamento (+ ZonaHoraria) → Ciudad → Direccion → Ubicacion y
    /// CategoriaProducto → Producto → VarianteProducto → ExistenciaInventario.
    /// Los usuarios requieren RolId (roles 1-4 vienen del seed HasData).
    /// </summary>
    public static class Fixtures
    {
        public static async Task<Usuario> CrearUsuarioAsync(
            this SistemaGestionContext db, string nombre = "Usuario")
        {
            var usuario = new Usuario
            {
                PrimerNombre = nombre,
                PrimerApellido = "De Prueba",
                Correo = $"{Guid.NewGuid():N}@prueba.local",
                Telefono = "3001112233",
                ContrasenaHash = "pbkdf2$100000$c2FsdA==$aGFzaA==",
                RolId = 1,
                Estado = Estado.Activo,
                FechaCreacion = DateTime.Now,
            };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            return usuario;
        }

        public static async Task<Ubicacion> CrearSedeAsync(
            this SistemaGestionContext db, string nombre)
        {
            var sede = new Ubicacion
            {
                Nombre = nombre,
                TipoUbicacion = "sede",
                Estado = Estado.Activo,
                Direccion = new Direccion
                {
                    Linea1 = "Calle 1 #2-3",
                    Ciudad = new Ciudad
                    {
                        Nombre = "Bogotá",
                        Departamento = new Departamento
                        {
                            Nombre = "Cundinamarca",
                            Pais = new Pais { Nombre = "Colombia" },
                        },
                        ZonaHoraria = new ZonaHoraria { NombreIana = "America/Bogota" },
                    },
                },
            };
            db.Ubicaciones.Add(sede);
            await db.SaveChangesAsync();
            return sede;
        }

        public static async Task<(Producto Producto, VarianteProducto Variante)> CrearProductoConVarianteAsync(
            this SistemaGestionContext db, string nombreProducto, string nombreVariante)
        {
            var producto = new Producto
            {
                Nombre = nombreProducto,
                CodigoSku = $"SKU-{Guid.NewGuid().ToString("N")[..8]}",
                UnidadMedida = "unidad",
                PrecioBase = 10000m,
                CostoEstimado = 5000m,
                RequiereInventario = true,
                Estado = Estado.Activo,
                FechaAdicion = DateTime.Now,
                Categoria = new CategoriaProducto { Nombre = "Ropa" },
            };
            var variante = new VarianteProducto
            {
                Nombre = nombreVariante,
                Estado = Estado.Activo,
                Producto = producto,
            };
            db.VariantesProductos.Add(variante);
            await db.SaveChangesAsync();
            return (producto, variante);
        }

        public static async Task<ExistenciaInventario> CrearExistenciaAsync(
            this SistemaGestionContext db, VarianteProducto variante, Ubicacion sede, int cantidad)
        {
            var existencia = new ExistenciaInventario
            {
                VarianteId = variante.Id,
                UbicacionId = sede.Id,
                CantidadDisponible = cantidad,
                FechaActualizacion = DateTime.Now,
            };
            db.ExistenciasInventario.Add(existencia);
            await db.SaveChangesAsync();
            return existencia;
        }

        /// <summary>Inserta una orden directamente (sin tocar stock), útil para pruebas de pagos y transiciones.</summary>
        public static async Task<OrdenTrabajo> CrearOrdenDirectaAsync(
            this SistemaGestionContext db, Usuario usuario, string tipoOrden, string estado, decimal total)
        {
            var orden = new OrdenTrabajo
            {
                Numero = $"OT-{Guid.NewGuid().ToString("N")[..17]}",
                Estado = estado,
                Prioridad = Prioridad.Normal,
                TipoOrden = tipoOrden,
                UsuarioId = usuario.Id,
                FechaCreacion = DateTime.Now,
                TotalMonto = total,
            };
            db.OrdenesTrabajo.Add(orden);
            await db.SaveChangesAsync();
            return orden;
        }
    }
}
