using InfiniteLoop.Api.Infrastructure.Errors;

namespace InfiniteLoop.Api.Modules.Auth;

/// <summary>The antiforgery token is missing or invalid on a request that changes the session (HTTP 400).</summary>
public sealed class AntiforgeryInvalidException()
    : DomainException("The request could not be verified. Fetch a fresh token and try again.")
{
    public override int StatusCode => StatusCodes.Status400BadRequest;

    public override string Title => "The request could not be verified.";

    public override string ProblemType => "antiforgery-invalid";
}

/// <summary>The auth endpoints set Secure cookies, so they need an HTTPS request, directly or through a trusted proxy (HTTP 400).</summary>
public sealed class HttpsRequiredException()
    : DomainException("Reach the API over HTTPS, or through a trusted proxy that sets X-Forwarded-Proto: https.")
{
    public override int StatusCode => StatusCodes.Status400BadRequest;

    public override string Title => "HTTPS is required.";

    public override string ProblemType => "https-required";
}

/// <summary>
/// One failure for every reason a sign-in can be refused (unknown email, wrong password, locked or inactive account),
/// so the response gives no hint which condition applied (HTTP 401).
/// </summary>
public sealed class SignInFailedException()
    : DomainException("The email or password is not correct, or the account cannot sign in.")
{
    public override int StatusCode => StatusCodes.Status401Unauthorized;

    public override string Title => "Sign-in failed.";

    public override string ProblemType => "sign-in-failed";
}
