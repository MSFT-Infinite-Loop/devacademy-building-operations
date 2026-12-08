namespace InfiniteLoop.Api.Infrastructure.Errors;

/// <summary>
/// A business-rule failure. The message is authored for the caller and is returned as the ProblemDetails detail,
/// so it must never contain internal names, identifiers of records the caller cannot see, or personal data.
/// </summary>
public abstract class DomainException(string message) : Exception(message)
{
    public abstract int StatusCode { get; }

    public abstract string Title { get; }

    public abstract string ProblemType { get; }

    /// <summary>Headers the client needs to act on the failure, for example <c>Retry-After</c>.</summary>
    public virtual IReadOnlyDictionary<string, string> ResponseHeaders { get; } = new Dictionary<string, string>();
}

/// <summary>The request conflicts with the current state of the resource (HTTP 409).</summary>
public sealed class DomainConflictException(string message) : DomainException(message)
{
    public override int StatusCode => StatusCodes.Status409Conflict;

    public override string Title => "The request conflicts with the current state.";

    public override string ProblemType => "conflict";
}

/// <summary>The request is well formed but breaks a business rule (HTTP 422).</summary>
public sealed class DomainRuleViolationException(string message) : DomainException(message)
{
    public override int StatusCode => StatusCodes.Status422UnprocessableEntity;

    public override string Title => "The request breaks a business rule.";

    public override string ProblemType => "domain-rule";
}
