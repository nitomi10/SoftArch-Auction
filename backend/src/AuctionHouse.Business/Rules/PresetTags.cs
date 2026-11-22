namespace AuctionHouse.Business.Rules;

public static class PresetTags
{
    // The first five are the normalized CATEGORIES from frontend/src/lib/filters.ts; keep them in sync.
    public static readonly IReadOnlyList<string> All =
    [
        "furniture",
        "electronics",
        "art and objects",
        "books",
        "outdoors",
        "antiques",
        "vintage",
        "collectibles",
        "jewelry",
        "watches",
        "clothing",
        "toys",
        "music",
        "sports",
        "kitchen",
        "garden",
        "decor",
        "tools",
        "computers",
        "photography",
    ];
}
