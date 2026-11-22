using System.ComponentModel.DataAnnotations;

namespace AuctionHouse.Business.Rules;

public static class ImageRules
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const string InvalidImageMessage = "Images must be PNG files of at most 5 MB.";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static async Task CheckPngAsync(Stream image, CancellationToken cancellationToken)
    {
        if (image.Length is 0 or > MaxImageBytes)
            throw new ValidationException(InvalidImageMessage);

        var header = new byte[PngSignature.Length];
        var read = await image.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (read < header.Length || !header.SequenceEqual(PngSignature))
            throw new ValidationException(InvalidImageMessage);

        image.Position = 0;
    }
}
