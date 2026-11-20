using System.Text.Json;
using System.Text.Json.Serialization;
using AuctionHouse.Api.Middleware;
using AuctionHouse.Business;
using AuctionHouse.Business.Mocks;
using AuctionHouse.Data;

var builder = WebApplication.CreateBuilder(args);

// UseMockServices=true (launch profile "mock") runs without PostgreSQL: Identity uses an in-memory
// database and the business services are replaced by in-memory mocks.
var useMocks = builder.Configuration.GetValue<bool>("UseMockServices");
builder.Services.AddDataLayer(builder.Configuration, useInMemoryDatabase: useMocks);
builder.Services.AddBusinessLayer(useMocks);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddOpenApi();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "auctionhouse.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.None; // TODO: change back to Lax when the frontend is served from a different domain than the API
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

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173")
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

app.UseCors();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
