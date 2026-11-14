using Microsoft.AspNetCore.Components.Forms;
using SkiaSharp;

namespace Arkon_ONE.Services;

/// <summary>Normaliza las imágenes aportadas por el usuario antes de guardarlas.</summary>
public sealed class ServicioImagenes
{
    public const long TamanoMaximoCarga = 6_291_456; // 6 MB
    private const int LadoMaximo = 1600;
    private static readonly SKSamplingOptions Calidad = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public async Task<string> GuardarOptimizadaAsync(IBrowserFile archivo, string carpeta, string prefijo)
    {
        if (archivo.Size <= 0 || archivo.Size > TamanoMaximoCarga)
            throw new InvalidOperationException("La imagen debe pesar como máximo 6 MB.");

        var directorio = Path.Combine(FileSystem.AppDataDirectory, "imagenes", carpeta);
        Directory.CreateDirectory(directorio);
        var nombre = $"{prefijo}_{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}.jpg";
        var ruta = Path.Combine(directorio, nombre);

        try
        {
            await using var origen = archivo.OpenReadStream(TamanoMaximoCarga);
            using var memoria = new MemoryStream();
            await origen.CopyToAsync(memoria);
            memoria.Position = 0;

            using var codec = SKCodec.Create(memoria)
                ?? throw new InvalidOperationException("Formato de imagen no soportado.");
            using var bitmap = SKBitmap.Decode(codec)
                ?? throw new InvalidOperationException("No se pudo decodificar la imagen.");

            using var orientada = AplicarOrientacion(bitmap, codec.EncodedOrigin);

            var escala = Math.Min(1f, LadoMaximo / (float)Math.Max(orientada.Width, orientada.Height));
            var ancho = Math.Max(1, (int)Math.Round(orientada.Width * escala));
            var alto = Math.Max(1, (int)Math.Round(orientada.Height * escala));

            using var redimensionada = new SKBitmap(ancho, alto, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(redimensionada))
            using (var paint = new SKPaint { IsAntialias = true })
            {
                canvas.Clear(SKColors.White);
                canvas.DrawBitmap(orientada, new SKRect(0, 0, ancho, alto), Calidad, paint);
            }

            using var imagen = SKImage.FromBitmap(redimensionada);
            using var datos = imagen.Encode(SKEncodedImageFormat.Jpeg, 82)
                ?? throw new InvalidOperationException("No se pudo codificar la imagen.");
            await using var salida = File.Create(ruta);
            datos.SaveTo(salida);
            return ruta;
        }
        catch
        {
            if (File.Exists(ruta)) File.Delete(ruta);
            throw new InvalidOperationException("El archivo no es una imagen válida o no se pudo optimizar.");
        }
    }

    /// <summary>Aplica la orientación EXIF (fotos de celular) antes de redimensionar.</summary>
    private static SKBitmap AplicarOrientacion(SKBitmap origen, SKEncodedOrigin orientacion)
    {
        if (orientacion == SKEncodedOrigin.TopLeft)
            return origen.Copy();

        var girar = orientacion is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                    or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var ancho = girar ? origen.Height : origen.Width;
        var alto = girar ? origen.Width : origen.Height;

        var destino = new SKBitmap(ancho, alto, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(destino);
        canvas.Clear(SKColors.White);

        var matriz = orientacion switch
        {
            SKEncodedOrigin.TopRight     => SKMatrix.CreateScale(-1, 1),
            SKEncodedOrigin.BottomRight  => SKMatrix.CreateRotationDegrees(180),
            SKEncodedOrigin.BottomLeft   => SKMatrix.CreateScale(1, -1),
            SKEncodedOrigin.LeftTop      => SKMatrix.CreateRotationDegrees(90).PostConcat(SKMatrix.CreateScale(1, -1)),
            SKEncodedOrigin.RightTop     => SKMatrix.CreateRotationDegrees(90),
            SKEncodedOrigin.RightBottom  => SKMatrix.CreateRotationDegrees(-90).PostConcat(SKMatrix.CreateScale(-1, 1)),
            SKEncodedOrigin.LeftBottom   => SKMatrix.CreateRotationDegrees(-90),
            _                            => SKMatrix.Identity
        };

        canvas.Translate(ancho / 2f, alto / 2f);
        canvas.Concat(matriz);
        canvas.Translate(-origen.Width / 2f, -origen.Height / 2f);
        canvas.DrawBitmap(origen, 0, 0, Calidad);
        return destino;
    }
}
