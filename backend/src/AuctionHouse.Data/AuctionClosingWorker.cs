using AuctionHouse.Business.Services;
using Microsoft.Extensions.Hosting;

namespace AuctionHouse.Data;

public sealed class AuctionClosingWorker : BackgroundService
{
    public AuctionClosingWorker(IAuctionService auctionService)
    {
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        throw new NotImplementedException();
}
