using System.Diagnostics;

namespace InfiniteLoop.Api.Infrastructure.Correlation;

public static class CorrelationIds
{
    public const string HeaderName = "X-Correlation-Id";

    private const string ItemKey = "InfiniteLoop.CorrelationId";

    public static string GetCorrelationId(this HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) && value is string id ? id : context.TraceIdentifier;

    internal static void SetCorrelationId(HttpContext context, string id) => context.Items[ItemKey] = id;

    internal static bool IsAcceptable(string? value) =>
        value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}

public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[CorrelationIds.HeaderName].FirstOrDefault();
        var id = CorrelationIds.IsAcceptable(supplied) ? supplied! : Guid.NewGuid().ToString("N");

        CorrelationIds.SetCorrelationId(context, id);
        Activity.Current?.SetTag("correlation.id", id);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIds.HeaderName] = id;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await next(context);
        }
    }
}
