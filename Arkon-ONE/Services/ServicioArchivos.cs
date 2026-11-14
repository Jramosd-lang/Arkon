namespace Arkon_ONE.Services
{
    public interface IServicioArchivos
    {
        /// <summary>Abre el diálogo nativo "Guardar como" para un CSV. Devuelve la ruta o null si se canceló.</summary>
        Task<string?> GuardarCsvAsync(string nombreBase, string contenido);

        /// <summary>Abre el diálogo nativo "Guardar como" para un PDF. Devuelve la ruta o null si se canceló.</summary>
        Task<string?> GuardarPdfAsync(string nombreSugerido, byte[] contenido);

        /// <summary>Diálogo "Guardar como" genérico para cualquier tipo de archivo.</summary>
        Task<string?> GuardarArchivoAsync(string nombreBase, string extension, string descripcion, byte[] contenido);

        /// <summary>Guarda un archivo ya generado en disco sin cargarlo de nuevo en memoria.</summary>
        Task<string?> GuardarArchivoDesdeRutaAsync(string nombreBase, string extension, string descripcion, string rutaOrigen);

        /// <summary>Diálogo "Abrir archivo" filtrado por una extensión (ej. ".db"). Devuelve la ruta o null.</summary>
        Task<string?> ElegirArchivoAsync(string titulo, string extension, string descripcion);

        /// <summary>Diálogo de selección de carpeta. Devuelve la ruta o null.</summary>
        Task<string?> ElegirCarpetaAsync();
    }

    /// <summary>
    /// Toda la E/S de archivos del usuario pasa por aquí: en Windows se usan los
    /// diálogos nativos (FileSavePicker / FileOpenPicker / FolderPicker); en otras
    /// plataformas cae a la carpeta de exportaciones local.
    /// </summary>
    public class ServicioArchivos : IServicioArchivos
    {
        public Task<string?> GuardarCsvAsync(string nombreBase, string contenido)
            => GuardarArchivoAsync(nombreBase, ".csv", "Archivo CSV",
                new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(contenido));

        public Task<string?> GuardarPdfAsync(string nombreSugerido, byte[] contenido)
            => GuardarArchivoAsync(nombreSugerido, ".pdf", "Documento PDF", contenido);

        public Task<string?> GuardarArchivoAsync(string nombreBase, string extension, string descripcion, byte[] contenido)
        {
#if WINDOWS
            // Los pickers de WinRT deben ejecutarse en el hilo de la UI
            return MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var picker = new Windows.Storage.Pickers.FileSavePicker
                {
                    SuggestedFileName = $"{nombreBase}_{DateTime.Now:yyyyMMdd_HHmmss}",
                    SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary
                };
                picker.FileTypeChoices.Add(descripcion, new List<string> { extension });

                var hwnd = MauiProgram.HwndVentana;
                if (hwnd != IntPtr.Zero)
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

                var archivo = await picker.PickSaveFileAsync();
                if (archivo is null)
                    return null; // el usuario canceló

                using var stream = await archivo.OpenStreamForWriteAsync();
                await stream.WriteAsync(contenido, 0, contenido.Length);
                return archivo.Path;
            });
#else
            var dir = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"{nombreBase}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}");
            await File.WriteAllBytesAsync(ruta, contenido);
            return Task.FromResult<string?>(ruta);
#endif
        }

        public Task<string?> GuardarArchivoDesdeRutaAsync(string nombreBase, string extension, string descripcion, string rutaOrigen)
        {
#if WINDOWS
            return MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var picker = new Windows.Storage.Pickers.FileSavePicker
                {
                    SuggestedFileName = $"{nombreBase}_{DateTime.Now:yyyyMMdd_HHmmss}",
                    SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary
                };
                picker.FileTypeChoices.Add(descripcion, new List<string> { extension });
                if (MauiProgram.HwndVentana != IntPtr.Zero)
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, MauiProgram.HwndVentana);

                var archivo = await picker.PickSaveFileAsync();
                if (archivo is null) return null;
                await using var origen = File.OpenRead(rutaOrigen);
                await using var destino = await archivo.OpenStreamForWriteAsync();
                await origen.CopyToAsync(destino);
                return archivo.Path;
            });
#else
            var dir = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"{nombreBase}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}");
            await using var origen = File.OpenRead(rutaOrigen);
            await using var destino = File.Create(ruta);
            await origen.CopyToAsync(destino);
            return ruta;
#endif
        }

        public Task<string?> ElegirArchivoAsync(string titulo, string extension, string descripcion)
        {
#if WINDOWS
            return MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker
                {
                    SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
                    ViewMode = Windows.Storage.Pickers.PickerViewMode.List
                };
                picker.FileTypeFilter.Add(extension);

                var hwnd = MauiProgram.HwndVentana;
                if (hwnd != IntPtr.Zero)
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

                var archivo = await picker.PickSingleFileAsync();
                return archivo?.Path;
            });
#else
            return Task.FromResult<string?>(null);
#endif
        }

        public Task<string?> ElegirCarpetaAsync()
        {
#if WINDOWS
            return MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var picker = new Windows.Storage.Pickers.FolderPicker
                {
                    SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary
                };
                // FolderPicker exige al menos un tipo de archivo registrado aunque sea de carpetas
                picker.FileTypeFilter.Add("*");

                var hwnd = MauiProgram.HwndVentana;
                if (hwnd != IntPtr.Zero)
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

                var carpeta = await picker.PickSingleFolderAsync();
                return carpeta?.Path;
            });
#else
            var dir = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            return Task.FromResult<string?>(dir);
#endif
        }
    }
}
