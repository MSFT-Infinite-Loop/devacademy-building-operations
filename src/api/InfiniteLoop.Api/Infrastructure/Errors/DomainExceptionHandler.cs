using Microsoft.AspNetCore.Diagnostics;

namespace InfiniteLoop.Api.Infrastructure.Errors;

internal sealed partial class DomainExceptionHandler(IProblemDetailsService problemDetails, ILogger<DomainExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domain)
        {
            return false;
        }

        LogRejected(domain.StatusCode, domain.ProblemType);
        httpContext.Response.StatusCode = domain.StatusCode;
        foreach (var (name, value) in domain.ResponseHeaders)
        {
            httpContext.Response.Headers[name] = value;
        }

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = domain.StatusCode,
                Title = domain.Title,
                Type = domain.ProblemType,
                Detail = domain.Message,
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request rejected with {StatusCode} ({ProblemType})")]
    private partial void LogRejected(int statusCode, string problemType);
}
