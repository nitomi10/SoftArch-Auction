using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Rules;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Tests;

public sealed class ListingSuggestionServiceTests
{
    private sealed class FakeGenerator(ListingSuggestion answer) : IAiDescriptionGenerator
    {
        public List<long> StreamPositions { get; } = [];

        public IReadOnlyList<string> PresetTags { get; private set; } = [];

        public Task<ListingSuggestion> SuggestAsync(
            IReadOnlyList<Stream> images,
            IReadOnlyList<string> presetTags,
            CancellationToken cancellationToken)
        {
            StreamPositions.AddRange(images.Select(image => image.Position));
            PresetTags = presetTags;
            return Task.FromResult(answer);
        }
    }

    private static readonly ListingSuggestion GoodAnswer =
        new("Old pocket watch", "Silver pocket watch in good condition.", ["watches", "antiques"]);

    private static List<Stream> Photos(int count) =>
        Enumerable.Range(0, count).Select(_ => (Stream)new MemoryStream(TestImages.Png(4, 4))).ToList();

    // Only the PNG signature is real; that is enough because the fake generator doesn't decode it.
    private static MemoryStream PngOfSize(long length)
    {
        var bytes = new byte[length];
        TestImages.Png(1, 1).AsSpan(0, 8).CopyTo(bytes);
        return new MemoryStream(bytes);
    }

    private static Task<ListingSuggestion> Suggest(ListingSuggestion answer, List<Stream>? photos = null) =>
        new ListingSuggestionService(new FakeGenerator(answer)).SuggestAsync(photos ?? Photos(1), CancellationToken.None);

    [Fact]
    public void IsAvailable_IsFalseWithoutGenerator()
    {
        Assert.False(new ListingSuggestionService().IsAvailable);
        Assert.True(new ListingSuggestionService(new FakeGenerator(GoodAnswer)).IsAvailable);
    }

    [Fact]
    public async Task SuggestAsync_PassesPresetTagsAndRewoundStreams()
    {
        var generator = new FakeGenerator(GoodAnswer);

        var result = await new ListingSuggestionService(generator).SuggestAsync(Photos(3), CancellationToken.None);

        Assert.Equal(GoodAnswer.Title, result.Title);
        Assert.Equal(["watches", "antiques"], result.Tags);
        Assert.Equal(PresetTags.All, generator.PresetTags);
        Assert.Equal([0L, 0L, 0L], generator.StreamPositions);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task SuggestAsync_RejectsWrongPhotoCount(int count)
    {
        await Assert.ThrowsAsync<ValidationException>(() => Suggest(GoodAnswer, Photos(count)));
    }

    [Fact]
    public async Task SuggestAsync_RejectsNonPng()
    {
        var gif = new MemoryStream("GIF89a-not-a-png"u8.ToArray());

        await Assert.ThrowsAsync<ValidationException>(() => Suggest(GoodAnswer, [gif]));
    }

    [Fact]
    public async Task SuggestAsync_AcceptsExactly10Photos()
    {
        var result = await Suggest(GoodAnswer, Photos(ListingSuggestionService.MaxImages));

        Assert.Equal(GoodAnswer.Title, result.Title);
    }

    [Fact]
    public async Task SuggestAsync_AcceptsPhotoOfExactly5Mb()
    {
        var result = await Suggest(GoodAnswer, [PngOfSize(ImageRules.MaxImageBytes)]);

        Assert.Equal(GoodAnswer.Title, result.Title);
    }

    [Fact]
    public async Task SuggestAsync_RejectsPhotoOver5Mb()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Suggest(GoodAnswer, [PngOfSize(ImageRules.MaxImageBytes + 1)]));
    }

    [Fact]
    public async Task SuggestAsync_WithoutGenerator_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new ListingSuggestionService().SuggestAsync(Photos(1), CancellationToken.None));
    }

    [Fact]
    public async Task SuggestAsync_ShortensLongTitleAtWordBoundary()
    {
        var longTitle = string.Join(" ", Enumerable.Repeat("watch", 30)); // 179 characters

        var result = await Suggest(GoodAnswer with { Title = longTitle });

        Assert.True(result.Title.Length <= ListingRules.MaxTitleLength);
        Assert.EndsWith("watch", result.Title);
    }

    [Fact]
    public async Task SuggestAsync_ShortensLongDescriptionAtWordBoundary()
    {
        var longDescription = string.Join(" ", Enumerable.Repeat("A fine old pocket watch.", 400)); // 9999 characters

        var result = await Suggest(GoodAnswer with { Description = longDescription });

        Assert.True(result.Description.Length <= ListingRules.MaxDescriptionLength);
        Assert.EndsWith("watch.", result.Description);
    }

    [Fact]
    public async Task SuggestAsync_DropsWhitespaceOnlyTags()
    {
        var result = await Suggest(GoodAnswer with { Tags = ["   ", "\t", " antiques "] });

        Assert.Equal(["antiques"], result.Tags);
    }

    [Fact]
    public void PresetTags_AreAlreadyNormalizedAndValid()
    {
        Assert.All(PresetTags.All, tag =>
        {
            Assert.Equal(tag, ListingRules.NormalizeTag(tag));
            Assert.True(ListingRules.IsValidTag(tag));
        });
    }

    [Theory]
    [InlineData("Art & objects", "art and objects")]
    [InlineData("  Rock&Roll ", "rock and roll")]
    public void NormalizeTag_TurnsAmpersandIntoAnd(string tag, string expected)
    {
        Assert.Equal(expected, ListingRules.NormalizeTag(tag));
    }

    [Fact]
    public async Task SuggestAsync_NormalizesTagsAndDropsInvalidOnes()
    {
        string[] tags = ["  Antiques ", "antiques", "Caf\u00e9   Chairs", "bad!tag", "", "a", "b", "c", "d"];

        var result = await Suggest(GoodAnswer with { Tags = tags });

        Assert.Equal(["antiques", "caf\u00e9 chairs", "a", "b", "c"], result.Tags);
    }

    [Theory]
    [InlineData("", "Description.")]
    [InlineData("Title", "   ")]
    public async Task SuggestAsync_EmptyTitleOrDescriptionIsUnavailable(string title, string description)
    {
        var answer = new ListingSuggestion(title, description, []);

        await Assert.ThrowsAsync<AiUnavailableException>(() => Suggest(answer));
    }
}
