using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class ExternalPaymentRepository : IExternalPaymentRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ExternalPaymentRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ExternalPayment>> GetByUserAsync(
        long userId,
        CancellationToken cancellationToken) =>
        await _dbContext.ExternalPayments.AsNoTracking()
            .Where(payment => payment.UserId == userId)
            .OrderByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.PaymentId)
            .ToListAsync(cancellationToken);

    public void Add(ExternalPayment payment) => _dbContext.ExternalPayments.Add(payment);
}
