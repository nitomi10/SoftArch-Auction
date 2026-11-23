using System.Text.Json;
using System.Text.Json.Serialization;
using AuctionHouse.Api.Middleware;
using AuctionHouse.Business;
using AuctionHouse.Business.Mocks;
using AuctionHouse.Data;

var builder = WebApplication.CreateBuilder(args);

// UseMockServices=true runs without PostgreSQL or object storage: Identity uses an in-memory
// database and the business services are replaced by in-memory mocks. Set via environment variable.
var useMocks = builder.Configuration.GetValue<bool>("UseMockServices");
builder.Services.AddDataLayer(builder.Configuration, useInMemoryDatabase: useMocks);
builder.Services.AddBusinessLayer(useMocks);
builder.Services.AddAiGenerator(builder.Configuration, useMocks);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddOpenApi();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "auctionhouse.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    // Lax by default (works when the frontend is on the same origin).
    // Set Cookie__SameSite to override.
    o.Cookie.SameSite = builder.Configuration.GetValue("Cookie:SameSite", SameSiteMode.Lax);
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.SlidingExpiration = true;

    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// CORS is only needed when the browser talks to the API cross-origin (e.g., frontend dev server).
// In production, nginx serves everything same-origin, so Cors__AllowedOrigins is left unset.
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (corsOrigins.Length > 0)
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var app = builder.Build();

if (useMocks)
    await MockState.SeedAccountsAsync(app.Services);

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUi(options =>
    {
        options.DocumentPath = "/openapi/v1.json";
    });
}

if (corsOrigins.Length > 0)
    app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
