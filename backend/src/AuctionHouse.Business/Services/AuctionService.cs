using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Rules;
using Microsoft.Extensions.Logging;

namespace AuctionHouse.Business.Services;

public sealed class AuctionService : IAuctionService
{
    private const int ExpiredAuctionBatchSize = 100;

    private readonly IAuctionRepository _auctionRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly IMediaStorage _mediaStorage;
    private readonly IAuctionEventStream _eventStream;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuctionService> _logger;

    public AuctionService(
        IAuctionRepository auctionRepository,
        IUserRepository userRepository,
        ITagRepository tagRepository,
        IMediaRepository mediaRepository,
        IMediaStorage mediaStorage,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<AuctionService> logger)
    {
        _auctionRepository = auctionRepository;
        _userRepository = userRepository;
        _tagRepository = tagRepository;
        _mediaRepository = mediaRepository;
        _mediaStorage = mediaStorage;
        _eventStream = eventStream;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<IReadOnlyList<Auction>> SearchAsync(AuctionQuery query, CancellationToken cancellationToken)
    {
        var cleanQuery = query with { Tags = ListingRules.CleanTags(query.Tags) };
        if (HasNullCharacter(cleanQuery.Text) || cleanQuery.Tags.Any(HasNullCharacter))
            throw new ValidationException("The search contains an invalid character.");

        return _auctionRepository.SearchAsync(cleanQuery, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken) =>
        _auctionRepository.GetByIdAsync(auctionId, cancellationToken);

    public async Task<Auction> CreateAsync(
        long sellerUserId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken)
    {
        Validate(draft, tags, _timeProvider.GetUtcNow().UtcDateTime);
        var seller = await _userRepository.GetByIdAsync(sellerUserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        draft.SellerUserId = sellerUserId;
        draft.Seller = seller;

        // Tags are written immediately, so they share the auction's transaction.
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await ReplaceTagsAsync(draft, tags, ct);
            _auctionRepository.Add(draft);
        }, cancellationToken);

        _eventStream.Publish(AuctionEvents.Created, draft.AuctionId);
        return draft;
    }

    public async Task<Auction> UpdateAsync(
        long sellerUserId,
        long auctionId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken)
    {
        Auction auction = null!;

        // Loaded after the lock so a waiting edit can't save over newer values.
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _auctionRepository.LockAsync(auctionId, ct);
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            auction = await GetEditableAsync(sellerUserId, auctionId, now, ct);
            if (auction.Bids.Count > 0)
                throw new ConflictException("Auctions can only be changed before they start.");

            Validate(draft, tags, now);
            CopyEditableFields(draft, auction);
            await ReplaceTagsAsync(auction, tags, ct);
        }, cancellationToken);

