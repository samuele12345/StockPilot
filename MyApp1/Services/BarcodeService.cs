using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;
using SkiaSharp;
using MyApp1.Services.Interfaces;

namespace MyApp1.Services
{
    public class BarcodeService : IBarcodeService
    {
        public byte[] GenerateBarcode(string codice)
        {
            var writer = new BarcodeWriter
            {
                Format = BarcodeFormat.CODE_128,

                Options =
                {
                    Width = 400,
                    Height = 150,
                    Margin = 30,
                }
            };

            using var bitmap = writer.Write(codice);
            using var image = SKImage.FromBitmap(bitmap);

            int padding = 30;

            using var surface = SKSurface.Create(
                new SKImageInfo(
                    bitmap.Width + padding * 2,
                    bitmap.Height + padding * 2
                )
            );

            surface.Canvas.Clear(SKColors.White);

            surface.Canvas.DrawBitmap(bitmap, padding, padding);

            using var paddedImage = surface.Snapshot();
            using var data = paddedImage.Encode(SKEncodedImageFormat.Png, 100);



            return data.ToArray();
        }
    }
}
