using AuctionHouse.Business.Mocks;
using AuctionHouse.Business.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AuctionHouse.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services, bool useMocks = false)
    {
        if (useMocks)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<MockState>();
            services.AddScoped<IAuctionService, MockAuctionService>();
            services.AddScoped<IBidService, MockBidService>();
            services.AddScoped<IUserService, MockUserService>();
            services.AddSingleton<IAiDescriptionGenerator, MockAiDescriptionGenerator>();
        }
        else
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<IAuctionService, AuctionService>();
            services.AddScoped<IBidService, BidService>();
            services.AddScoped<IUserService, UserService>();
        }

        return services;
    }
}
