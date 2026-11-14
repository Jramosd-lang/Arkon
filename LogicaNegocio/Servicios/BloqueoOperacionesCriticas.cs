namespace LogicaNegocio.Servicios;

/// <summary>
/// Serializa las escrituras que modifican existencias, pagos o consecutivos dentro
/// de la instancia de escritorio. SQLite no ofrece bloqueo optimista automático
/// para estas entidades, por lo que validar y descontar en operaciones separadas
/// podía permitir carreras entre dos clics rápidos.
/// </summary>
internal static class BloqueoOperacionesCriticas
{
    internal static readonly SemaphoreSlim Instancia = new(1, 1);
}
