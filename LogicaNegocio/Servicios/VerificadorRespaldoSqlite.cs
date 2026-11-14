using Microsoft.Data.Sqlite;

namespace LogicaNegocio.Servicios;

public sealed record ResultadoVerificacionRespaldo(bool EsValido, string Mensaje);

/// <summary>Abre una copia temporal y comprueba que un respaldo SQLite sea legible e íntegro.</summary>
public static class VerificadorRespaldoSqlite
{
    public static async Task<ResultadoVerificacionRespaldo> VerificarAsync(string rutaRespaldo)
    {
        if (!File.Exists(rutaRespaldo)) return new(false, "El archivo de respaldo no existe.");

        var temporal = Path.Combine(Path.GetTempPath(), $"arkon_verificar_{Guid.NewGuid():N}.db");
        try
        {
            File.Copy(rutaRespaldo, temporal, overwrite: false);
            var cadena = new SqliteConnectionStringBuilder { DataSource = temporal, Mode = SqliteOpenMode.ReadOnly }.ToString();
            await using var conexion = new SqliteConnection(cadena);
            await conexion.OpenAsync();

            await using var comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA integrity_check;";
            var integridad = Convert.ToString(await comando.ExecuteScalarAsync());
            if (!string.Equals(integridad, "ok", StringComparison.OrdinalIgnoreCase))
                return new(false, "La verificación de integridad SQLite falló.");

            comando.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('clientes', 'productos', 'ordenes_trabajo');";
            var tablas = Convert.ToInt32(await comando.ExecuteScalarAsync());
            return tablas == 3
                ? new(true, "Respaldo verificado: SQLite íntegro y tablas principales disponibles.")
                : new(false, "El archivo es SQLite válido, pero no contiene las tablas principales de Arkon.");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return new(false, "No fue posible abrir y verificar el respaldo.");
        }
        finally
        {
            try { if (File.Exists(temporal)) File.Delete(temporal); } catch { /* temporal: se limpiará por el SO */ }
        }
    }
}
