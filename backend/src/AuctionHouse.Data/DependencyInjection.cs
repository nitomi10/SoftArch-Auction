using Amazon.S3;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Mocks;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Services;
using AuctionHouse.Data.Ai;
using AuctionHouse.Data.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AuctionHouse.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddDataLayer(
        this IServiceCollection services,
        IConfigurationManager configuration,
        bool useInMemoryDatabase = false)
    {
        // The in-memory database backs Identity when the API runs with mock services.
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (useInMemoryDatabase)
                options.UseInMemoryDatabase("AuctionHouse");
            else
                options.UseNpgsql(configuration.GetConnectionString("AuctionHouse")!);
        });

        services
            .AddIdentityCore<ApplicationUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 12;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager();

        services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddApplicationCookie();

        services.AddAuthorization();

        services.AddScoped<IAuctionRepository, AuctionRepository>();
        services.AddScoped<IBidRepository, BidRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<IExternalPaymentRepository, ExternalPaymentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IMediaStorage, MediaStorage>();
        services.AddSingleton<IAuctionEventStream, AuctionEventStream>();
        services.AddHostedService<AuctionClosingWorker>();

        services.AddDefaultAWSOptions(configuration.GetAWSOptions());
        services.AddAWSService<IAmazonS3>();

        return services;
    }

    // A key wins even in mock mode, so the real AI also runs in the database-free dev stack.
    public static IServiceCollection AddAiGenerator(
        this IServiceCollection services,
        IConfiguration configuration,
        bool useMocks)
    {
        var options = configuration.GetSection("Ai").Get<AiOptions>() ?? new AiOptions();

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            // Fail at startup instead of on the first suggestion.
            if (string.IsNullOrWhiteSpace(options.BaseUrl) || string.IsNullOrWhiteSpace(options.Model) || options.TimeoutSeconds <= 0)
                throw new InvalidOperationException("Set Ai:BaseUrl, Ai:Model and Ai:TimeoutSeconds in appsettings.json.");

            services.AddSingleton(options);
            services.AddSingleton<IAiDescriptionGenerator, OpenRouterDescriptionGenerator>();
        }
        else if (useMocks)
        {
            services.AddSingleton<IAiDescriptionGenerator, MockAiDescriptionGenerator>();
        }

        return services;
    }
}
