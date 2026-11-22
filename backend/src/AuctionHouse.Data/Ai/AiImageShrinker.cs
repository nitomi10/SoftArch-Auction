using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Rules;
using SkiaSharp;

namespace AuctionHouse.Data.Ai;

public static class AiImageShrinker
{
    public const int MaxSide = 1024;
    public const int JpegQuality = 80;

    // A 5 MB PNG can still unpack to gigabytes, so larger images are refused before decoding.
    public const long MaxPixels = 50_000_000;

    public static byte[] ShrinkToJpeg(Stream png)
    {
        using var codec = SKCodec.Create(png)
            ?? throw new ValidationException(ImageRules.InvalidImageMessage);

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if ((long)width * height > MaxPixels)
            throw new ValidationException("An image has too many pixels. Use a smaller photo.");

        using var original = SKBitmap.Decode(codec)
            ?? throw new ValidationException("An image could not be read.");
        using var originalImage = SKImage.FromBitmap(original);

        var scale = Math.Min(1.0, (double)MaxSide / Math.Max(width, height));
        var newWidth = Math.Max(1, (int)Math.Round(width * scale));
        var newHeight = Math.Max(1, (int)Math.Round(height * scale));

        // Drawn onto white because JPEG has no transparency.
        using var shrunk = new SKBitmap(new SKImageInfo(newWidth, newHeight));
        using (var canvas = new SKCanvas(shrunk))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawImage(
                originalImage,
                new SKRect(0, 0, newWidth, newHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                null);
        }

        using var data = shrunk.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return data.ToArray();
    }
}
