using SkiaSharp;

namespace AuctionHouse.Tests;

// Real PNG files made in memory, so tests don't need image files on disk.
internal static class TestImages
{
    public static byte[] Png(int width, int height, SKColor? fill = null)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height));
        bitmap.Erase(fill ?? SKColors.SteelBlue);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
