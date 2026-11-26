using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Rules;
using AuctionHouse.Business.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace AuctionHouse.Unit.Tests.Services;

public sealed class AuctionServiceTests
{
    private const long SellerId = 7;
    private const long NewAuctionId = 100;
    private const long AuctionId = 42;
    private const long SecondAuctionId = 43;
    private const long OtherUserId = 8;
    private const long BuyerId = 9;
    private static readonly DateTimeOffset FixedTime = new(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);
    private static readonly DateTime Now = FixedTime.UtcDateTime;

    public static TheoryData<string, Action<Auction>> InvalidDrafts => new()
    {
        { "empty title", draft => draft.Title = "" },
        { "blank title", draft => draft.Title = "   " },
        { "long title", draft => draft.Title = new string('a', ListingRules.MaxTitleLength + 1) },
        { "null character in title", draft => draft.Title = "oak\0table" },
        { "null character in description", draft => draft.Description = "oak\0table" },
        { "empty description", draft => draft.Description = "" },
        { "blank description", draft => draft.Description = "   " },
        { "long description", draft => draft.Description = new string('a', ListingRules.MaxDescriptionLength + 1) },
        { "zero price", draft => draft.StartingPrice = 0 },
        { "fractional price", draft => draft.StartingPrice = 10.5m },
        { "price above max", draft => draft.StartingPrice = 9_007_199_254_740_992m },
        { "zero increment", draft => draft.MinIncrement = 0 },
        { "fractional increment", draft => draft.MinIncrement = 1.5m },
        { "increment above max", draft => draft.MinIncrement = 9_007_199_254_740_992m },
        { "start in the past", draft => draft.StartDate = Now.AddMinutes(-1) },
        { "start equals now", draft => draft.StartDate = Now },
        { "end equals start", draft => draft.EndDate = draft.StartDate },
        { "end before start", draft => draft.EndDate = draft.StartDate.AddMinutes(-1) },
        { "start without time zone", draft => draft.StartDate = DateTime.SpecifyKind(draft.StartDate, DateTimeKind.Unspecified) },
        { "end in local time", draft => draft.EndDate = DateTime.SpecifyKind(draft.EndDate, DateTimeKind.Local) },
    };

    [Fact]
    public async Task CreateAsync_WithValidDraft_SetsSellerAndAddsAuction()
    {
        var fixture = new Fixture();
        var seller = fixture.AddSeller();
        var draft = CreateDraft();

        var result = await fixture.Service.CreateAsync(SellerId, draft, [], CancellationToken.None);

        Assert.Same(draft, result);
        Assert.Equal(SellerId, result.SellerUserId);
        Assert.Same(seller, result.Seller);
        fixture.AuctionRepository.Received(1).Add(draft);
    }

    [Fact]
    public async Task CreateAsync_AtTheLimits_IsAccepted()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        var draft = CreateDraft();
        draft.Title = new string('a', ListingRules.MaxTitleLength);
        draft.Description = new string('a', ListingRules.MaxDescriptionLength);
        draft.StartingPrice = 9_007_199_254_740_991m;
        draft.MinIncrement = 9_007_199_254_740_991m;
        draft.StartDate = Now.AddTicks(1);
        draft.EndDate = draft.StartDate.AddTicks(1);

        await fixture.Service.CreateAsync(SellerId, draft, [], CancellationToken.None);

