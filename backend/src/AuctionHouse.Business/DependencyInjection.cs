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
        }
        else
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<IAuctionService, AuctionService>();
            services.AddScoped<IBidService, BidService>();
            services.AddScoped<IUserService, UserService>();
        }

        // The generator itself is chosen by AddAiGenerator in the Data layer; it may be missing.
        services.AddScoped<ListingSuggestionService>();

        return services;
    }
}
