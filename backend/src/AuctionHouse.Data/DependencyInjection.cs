using Amazon.Extensions.NETCore.Setup;
using Amazon.Runtime;
using Amazon.S3;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Services;
using AuctionHouse.Data.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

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

        services.AddDefaultAWSOptions(configuration.GetAWSOptions());
        services.AddAWSService<IAmazonS3>();

        return services;
    }
}