        fixture.AuctionRepository.Received(1).Add(draft);
    }

    [Fact]
    public async Task CreateAsync_WhenSellerDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.CreateAsync(SellerId, CreateDraft(), ["Books"], CancellationToken.None));

        await fixture.AssertNothingSaved();
    }

    [Theory]
    [MemberData(nameof(InvalidDrafts))]
    public async Task CreateAsync_WithInvalidDraft_ThrowsValidation(string rule, Action<Auction> breakDraft)
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        var draft = CreateDraft();
        breakDraft(draft);

        var exception = await Record.ExceptionAsync(() =>
            fixture.Service.CreateAsync(SellerId, draft, [], CancellationToken.None));

        Assert.True(exception is ValidationException, $"Expected a validation error for: {rule}");
        await fixture.AssertNothingSaved();
    }

    [Theory]
    [InlineData("bad!tag")]
    [InlineData("under_score")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task CreateAsync_WithInvalidTag_ThrowsValidation(string tag)
    {
        var fixture = new Fixture();
        fixture.AddSeller();

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.CreateAsync(SellerId, CreateDraft(), ["Books", tag], CancellationToken.None));

        await fixture.AssertNothingSaved();
    }

    [Fact]
    public async Task CreateAsync_WhenTagSpellingIsTooLongToStore_ThrowsValidation()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        var tag = "a" + new string(' ', ListingRules.MaxStoredTagLength) + "b";

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.CreateAsync(SellerId, CreateDraft(), [tag], CancellationToken.None));

        await fixture.AssertNothingSaved();
    }

    [Fact]
    public async Task CreateAsync_CleansTagsBeforeSaving()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        IReadOnlyCollection<string>? savedNames = null;
        fixture.TagRepository
            .AddMissingAsync(Arg.Do<IReadOnlyCollection<string>>(names => savedNames = names), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await fixture.Service.CreateAsync(
            SellerId,
            CreateDraft(),
            ["  Art & objects ", "art and objects", "   ", "Books", "BOOKS"],
            CancellationToken.None);

        Assert.Equal(["Art & objects", "Books"], savedNames);
    }

    [Fact]
    public async Task CreateAsync_LinksReusedAndNewTags()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        var reused = new Tag { TagId = 1, Name = "Art & objects", NormalizedName = "art and objects" };
        var created = new Tag { TagId = 2, Name = "Lamps", NormalizedName = "lamps" };
        fixture.TagRepository
            .GetByNamesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns([reused, created]);

        var result = await fixture.Service.CreateAsync(
            SellerId, CreateDraft(), ["art and objects", "Lamps"], CancellationToken.None);

        Assert.Equal([reused, created], result.AuctionTags.Select(link => link.Tag));
    }

    [Fact]
    public async Task CreateAsync_PublishesCreatedEventWithSavedId()
    {
        var fixture = new Fixture();
        fixture.AddSeller();

        await fixture.Service.CreateAsync(SellerId, CreateDraft(), [], CancellationToken.None);

        fixture.EventStream.Received(1).Publish(AuctionEvents.Created, NewAuctionId);
    }

    [Fact]
    public async Task CreateAsync_WhenSaveFails_DoesNotPublish()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        fixture.UnitOfWork
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Save failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.CreateAsync(SellerId, CreateDraft(), [], CancellationToken.None));

        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task UpdateAsync_WhenAuctionDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();
        var invalidDraft = CreateDraft();
        invalidDraft.Title = "";

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.UpdateAsync(SellerId, AuctionId, invalidDraft, [], CancellationToken.None));

        await fixture.AssertNothingChanged();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotSeller_ThrowsForbiddenBeforeStatusAndValidation()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());
        var invalidDraft = CreateDraft();
        invalidDraft.Title = "";

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.Service.UpdateAsync(OtherUserId, AuctionId, invalidDraft, [], CancellationToken.None));

        await fixture.AssertNothingChanged();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotUpcoming_ThrowsConflictBeforeValidation()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());
        var invalidDraft = CreateDraft();
        invalidDraft.Title = "";

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.UpdateAsync(SellerId, AuctionId, invalidDraft, [], CancellationToken.None));

        await fixture.AssertNothingChanged();
    }

    [Theory]
    [MemberData(nameof(InvalidDrafts))]
    public async Task UpdateAsync_WithInvalidDraft_ThrowsValidation(string rule, Action<Auction> breakDraft)
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        var draft = CreateDraft();
        breakDraft(draft);

        var exception = await Record.ExceptionAsync(() =>
            fixture.Service.UpdateAsync(SellerId, AuctionId, draft, [], CancellationToken.None));

        Assert.True(exception is ValidationException, $"Expected a validation error for: {rule}");
        Assert.Equal("Oak table", auction.Title);
        await fixture.AssertNothingChanged();
    }

    [Fact]
    public async Task UpdateAsync_CopiesEditableFields()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        var draft = new Auction
        {
            Title = "Walnut desk",
            Description = "A walnut desk.",
            StartDate = Now.AddHours(3),
            EndDate = Now.AddHours(4),
            StartingPrice = 250,
            MinIncrement = 25,
        };

        var result = await fixture.Service.UpdateAsync(SellerId, AuctionId, draft, [], CancellationToken.None);

        Assert.Same(auction, result);
        Assert.Equal("Walnut desk", result.Title);
        Assert.Equal("A walnut desk.", result.Description);
        Assert.Equal(Now.AddHours(3), result.StartDate);
        Assert.Equal(Now.AddHours(4), result.EndDate);
        Assert.Equal(250, result.StartingPrice);
        Assert.Equal(25, result.MinIncrement);
    }

    [Fact]
    public async Task UpdateAsync_DraftCannotChangeIdSellerOrFlags()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        var draft = CreateDraft();
        draft.AuctionId = 999;
        draft.SellerUserId = OtherUserId;
        draft.Seller = new ApplicationUser { Id = OtherUserId };
        draft.Cancellation = true;
        draft.EarlyCompletion = true;
        draft.SettledAt = Now;

        await fixture.Service.UpdateAsync(SellerId, AuctionId, draft, [], CancellationToken.None);

        Assert.Equal(AuctionId, auction.AuctionId);
        Assert.Equal(SellerId, auction.SellerUserId);
        Assert.Null(auction.Seller);
        Assert.False(auction.Cancellation);
        Assert.False(auction.EarlyCompletion);
        Assert.Null(auction.SettledAt);
    }

    [Fact]
    public async Task UpdateAsync_KeepsRemovesAndAddsTags()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        var kept = new Tag { TagId = 1, Name = "Books", NormalizedName = "books" };
        var removed = new Tag { TagId = 2, Name = "Lamps", NormalizedName = "lamps" };
        var added = new Tag { TagId = 3, Name = "Outdoors", NormalizedName = "outdoors" };
        var keptLink = new AuctionTag { AuctionId = AuctionId, TagId = kept.TagId, Tag = kept };
        auction.AuctionTags.Add(keptLink);
        auction.AuctionTags.Add(new AuctionTag { AuctionId = AuctionId, TagId = removed.TagId, Tag = removed });
        fixture.TagRepository
            .GetByNamesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns([kept, added]);

        await fixture.Service.UpdateAsync(
            SellerId, AuctionId, CreateDraft(), ["Books", "Outdoors"], CancellationToken.None);

        Assert.Equal(2, auction.AuctionTags.Count);
        Assert.Contains(keptLink, auction.AuctionTags);
        Assert.Contains(auction.AuctionTags, link => link.Tag == added);
        Assert.DoesNotContain(auction.AuctionTags, link => link.Tag == removed);
    }

    [Fact]
    public async Task UpdateAsync_LocksBeforeLoadingAndChangingTags()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());

        await fixture.Service.UpdateAsync(SellerId, AuctionId, CreateDraft(), ["Books"], CancellationToken.None);

        Received.InOrder(() =>
        {
            fixture.AuctionRepository.LockAsync(AuctionId, Arg.Any<CancellationToken>());
            fixture.AuctionRepository.GetByIdAsync(AuctionId, Arg.Any<CancellationToken>());
            fixture.TagRepository.AddMissingAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>());
            fixture.TagRepository.GetByNamesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UpdateAsync_WhenAuctionHasBid_ThrowsConflict()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        auction.Bids.Add(new Bid { AuctionId = AuctionId, Amount = 100 });
        var draft = CreateDraft();
        draft.Title = "Changed title";

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.UpdateAsync(SellerId, AuctionId, draft, ["Books"], CancellationToken.None));

        Assert.Equal("Oak table", auction.Title);
        await fixture.TagRepository.DidNotReceive()
            .AddMissingAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>());
        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task UpdateAsync_PublishesUpdatedEvent()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());

        await fixture.Service.UpdateAsync(SellerId, AuctionId, CreateDraft(), [], CancellationToken.None);

        fixture.EventStream.Received(1).Publish(AuctionEvents.Updated, AuctionId);
    }

    [Fact]
    public async Task UpdateAsync_WhenSaveFails_DoesNotPublish()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        fixture.UnitOfWork
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Save failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.UpdateAsync(SellerId, AuctionId, CreateDraft(), [], CancellationToken.None));

        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task DeleteAsync_WhenAuctionDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None));

        await fixture.AssertNothingDeleted();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotSeller_ThrowsForbiddenBeforeStatus()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.Service.DeleteAsync(OtherUserId, AuctionId, CancellationToken.None));

        await fixture.AssertNothingDeleted();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotUpcoming_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None));

        await fixture.AssertNothingDeleted();
    }

    [Fact]
    public async Task DeleteAsync_WhenAuctionHasBids_ThrowsConflict()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        auction.Bids.Add(new Bid { AuctionId = AuctionId, Amount = 100 });

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None));

        await fixture.AssertNothingDeleted();
    }

    [Fact]
    public async Task DeleteAsync_DeletesBlobsAfterSaveThenPublishes()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        auction.Media.Add(new Media { BlobId = "blob-1" });
        auction.Media.Add(new Media { BlobId = "blob-2" });

        await fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None);

        Received.InOrder(() =>
        {
            fixture.AuctionRepository.Delete(auction);
            fixture.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            fixture.MediaStorage.DeleteAsync("blob-1", Arg.Any<CancellationToken>());
            fixture.MediaStorage.DeleteAsync("blob-2", Arg.Any<CancellationToken>());
            fixture.EventStream.Publish(AuctionEvents.Deleted, AuctionId);
        });
    }

    [Fact]
    public async Task DeleteAsync_WhenBlobDeleteFails_TriesTheRestAndPublishes()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        auction.Media.Add(new Media { BlobId = "blob-1" });
        auction.Media.Add(new Media { BlobId = "blob-2" });
        fixture.MediaStorage
            .DeleteAsync("blob-1", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Storage failed."));

        await fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.MediaStorage.Received(1).DeleteAsync("blob-2", Arg.Any<CancellationToken>());
        fixture.EventStream.Received(1).Publish(AuctionEvents.Deleted, AuctionId);
    }

    [Fact]
    public async Task DeleteAsync_WhenSaveFails_KeepsBlobsAndDoesNotPublish()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        auction.Media.Add(new Media { BlobId = "blob-1" });
        fixture.UnitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Save failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.DeleteAsync(SellerId, AuctionId, CancellationToken.None));

        await fixture.MediaStorage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task SearchAsync_CleansTagsAndKeepsOtherFilters()
    {
        var fixture = new Fixture();
        AuctionQuery? passedQuery = null;
        fixture.AuctionRepository
            .SearchAsync(Arg.Do<AuctionQuery>(query => passedQuery = query), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([]);
        var query = new AuctionQuery
        {
            Text = "oak",
            MinPrice = 5,
            MaxPrice = 50,
            Status = AuctionStatus.Active,
            TagMode = TagMatchMode.All,
            Sort = AuctionSort.PriceDesc,
            Tags = ["  Art & objects ", "art and objects", "   ", "Books", "BOOKS"],
        };

        await fixture.Service.SearchAsync(query, CancellationToken.None);

        Assert.Equal(query with { Tags = passedQuery!.Tags }, passedQuery);
        Assert.Equal(["Art & objects", "Books"], passedQuery.Tags);
    }

    [Fact]
    public async Task SearchAsync_WithNullCharacterInText_ThrowsValidation()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.SearchAsync(new AuctionQuery { Text = "oak\0" }, CancellationToken.None));

        await fixture.AuctionRepository.DidNotReceive()
            .SearchAsync(Arg.Any<AuctionQuery>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchAsync_WithNullCharacterInTag_ThrowsValidation()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.SearchAsync(new AuctionQuery { Tags = ["bo\0oks"] }, CancellationToken.None));

        await fixture.AuctionRepository.DidNotReceive()
            .SearchAsync(Arg.Any<AuctionQuery>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchAsync_SkipsNullTags()
    {
        var fixture = new Fixture();
        AuctionQuery? passedQuery = null;
        fixture.AuctionRepository
            .SearchAsync(Arg.Do<AuctionQuery>(query => passedQuery = query), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([]);

        await fixture.Service.SearchAsync(new AuctionQuery { Tags = [null!, "Books"] }, CancellationToken.None);

        Assert.Equal(["Books"], passedQuery!.Tags);
    }

    [Fact]
    public async Task CreateAsync_SkipsNullTags()
    {
        var fixture = new Fixture();
        fixture.AddSeller();
        IReadOnlyCollection<string>? savedNames = null;
        fixture.TagRepository
            .AddMissingAsync(Arg.Do<IReadOnlyCollection<string>>(names => savedNames = names), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await fixture.Service.CreateAsync(SellerId, CreateDraft(), [null!, "Books"], CancellationToken.None);

        Assert.Equal(["Books"], savedNames);
    }

    [Fact]
    public async Task UpdateAsync_SkipsNullTags()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        IReadOnlyCollection<string>? savedNames = null;
        fixture.TagRepository
            .AddMissingAsync(Arg.Do<IReadOnlyCollection<string>>(names => savedNames = names), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await fixture.Service.UpdateAsync(SellerId, AuctionId, CreateDraft(), [null!, "Books"], CancellationToken.None);

        Assert.Equal(["Books"], savedNames);
    }

    [Fact]
    public async Task SearchAsync_PassesCurrentTimeAndReturnsResults()
    {
        var fixture = new Fixture();
        var auction = CreateUpcomingAuction();
        fixture.AuctionRepository
            .SearchAsync(Arg.Any<AuctionQuery>(), Now, Arg.Any<CancellationToken>())
            .Returns([auction]);

        var result = await fixture.Service.SearchAsync(new AuctionQuery(), CancellationToken.None);

        Assert.Same(auction, Assert.Single(result));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsAuction()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());

        var result = await fixture.Service.GetByIdAsync(AuctionId, CancellationToken.None);

        Assert.Same(auction, result);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.GetByIdAsync(AuctionId, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetBySellerAsync_ReturnsSellerAuctions()
    {
        var fixture = new Fixture();
        var auction = CreateUpcomingAuction();
        fixture.AuctionRepository.GetBySellerAsync(SellerId, Arg.Any<CancellationToken>()).Returns([auction]);

        var result = await fixture.Service.GetBySellerAsync(SellerId, CancellationToken.None);

        Assert.Same(auction, Assert.Single(result));
    }

    [Fact]
    public async Task GetByBidderAsync_ReturnsBidderAuctions()
    {
        var fixture = new Fixture();
        var auction = CreateStartedAuction();
        fixture.AuctionRepository.GetByBidderAsync(OtherUserId, Arg.Any<CancellationToken>()).Returns([auction]);

        var result = await fixture.Service.GetByBidderAsync(OtherUserId, CancellationToken.None);

        Assert.Same(auction, Assert.Single(result));
    }

    [Fact]
    public async Task AddImageAsync_WithValidPng_SavesBlobAndMediaAndPublishes()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        fixture.MediaStorage.SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns("blob-1.png");
        using var image = CreatePngStream();

        var media = await fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None);

        Assert.Equal("blob-1.png", media.BlobId);
        Assert.Equal(auction.AuctionId, media.AuctionId);
        fixture.MediaRepository.Received(1).Add(media);
        await fixture.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        fixture.EventStream.Received(1).Publish(AuctionEvents.Updated, auction.AuctionId);
    }

    [Fact]
    public async Task AddImageAsync_WhenNotSeller_ThrowsAndSavesNothing()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        using var image = CreatePngStream();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => fixture.Service.AddImageAsync(OtherUserId, AuctionId, image, CancellationToken.None));

        fixture.MediaRepository.DidNotReceive().Add(Arg.Any<Media>());
        await fixture.MediaStorage.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task AddImageAsync_WhenAuctionStarted_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());
        using var image = CreatePngStream();

        await Assert.ThrowsAsync<ConflictException>(
            () => fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None));

        await fixture.MediaStorage.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddImageAsync_WhenAuctionMissing_ThrowsNotFound()
    {
        var fixture = new Fixture();
        using var image = CreatePngStream();

        await Assert.ThrowsAsync<NotFoundException>(
            () => fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None));
    }

    [Fact]
    public async Task AddImageAsync_WhenEmpty_ThrowsValidation()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        using var image = new MemoryStream();

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None));

        await fixture.MediaStorage.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddImageAsync_WhenTooLarge_ThrowsValidation()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        using var image = CreatePngStream(5 * 1024 * 1024 + 1);

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None));

        await fixture.MediaStorage.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddImageAsync_WhenNotPng_ThrowsValidation()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        // A JPEG-like header, not a PNG signature.
        using var image = new MemoryStream([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46]);

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Service.AddImageAsync(SellerId, AuctionId, image, CancellationToken.None));

        await fixture.MediaStorage.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveImageAsync_WithOwnImage_DeletesMediaBlobAndPublishes()
    {
        var fixture = new Fixture();
        var auction = fixture.AddAuction(CreateUpcomingAuction());
        var media = new Media { MediaId = 5, AuctionId = AuctionId, BlobId = "blob-5.png" };
        fixture.MediaRepository.GetByIdAsync(media.MediaId, Arg.Any<CancellationToken>()).Returns(media);

        await fixture.Service.RemoveImageAsync(SellerId, AuctionId, media.MediaId, CancellationToken.None);

        fixture.MediaRepository.Received(1).Delete(media);
        await fixture.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await fixture.MediaStorage.Received(1).DeleteAsync("blob-5.png", Arg.Any<CancellationToken>());
        fixture.EventStream.Received(1).Publish(AuctionEvents.Updated, auction.AuctionId);
    }

    [Fact]
    public async Task RemoveImageAsync_WhenNotSeller_ThrowsAndDeletesNothing()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => fixture.Service.RemoveImageAsync(OtherUserId, AuctionId, 5, CancellationToken.None));

        fixture.MediaRepository.DidNotReceive().Delete(Arg.Any<Media>());
        await fixture.MediaStorage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveImageAsync_WhenAuctionStarted_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateStartedAuction());

        await Assert.ThrowsAsync<ConflictException>(
            () => fixture.Service.RemoveImageAsync(SellerId, AuctionId, 5, CancellationToken.None));

        fixture.MediaRepository.DidNotReceive().Delete(Arg.Any<Media>());
    }

    [Fact]
    public async Task RemoveImageAsync_WhenImageMissing_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        fixture.MediaRepository.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns((Media?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => fixture.Service.RemoveImageAsync(SellerId, AuctionId, 5, CancellationToken.None));

        fixture.MediaRepository.DidNotReceive().Delete(Arg.Any<Media>());
    }

    [Fact]
    public async Task RemoveImageAsync_WhenImageBelongsToAnotherAuction_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.AddAuction(CreateUpcomingAuction());
        var media = new Media { MediaId = 5, AuctionId = AuctionId + 1, BlobId = "blob-5.png" };
        fixture.MediaRepository.GetByIdAsync(media.MediaId, Arg.Any<CancellationToken>()).Returns(media);

        await Assert.ThrowsAsync<NotFoundException>(
            () => fixture.Service.RemoveImageAsync(SellerId, AuctionId, media.MediaId, CancellationToken.None));

        fixture.MediaRepository.DidNotReceive().Delete(Arg.Any<Media>());
        await fixture.MediaStorage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WithWinner_TakesHoldAndPaysSeller()
    {
        var fixture = new Fixture();
        var auction = fixture.AddExpiredAuction();
        AddBid(auction, BuyerId, 200);

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(BuyerId, 0, -210, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(SellerId, 200, 0, Arg.Any<CancellationToken>());
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WithDeletedSeller_RefundsWinner()
    {
        var fixture = new Fixture();
        var auction = fixture.AddExpiredAuction();
        auction.SellerUserId = null;
        AddBid(auction, BuyerId, 200);

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(BuyerId, 210, -210, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WithDeletedWinner_StillPaysSeller()
    {
        var fixture = new Fixture();
        var auction = fixture.AddExpiredAuction();
        AddBid(auction, null, 200);

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(SellerId, 200, 0, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WithNoBids_SettlesWithoutMovingMoney()
    {
        var fixture = new Fixture();
        var auction = fixture.AddExpiredAuction();

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        await fixture.UserRepository.DidNotReceive().TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_LocksBeforeLoading()
    {
        var fixture = new Fixture();
        fixture.AddExpiredAuction();

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        Received.InOrder(() =>
        {
            fixture.AuctionRepository.GetExpiredOpenIdsAsync(Now, Arg.Any<int>(), Arg.Any<CancellationToken>());
            fixture.AuctionRepository.LockAsync(AuctionId, Arg.Any<CancellationToken>());
            fixture.AuctionRepository.GetByIdAsync(AuctionId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WhenOneSaveFails_StillSettlesTheNext()
    {
        var fixture = new Fixture();
        fixture.AddExpiredAuction();
        var next = fixture.AddSecondExpiredAuction();
        AddBid(next, BuyerId, 200);
        fixture.FailFirstSave();

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(BuyerId, 0, -210, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(SellerId, 200, 0, Arg.Any<CancellationToken>());
        Assert.Equal(Now, next.SettledAt);
        fixture.EventStream.DidNotReceive().Publish(AuctionEvents.Closed, AuctionId);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, SecondAuctionId);
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WhenOneSaveFails_ClearsChangesBeforeTheNext()
    {
        var fixture = new Fixture();
        fixture.AddExpiredAuction();
        fixture.AddSecondExpiredAuction();
        fixture.FailFirstSave();

        await fixture.Service.FinalizeExpiredAuctionsAsync(CancellationToken.None);

        Received.InOrder(() =>
        {
            fixture.UnitOfWork.ExecuteInTransactionAsync(
                Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
            fixture.UnitOfWork.ClearChanges();
            fixture.UnitOfWork.ExecuteInTransactionAsync(
                Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task FinalizeExpiredAuctionsAsync_WhenShutdownCancels_StopsTheLoop()
    {
        var fixture = new Fixture();
        fixture.AddExpiredAuction();
        fixture.AddSecondExpiredAuction();
        using var shutdown = new CancellationTokenSource();
        fixture.UnitOfWork
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                shutdown.Cancel();
                return Task.FromCanceled(shutdown.Token);
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            fixture.Service.FinalizeExpiredAuctionsAsync(shutdown.Token));

        await fixture.UnitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
        fixture.UnitOfWork.DidNotReceive().ClearChanges();
        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    [Fact]
    public async Task TerminateAsync_WithBids_RefundsOnlyTheLeader()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, OtherUserId, 150);
        AddBid(auction, BuyerId, 200);

        await fixture.Service.TerminateAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(BuyerId, 210, -210, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.Cancellation);
        Assert.False(auction.EarlyCompletion);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Cancelled, AuctionId);
    }

    [Fact]
    public async Task TerminateAsync_WithNoBids_SettlesWithoutMovingMoney()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();

        await fixture.Service.TerminateAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.DidNotReceive().TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.Cancellation);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Cancelled, AuctionId);
    }

    [Fact]
    public async Task TerminateAsync_WithDeletedLeader_SettlesWithoutMovingMoney()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, null, 200);

        await fixture.Service.TerminateAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.DidNotReceive().TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.Cancellation);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Cancelled, AuctionId);
    }

    [Fact]
    public async Task CloseEarlyAsync_WithBids_TakesWinnerHoldAndPaysSeller()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, OtherUserId, 150);
        AddBid(auction, BuyerId, 200);

        await fixture.Service.CloseEarlyAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(BuyerId, 0, -210, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(SellerId, 200, 0, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(2).TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.EarlyCompletion);
        Assert.False(auction.Cancellation);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task CloseEarlyAsync_WithNoBids_SettlesWithoutMovingMoney()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();

        await fixture.Service.CloseEarlyAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.DidNotReceive().TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.EarlyCompletion);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Fact]
    public async Task CloseEarlyAsync_WithDeletedLeader_StillPaysSeller()
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, null, 200);

        await fixture.Service.CloseEarlyAsync(SellerId, AuctionId, CancellationToken.None);

        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(SellerId, 200, 0, Arg.Any<CancellationToken>());
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
        Assert.True(auction.EarlyCompletion);
        Assert.Equal(Now, auction.SettledAt);
        fixture.EventStream.Received(1).Publish(AuctionEvents.Closed, AuctionId);
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("close")]
    public async Task EndAuction_WhenAuctionDoesNotExist_ThrowsNotFound(string action)
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() => EndAuctionAsync(fixture, action));

        await fixture.AssertNoMoneyMovedOrPublished();
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("close")]
    public async Task EndAuction_WhenNotSeller_ThrowsForbidden(string action)
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, BuyerId, 200);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => EndAuctionAsync(fixture, action, OtherUserId));

        Assert.False(auction.Cancellation);
        Assert.False(auction.EarlyCompletion);
        Assert.Null(auction.SettledAt);
        await fixture.AssertNoMoneyMovedOrPublished();
    }

    [Theory]
    [InlineData("cancel", "upcoming")]
    [InlineData("cancel", "ended")]
    [InlineData("cancel", "cancelled")]
    [InlineData("cancel", "closed")]
    [InlineData("close", "upcoming")]
    [InlineData("close", "ended")]
    [InlineData("close", "cancelled")]
    [InlineData("close", "closed")]
    public async Task EndAuction_WhenNotActive_ThrowsConflict(string action, string state)
    {
        var fixture = new Fixture();
        var auction = fixture.AddActiveAuction();
        AddBid(auction, BuyerId, 200);
        SetState(auction, state);
        var cancelled = auction.Cancellation;
        var closedEarly = auction.EarlyCompletion;
        var settledAt = auction.SettledAt;

        await Assert.ThrowsAsync<ConflictException>(() => EndAuctionAsync(fixture, action));

        Assert.Equal(cancelled, auction.Cancellation);
        Assert.Equal(closedEarly, auction.EarlyCompletion);
        Assert.Equal(settledAt, auction.SettledAt);
        await fixture.AssertNoMoneyMovedOrPublished();
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("close")]
    public async Task EndAuction_LocksBeforeLoading(string action)
    {
        var fixture = new Fixture();
        fixture.AddActiveAuction();

        await EndAuctionAsync(fixture, action);

        Received.InOrder(() =>
        {
            fixture.AuctionRepository.LockAsync(AuctionId, Arg.Any<CancellationToken>());
            fixture.AuctionRepository.GetByIdAsync(AuctionId, Arg.Any<CancellationToken>());
        });
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("close")]
    public async Task EndAuction_WhenSaveFails_PublishesNoEvent(string action)
    {
        var fixture = new Fixture();
        fixture.AddActiveAuction();
        fixture.FailFirstSave();

        await Assert.ThrowsAsync<InvalidOperationException>(() => EndAuctionAsync(fixture, action));

        fixture.EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
    }

    private static Task EndAuctionAsync(Fixture fixture, string action, long userId = SellerId) =>
        action == "cancel"
            ? fixture.Service.TerminateAsync(userId, AuctionId, CancellationToken.None)
            : fixture.Service.CloseEarlyAsync(userId, AuctionId, CancellationToken.None);

    private static void SetState(Auction auction, string state)
    {
        switch (state)
        {
            case "upcoming":
                auction.StartDate = Now.AddMinutes(1);
                break;
            case "ended":
                auction.EndDate = Now;
                break;
            case "cancelled":
                auction.Cancellation = true;
                auction.SettledAt = Now.AddMinutes(-1);
                break;
            case "closed":
                auction.EarlyCompletion = true;
                auction.SettledAt = Now.AddMinutes(-1);
                break;
        }
    }

    private static void AddBid(Auction auction, long? buyerId, decimal amount) =>
        auction.Bids.Add(new Bid
        {
            AuctionId = auction.AuctionId,
            BuyerUserId = buyerId,
            Amount = amount,
            PlacedAt = Now.AddMinutes(-2),
        });

    private static MemoryStream CreatePngStream(int length = 64)
    {
        var bytes = new byte[length];
        // Valid PNG signature so format validation passes.
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        signature.CopyTo(bytes, 0);
        return new MemoryStream(bytes);
    }

    private static Auction CreateDraft() => new()
    {
        Title = "Oak table",
        Description = "A solid oak table.",
        StartDate = Now.AddHours(1),
        EndDate = Now.AddHours(2),
        StartingPrice = 100,
        MinIncrement = 10,
    };

    private static Auction CreateUpcomingAuction()
    {
        var auction = CreateDraft();
        auction.AuctionId = AuctionId;
        auction.SellerUserId = SellerId;
        return auction;
    }

    private static Auction CreateStartedAuction()
    {
        var auction = CreateUpcomingAuction();
        auction.StartDate = Now.AddHours(-1);
        return auction;
    }

    private sealed class Fixture
    {
        public IAuctionRepository AuctionRepository { get; } = Substitute.For<IAuctionRepository>();
        public IUserRepository UserRepository { get; } = Substitute.For<IUserRepository>();
        public ITagRepository TagRepository { get; } = Substitute.For<ITagRepository>();
        public IMediaRepository MediaRepository { get; } = Substitute.For<IMediaRepository>();
        public IMediaStorage MediaStorage { get; } = Substitute.For<IMediaStorage>();
        public IAuctionEventStream EventStream { get; } = Substitute.For<IAuctionEventStream>();
        public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();
        public AuctionService Service { get; }

        public Fixture()
        {
            var timeProvider = Substitute.For<TimeProvider>();
            timeProvider.GetUtcNow().Returns(FixedTime);

            TagRepository
                .GetByNamesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
                .Returns([]);
            UnitOfWork
                .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>()));
            AuctionRepository
                .When(repository => repository.Add(Arg.Any<Auction>()))
                .Do(call => call.Arg<Auction>().AuctionId = NewAuctionId);

            Service = new AuctionService(
                AuctionRepository,
                UserRepository,
                TagRepository,
                MediaRepository,
                MediaStorage,
                EventStream,
                UnitOfWork,
                timeProvider,
                NullLogger<AuctionService>.Instance);
        }

        public ApplicationUser AddSeller()
        {
            var seller = new ApplicationUser { Id = SellerId };
            UserRepository.GetByIdAsync(SellerId, Arg.Any<CancellationToken>()).Returns(seller);
            return seller;
        }

        public Auction AddAuction(Auction auction)
        {
            AuctionRepository.GetByIdAsync(AuctionId, Arg.Any<CancellationToken>()).Returns(auction);
            return auction;
        }

        public Auction AddActiveAuction()
        {
            UserRepository
                .TryAdjustFundsAsync(Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>())
                .Returns(true);
            return AddAuction(CreateStartedAuction());
        }

        public Auction AddExpiredAuction()
        {
            AuctionRepository
                .GetExpiredOpenIdsAsync(Now, Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns([AuctionId]);
            var auction = AddActiveAuction();
            auction.EndDate = Now.AddMinutes(-1);
            return auction;
        }

        public Auction AddSecondExpiredAuction()
        {
            var auction = CreateStartedAuction();
            auction.AuctionId = SecondAuctionId;
            auction.EndDate = Now.AddMinutes(-1);
            AuctionRepository
                .GetExpiredOpenIdsAsync(Now, Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns([AuctionId, SecondAuctionId]);
            AuctionRepository.GetByIdAsync(SecondAuctionId, Arg.Any<CancellationToken>()).Returns(auction);
            return auction;
        }

        public void FailFirstSave()
        {
            var alreadyFailed = false;
            UnitOfWork
                .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
                .Returns(async call =>
                {
                    await call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>());
                    if (alreadyFailed)
                        return;

                    alreadyFailed = true;
                    throw new InvalidOperationException("Save failed.");
                });
        }

        public async Task AssertNoMoneyMovedOrPublished()
        {
            await UserRepository.DidNotReceive().TryAdjustFundsAsync(
                Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>());
            EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
        }

        public async Task AssertNothingChanged()
        {
            await TagRepository.DidNotReceive()
                .AddMissingAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>());
            EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
        }

        public async Task AssertNothingDeleted()
        {
            AuctionRepository.DidNotReceive().Delete(Arg.Any<Auction>());
            await UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
            await MediaStorage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
            EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
        }

        public async Task AssertNothingSaved()
        {
            AuctionRepository.DidNotReceive().Add(Arg.Any<Auction>());
            await TagRepository.DidNotReceive()
                .AddMissingAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>());
            await UnitOfWork.DidNotReceive()
                .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
            EventStream.DidNotReceive().Publish(Arg.Any<string>(), Arg.Any<long>());
        }
    }
}
