using System.Text.RegularExpressions;

namespace AuctionHouse.Business.Rules;

public static class ListingRules
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 5000;
    public const int MaxTags = 5;
    public const int MaxTagLength = 30;
    public const int MaxStoredTagLength = 100;
    public const decimal MaxAmount = 9_007_199_254_740_991m;

    // "&" becomes "and" so the UI's "Art & objects" still matches and passes IsValidTag.
    public static string NormalizeTag(string tag) =>
        Regex.Replace(tag.Replace("&", " and "), @"\s+", " ").Trim().ToLowerInvariant();

    // Model binding turns a blank "?tags=" into a null item.
    public static IReadOnlyList<string> CleanTags(IEnumerable<string> tags) =>
        tags.Where(tag => tag is not null)
            .Select(tag => tag.Trim())
            .Where(tag => tag.Length > 0)
            .DistinctBy(NormalizeTag)
            .ToList();

    public static bool IsValidTag(string tag) =>
        tag.Length is >= 1 and <= MaxTagLength
        && tag.All(c => char.IsLetter(c) || char.IsAsciiDigit(c) || c == ' ' || c == '-');
}
