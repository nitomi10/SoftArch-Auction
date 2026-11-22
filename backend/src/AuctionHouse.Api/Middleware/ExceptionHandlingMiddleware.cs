using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Exceptions;

namespace AuctionHouse.Api.Middleware;

/// <summary>Turns business exceptions into problem details; other exceptions propagate.</summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception) when (StatusCodeOf(exception) is { } status && !context.Response.HasStarted)
        {
            await Results.Problem(detail: exception.Message, statusCode: status).ExecuteAsync(context);
        }
    }

    private static int? StatusCodeOf(Exception exception) => exception switch
    {
        NotFoundException => StatusCodes.Status404NotFound,
        ValidationException => StatusCodes.Status422UnprocessableEntity,
        ConflictException => StatusCodes.Status409Conflict,
        UnauthorizedAccessException => StatusCodes.Status403Forbidden,
        AiUnavailableException => StatusCodes.Status503ServiceUnavailable,
        _ => null,
    };
}
