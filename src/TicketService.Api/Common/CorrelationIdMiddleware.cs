namespace TicketService.Api.Common;

/// <summary>Establishes one correlation id per request - read from the X-Correlation-Id header if the
/// caller supplied one, otherwise generated as a new GUID - and attaches it to every log line emitted
/// while handling the request (including calls made further down in the Application layer, since
/// logging scopes flow implicitly through async calls). Echoed back as a response header so callers
/// can tie their own logs to ours.</summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";
    private const string ItemsKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context, ILogger<CorrelationIdMiddleware> logger)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var header)
            && Guid.TryParse(header, out var fromHeader)
                ? fromHeader
                : Guid.NewGuid();

        context.Items[ItemsKey] = correlationId;
        context.Response.Headers[HeaderName] = correlationId.ToString();

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }
}

public static class HttpContextCorrelationIdExtensions
{
    public static Guid GetCorrelationId(this HttpContext context) =>
        context.Items.TryGetValue("CorrelationId", out var value) && value is Guid id ? id : Guid.Empty;
}
