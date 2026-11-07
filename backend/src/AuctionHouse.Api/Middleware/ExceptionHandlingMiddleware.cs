namespace AuctionHouse.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
    }

    public Task InvokeAsync(HttpContext context) =>
        throw new NotImplementedException();
}
