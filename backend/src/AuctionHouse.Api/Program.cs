using AuctionHouse.Api.Data;
using AuctionHouse.Api.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var dbHost = builder.Configuration["DB_HOST"] ?? "localhost";
var dbPort = ushort.TryParse(builder.Configuration["DB_PORT"], out var port) ? port : 5432;
var dbName = builder.Configuration["DB_NAME"] ?? "postgres";
var dbUser = builder.Configuration["DB_USER"] ?? "postgres";
var dbPass = builder.Configuration["DB_PASSWORD"] ?? throw new InvalidOperationException("Database password is not configured");

var npgsqlBuilder = new NpgsqlConnectionStringBuilder()
{
    Host = dbHost,
    Port = dbPort,
    Database = dbName,
    Username = dbUser,
    Password = dbPass
};

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseNpgsql(npgsqlBuilder.ConnectionString));

builder.Services.AddControllers();
builder.Services.AddDbContext<AuctionHouseDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("AuctionHouse")));
builder.Services.AddOpenApi();

builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUi(options =>
    {
        options.DocumentPath = "/openapi/v1.json";
    });
}

app.MapIdentityApi<ApplicationUser>();
app.MapPost("/logout", async (SignInManager<ApplicationUser> signInManager, [FromBody] object empty) =>
{
    if (empty != null)
    {
        await signInManager.SignOutAsync();
        return Results.Ok();
    }
    return Results.Unauthorized();
}).RequireAuthorization();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
