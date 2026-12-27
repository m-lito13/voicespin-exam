using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TicketService.Api.Common;

internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // The client disconnected or the request was cancelled; there is no one to write a response to.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var (status, title, detail) = Map(exception);

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogWarning(exception, "Request failed with {StatusCode}", status);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail }
        });
    }

    private static (int Status, string Title, string Detail) Map(Exception exception) => exception switch
    {
        NotImplementedException =>
            (StatusCodes.Status501NotImplemented, "Not Implemented", "This endpoint is not yet implemented."),
        ArgumentException or FormatException =>
            (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
        KeyNotFoundException =>
            (StatusCodes.Status404NotFound, "Not Found", exception.Message),
        UnauthorizedAccessException =>
            (StatusCodes.Status403Forbidden, "Forbidden", "You do not have permission to perform this action."),
        InvalidOperationException =>
            (StatusCodes.Status409Conflict, "Conflict", exception.Message),
        TimeoutException =>
            (StatusCodes.Status504GatewayTimeout, "Timeout", "The request took too long to complete."),
        _ =>
            (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
    };
}
