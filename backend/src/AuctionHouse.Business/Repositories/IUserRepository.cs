using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IUserRepository
{
    Task<ApplicationUser?> GetByIdAsync(long userId, CancellationToken cancellationToken);

    void Update(ApplicationUser user);

    void Delete(ApplicationUser user);
}