        _eventStream.Publish(AuctionEvents.Updated, auctionId);
        return auction;
    }

    public async Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var auction = await GetEditableAsync(sellerUserId, auctionId, now, cancellationToken);
        if (auction.Bids.Count > 0)
            throw new ConflictException("Auctions with bids cannot be deleted.");

        var blobIds = auction.Media.Select(media => media.BlobId).ToList();
        _auctionRepository.Delete(auction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Blobs can't be rolled back, so they go only after the database delete succeeds.
        await DeleteBlobsAsync(auctionId, blobIds);

        _eventStream.Publish(AuctionEvents.Deleted, auctionId);
    }

    public async Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var auction = await LockActiveAuctionAsync(sellerUserId, auctionId, ct);
            await RefundLeaderAsync(auction, ct);

            auction.Cancellation = true;
            auction.SettledAt = _timeProvider.GetUtcNow().UtcDateTime;
        }, cancellationToken);

        _eventStream.Publish(AuctionEvents.Cancelled, auctionId);
    }

    public async Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var auction = await LockActiveAuctionAsync(sellerUserId, auctionId, ct);
            await PayOutWinnerAsync(auction, ct);

            auction.EarlyCompletion = true;
            auction.SettledAt = _timeProvider.GetUtcNow().UtcDateTime;
        }, cancellationToken);

        _eventStream.Publish(AuctionEvents.Closed, auctionId);
    }

    public Task<IReadOnlyList<Auction>> GetBySellerAsync(long sellerUserId, CancellationToken cancellationToken) =>
        _auctionRepository.GetBySellerAsync(sellerUserId, cancellationToken);

    public Task<IReadOnlyList<Auction>> GetByBidderAsync(long bidderUserId, CancellationToken cancellationToken) =>
        _auctionRepository.GetByBidderAsync(bidderUserId, cancellationToken);

    public async Task PrepareForUserDeletionAsync(long userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var bidderAuctions = await _auctionRepository.GetByBidderAsync(userId, cancellationToken);
        if (bidderAuctions.Any(auction => auction.GetStatus(now) == AuctionStatus.Active))
            throw new ConflictException("Your account cannot be deleted while you have bids on active auctions.");

        var sellerAuctions = await _auctionRepository.GetBySellerAsync(userId, cancellationToken);
        var deletedAuctionIds = new List<long>();
        var cancelledAuctionIds = new List<long>();
        foreach (var auction in sellerAuctions)
        {
            switch (auction.GetStatus(now))
            {
                case AuctionStatus.Upcoming:
                    _auctionRepository.Delete(auction);
                    deletedAuctionIds.Add(auction.AuctionId);
                    break;
                case AuctionStatus.Active:
                    if (auction.Leader is { } leader)
                    {
                        var leaderUserId = leader.BuyerUserId
                            ?? throw new InvalidOperationException("The leading bid has no buyer.");
                        var reserved = leader.Amount + Math.Ceiling(leader.Amount * 0.05m);
                        if (!await _userRepository.TryAdjustFundsAsync(
                                leaderUserId, reserved, -reserved, cancellationToken))
                        {
                            if (await _userRepository.GetByIdAsync(leaderUserId, cancellationToken) is null)
                                throw new InvalidOperationException("The leading bidder no longer exists.");
                            throw new InvalidOperationException("The leading bidder's held balance is below the reserved bid amount.");
                        }
                    }

                    auction.Cancellation = true;
                    _auctionRepository.Update(auction);
                    cancelledAuctionIds.Add(auction.AuctionId);
                    break;
            }
        }

        foreach (var auctionId in deletedAuctionIds)
            _eventStream.Publish(AuctionEvents.Deleted, auctionId);
        foreach (var auctionId in cancelledAuctionIds)
            _eventStream.Publish(AuctionEvents.Cancelled, auctionId);
    }

    public async Task<Media> AddImageAsync(
        long sellerUserId,
        long auctionId,
        Stream image,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var auction = await GetEditableAsync(sellerUserId, auctionId, now, cancellationToken);

        await ValidateImageAsync(image, cancellationToken);

        var blobId = await _mediaStorage.SaveAsync(image, cancellationToken);
        var media = new Media { AuctionId = auction.AuctionId, BlobId = blobId };
        _mediaRepository.Add(media);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _eventStream.Publish(AuctionEvents.Updated, auction.AuctionId);

        return media;
    }

    public async Task RemoveImageAsync(
        long sellerUserId,
        long auctionId,
        long imageId,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var auction = await GetEditableAsync(sellerUserId, auctionId, now, cancellationToken);

        var media = await _mediaRepository.GetByIdAsync(imageId, cancellationToken);

        // Treat an image that belongs to another auction as missing: don't confirm it exists to a non-owner.
        if (media is null || media.AuctionId != auctionId)
            throw new NotFoundException("Image not found.");

        _mediaRepository.Delete(media);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The database row is already gone, so a cancelled request must not skip the blob delete.
        await _mediaStorage.DeleteAsync(media.BlobId, CancellationToken.None);

        _eventStream.Publish(AuctionEvents.Updated, auction.AuctionId);
    }

    public async Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expiredAuctionIds = await _auctionRepository.GetExpiredOpenIdsAsync(
            now,
            ExpiredAuctionBatchSize,
            cancellationToken);

        foreach (var auctionId in expiredAuctionIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await TryFinalizeAsync(auctionId, now, cancellationToken))
                _eventStream.Publish(AuctionEvents.Closed, auctionId);
        }
    }

    private async Task<bool> TryFinalizeAsync(long auctionId, DateTime now, CancellationToken cancellationToken)
    {
        var finalized = false;
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(
                async ct => finalized = await SettleIfExpiredAsync(auctionId, now, ct),
                cancellationToken);
            return finalized;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Could not finalize auction {AuctionId}.", auctionId);
            // The failed entities stay tracked, so the next auction's save would retry them.
            _unitOfWork.ClearChanges();
            return false;
        }
    }

    private async Task<bool> SettleIfExpiredAsync(long auctionId, DateTime now, CancellationToken cancellationToken)
    {
        // Locked before loading so this can't act on a stale, unsettled copy.
        await _auctionRepository.LockAsync(auctionId, cancellationToken);
        var auction = await _auctionRepository.GetByIdAsync(auctionId, cancellationToken);
        if (auction is null
            || auction.SettledAt is not null
            || auction.Cancellation
            || auction.EarlyCompletion
            || auction.EndDate > now)
            return false;

        await PayOutWinnerAsync(auction, cancellationToken);

        auction.SettledAt = now;
        return true;
    }

    private async Task<Auction> LockActiveAuctionAsync(
        long sellerUserId,
        long auctionId,
        CancellationToken cancellationToken)
    {
        await _auctionRepository.LockAsync(auctionId, cancellationToken);
        var auction = await _auctionRepository.GetByIdAsync(auctionId, cancellationToken)
            ?? throw new NotFoundException("Auction not found.");
        if (auction.SellerUserId != sellerUserId)
            throw new UnauthorizedAccessException("Only the seller can change this auction.");

        // Read after the lock because the wait can outlast the auction's end time.
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (auction.GetStatus(now) != AuctionStatus.Active)
            throw new ConflictException("Only active auctions can be closed or cancelled.");
        return auction;
    }

    private async Task RefundLeaderAsync(Auction auction, CancellationToken cancellationToken)
    {
        var leader = auction.Leader;
        if (leader?.BuyerUserId is not { } buyerUserId)
            return;

        var reserved = AuctionFinancialRules.ReservedAmount(leader.Amount);
        if (!await _userRepository.TryAdjustFundsAsync(buyerUserId, reserved, -reserved, cancellationToken))
            throw new InvalidOperationException(
                $"Leading bidder {buyerUserId} for auction {auction.AuctionId} could not be refunded.");
    }

    private async Task PayOutWinnerAsync(Auction auction, CancellationToken cancellationToken)
    {
        if (auction.Leader is not { } leader)
            return;

        var auctionId = auction.AuctionId;
        var reserved = AuctionFinancialRules.ReservedAmount(leader.Amount);
        var sellerDeleted = auction.SellerUserId is null;

        if (leader.BuyerUserId is { } buyerUserId
            && !await _userRepository.TryAdjustFundsAsync(
                buyerUserId,
                sellerDeleted ? reserved : 0,
                -reserved,
                cancellationToken))
        {
            if (await _userRepository.GetByIdAsync(buyerUserId, cancellationToken) is null)
                throw new InvalidOperationException(
                    $"Winning bidder {buyerUserId} for auction {auctionId} was not found.");
            throw new InvalidOperationException(
                $"Winning bidder {buyerUserId} for auction {auctionId} has insufficient held funds.");
        }

        if (auction.SellerUserId is { } sellerUserId
            && !await _userRepository.TryAdjustFundsAsync(
                sellerUserId,
                leader.Amount,
                0,
                cancellationToken))
            throw new InvalidOperationException(
                $"Seller {sellerUserId} for auction {auctionId} could not be credited.");
    }

    private async Task<Auction> GetEditableAsync(
        long sellerUserId,
        long auctionId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var auction = await _auctionRepository.GetByIdAsync(auctionId, cancellationToken)
            ?? throw new NotFoundException("Auction not found.");
        if (auction.SellerUserId != sellerUserId)
            throw new UnauthorizedAccessException("Only the seller can change this auction.");
        if (auction.GetStatus(now) != AuctionStatus.Upcoming)
            throw new ConflictException("Auctions can only be changed before they start.");
        return auction;
    }

    // The auction is already gone, so a failed or cancelled cleanup must not fail the request.
    private async Task DeleteBlobsAsync(long auctionId, IReadOnlyList<string> blobIds)
    {
        foreach (var blobId in blobIds)
        {
            try
            {
                await _mediaStorage.DeleteAsync(blobId, CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not delete blob {BlobId} of auction {AuctionId}.", blobId, auctionId);
            }
        }
    }

    private static void CopyEditableFields(Auction draft, Auction auction)
    {
        auction.Title = draft.Title;
        auction.Description = draft.Description;
        auction.StartingPrice = draft.StartingPrice;
        auction.MinIncrement = draft.MinIncrement;
        auction.StartDate = draft.StartDate;
        auction.EndDate = draft.EndDate;
    }

    private const int MaxImageBytes = 5 * 1024 * 1024;

    // MediaStorage stores every blob as image/png, so uploads are limited to real PNG files.
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // The stream must be seekable because it is rewound here so SaveAsync reads from the start.
    private static async Task ValidateImageAsync(Stream image, CancellationToken cancellationToken)
    {
        if (!image.CanSeek)
            throw new ValidationException("The image could not be read.");

        if (image.Length is 0 or > MaxImageBytes)
            throw new ValidationException("Images must be PNG files of at most 5 MB.");

        if (image.Length < PngSignature.Length)
            throw new ValidationException("Images must be PNG files of at most 5 MB.");

        var header = new byte[PngSignature.Length];
        image.Position = 0;
        await image.ReadExactlyAsync(header, cancellationToken);
        image.Position = 0;

        if (!header.AsSpan().SequenceEqual(PngSignature))
            throw new ValidationException("Images must be PNG files of at most 5 MB.");
    }

    private async Task ReplaceTagsAsync(Auction auction, IReadOnlyList<string> tags, CancellationToken cancellationToken)
    {
        var tagNames = ListingRules.CleanTags(tags);
        await _tagRepository.AddMissingAsync(tagNames, cancellationToken);
        var savedTags = await _tagRepository.GetByNamesAsync(tagNames, cancellationToken);
        var savedTagIds = savedTags.Select(tag => tag.TagId).ToHashSet();

        foreach (var link in auction.AuctionTags.Where(link => !savedTagIds.Contains(link.TagId)).ToList())
            auction.AuctionTags.Remove(link);

        var linkedTagIds = auction.AuctionTags.Select(link => link.TagId).ToHashSet();
        foreach (var tag in savedTags.Where(tag => !linkedTagIds.Contains(tag.TagId)))
            auction.AuctionTags.Add(new AuctionTag { Tag = tag });
    }

    private static void Validate(Auction draft, IReadOnlyList<string> tags, DateTime now)
    {
        if (!IsValidText(draft.Title, ListingRules.MaxTitleLength))
            throw new ValidationException($"The title must be 1 to {ListingRules.MaxTitleLength} characters.");
        if (!IsValidText(draft.Description, ListingRules.MaxDescriptionLength))
            throw new ValidationException($"The description must be 1 to {ListingRules.MaxDescriptionLength} characters.");
        if (!IsValidAmount(draft.StartingPrice) || !IsValidAmount(draft.MinIncrement))
            throw new ValidationException($"Prices must be whole HUF amounts from 1 to {ListingRules.MaxAmount:N0}.");
        if (draft.StartDate.Kind != DateTimeKind.Utc || draft.EndDate.Kind != DateTimeKind.Utc)
            throw new ValidationException("Start and end times must be in UTC.");
        if (draft.StartDate <= now || draft.EndDate <= draft.StartDate)
            throw new ValidationException("Choose a future start time and an end time after it.");
        if (!ListingRules.CleanTags(tags).All(IsValidStoredTag))
            throw new ValidationException(
                $"Tags can use letters, digits, spaces and hyphens, up to {ListingRules.MaxTagLength} characters.");
    }

    // Inner spaces collapse when normalized, so a valid tag can still be too long to store.
    private static bool IsValidStoredTag(string tag) =>
        tag.Length <= ListingRules.MaxStoredTagLength && ListingRules.IsValidTag(ListingRules.NormalizeTag(tag));

    private static bool IsValidText(string text, int maxLength) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= maxLength && !HasNullCharacter(text);

    // PostgreSQL text can't contain NUL, so it would otherwise fail as a 500.
    private static bool HasNullCharacter(string? text) =>
        text is not null && text.Contains('\0');

    private static bool IsValidAmount(decimal amount) =>
        amount is >= 1 and <= ListingRules.MaxAmount && amount == decimal.Truncate(amount);
}
