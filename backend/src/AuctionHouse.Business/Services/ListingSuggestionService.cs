using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Rules;

namespace AuctionHouse.Business.Services;

// The generator is optional: DI passes null when none is registered, and the API answers 501.
public sealed class ListingSuggestionService(IAiDescriptionGenerator? generator = null)
{
    public const int MaxImages = 10;

    public bool IsAvailable => generator is not null;

    // The streams must be seekable: the checks read them, then rewind them for the generator.
    public async Task<ListingSuggestion> SuggestAsync(IReadOnlyList<Stream> images, CancellationToken cancellationToken)
    {
        if (generator is null)
            throw new InvalidOperationException("No AI generator is configured; check IsAvailable first.");

        await CheckImagesAsync(images, cancellationToken);
        var suggestion = await generator.SuggestAsync(images, PresetTags.All, cancellationToken);
        return Clean(suggestion);
    }

    private static async Task CheckImagesAsync(IReadOnlyList<Stream> images, CancellationToken cancellationToken)
    {
        if (images.Count == 0)
            throw new ValidationException("Add at least one photo.");
        if (images.Count > MaxImages)
            throw new ValidationException($"Use at most {MaxImages} photos.");

        foreach (var image in images)
            await ImageRules.CheckPngAsync(image, cancellationToken);
    }

    private static ListingSuggestion Clean(ListingSuggestion suggestion)
    {
        var title = Shorten(suggestion.Title, ListingRules.MaxTitleLength);
        var description = Shorten(suggestion.Description, ListingRules.MaxDescriptionLength);
        if (title.Length == 0 || description.Length == 0)
            throw new AiUnavailableException("The AI returned an unusable suggestion. Try again.");

        var tags = (suggestion.Tags ?? [])
            .Where(tag => tag is not null)
            .Select(ListingRules.NormalizeTag)
            .Where(ListingRules.IsValidTag)
            .Distinct()
            .Take(ListingRules.MaxTags)
            .ToList();

        return new ListingSuggestion(title, description, tags);
    }

    private static string Shorten(string? text, int maxLength)
    {
        text = text?.Trim() ?? "";
        if (text.Length <= maxLength)
            return text;

        var cut = text[..maxLength];
        var lastSpace = cut.LastIndexOf(' ');
        return (lastSpace > 0 ? cut[..lastSpace] : cut).TrimEnd();
    }
}
