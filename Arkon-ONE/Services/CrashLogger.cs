namespace Arkon_ONE.Services
{
    /// <summary>
    /// Registro persistente de errores no manejados en {AppData}/logs/crash_*.log.
    /// Permite diagnosticar cierres inesperados de la app revisando el log.
    /// </summary>
    public static class CrashLogger
    {
        private const long MaxBytesPorArchivo = 1_048_576; // 1 MB por día
        private const int DiasRetencion = 30;
        private static int _limpiezaRealizada;

        public static void Registrar(string origen, Exception? ex)
        {
            try
            {
                var dir = Path.Combine(FileSystem.AppDataDirectory, "logs");
                Directory.CreateDirectory(dir);
                var ruta = Path.Combine(dir, $"crash_{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(ruta,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ({origen})\r\n{ex}\r\n\r\n");

                if (new FileInfo(ruta).Length > MaxBytesPorArchivo)
                {
                    var contenido = File.ReadAllText(ruta);
                    var desde = Math.Max(0, contenido.Length - (int)(MaxBytesPorArchivo / 2));
                    File.WriteAllText(ruta, "[Registro recortado por tamaño]\r\n" + contenido[desde..]);
                }

                if (Interlocked.Exchange(ref _limpiezaRealizada, 1) == 0)
                {
                    var corte = DateTime.Now.AddDays(-DiasRetencion);
                    foreach (var archivo in Directory.EnumerateFiles(dir, "crash_*.log"))
                        if (File.GetLastWriteTime(archivo) < corte)
                            File.Delete(archivo);
                }
            }
            catch
            {
                // el logger nunca puede fallar por sí mismo
            }
        }
    }
}
