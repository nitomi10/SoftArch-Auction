using System.Text.RegularExpressions;

namespace AuctionHouse.Business.Rules;

public static class ListingRules
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 5000;
    public const int MaxTags = 5;
    public const int MaxTagLength = 30;

    // "&" becomes "and" so the UI's "Art & objects" still matches and passes IsValidTag.
    public static string NormalizeTag(string tag) =>
        Regex.Replace(tag.Replace("&", " and "), @"\s+", " ").Trim().ToLowerInvariant();

    public static bool IsValidTag(string tag) =>
        tag.Length is >= 1 and <= MaxTagLength
        && tag.All(c => char.IsLetter(c) || char.IsAsciiDigit(c) || c == ' ' || c == '-');
}
