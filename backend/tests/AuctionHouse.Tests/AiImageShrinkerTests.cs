using System.ComponentModel.DataAnnotations;
using AuctionHouse.Data.Ai;
using SkiaSharp;

namespace AuctionHouse.Tests;

public sealed class AiImageShrinkerTests
{
    private static SKBitmap Shrink(byte[] png)
    {
        var jpeg = AiImageShrinker.ShrinkToJpeg(new MemoryStream(png));
        using var codec = SKCodec.Create(new MemoryStream(jpeg));
        Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        return SKBitmap.Decode(codec);
    }

    [Fact]
    public void LargeImage_LongestSideBecomes1024_AspectKept()
    {
        using var result = Shrink(TestImages.Png(2048, 1024));

        Assert.Equal(1024, result.Width);
        Assert.Equal(512, result.Height);
    }

    [Fact]
    public void SmallImage_KeepsItsSize()
    {
        using var result = Shrink(TestImages.Png(300, 200));

        Assert.Equal(300, result.Width);
        Assert.Equal(200, result.Height);
    }

    [Fact]
    public void TransparentImage_GetsWhiteBackground()
    {
        using var result = Shrink(TestImages.Png(16, 16, SKColors.Transparent));

        var pixel = result.GetPixel(8, 8);
        Assert.True(pixel.Red > 250 && pixel.Green > 250 && pixel.Blue > 250, $"Expected white, got {pixel}");
    }

    [Fact]
    public void TooManyPixels_IsRejectedBeforeDecoding()
    {
        // 7100 x 7100 = 50.4 MP; grayscale keeps the test's own memory use low.
        using var bitmap = new SKBitmap(new SKImageInfo(7100, 7100, SKColorType.Gray8, SKAlphaType.Opaque));
        bitmap.Erase(SKColors.Gray);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        Assert.Throws<ValidationException>(() => AiImageShrinker.ShrinkToJpeg(new MemoryStream(png.ToArray())));
    }

    [Fact]
    public void NotAnImage_IsRejected()
    {
        Assert.Throws<ValidationException>(() => AiImageShrinker.ShrinkToJpeg(new MemoryStream("hello"u8.ToArray())));
    }
}
