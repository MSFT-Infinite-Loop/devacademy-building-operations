using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace InfiniteLoop.Api.Modules.Auth;

/// <summary>Provisional values from the authentication ADR table; the team still confirms them (SEC-12).</summary>
public sealed class SignInRateLimitOptions
{
    public const string SectionName = "Auth:RateLimit:SignIn";

    /// <summary>Attempts per window from one address for one account (one source guessing one account).</summary>
    public int PairPermitLimit { get; set; } = 5;

    /// <summary>Attempts per window from one address for any account (one source trying many accounts).</summary>
    public int AddressPermitLimit { get; set; } = 20;

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>
/// Two in-memory limiters for the sign-in endpoint. Counters live in this process, so the limits apply per API replica and the
/// effective ceiling grows with the replica count; only the account lockout is shared (see the authentication ADR).
/// The username is only ever used as a hash, so no account name is held in the limiter.
/// </summary>
public sealed class SignInRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> pairLimiter;
    private readonly PartitionedRateLimiter<string> addressLimiter;

    public SignInRateLimiter(IOptions<SignInRateLimitOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = options.Value;
        pairLimiter = Create(settings.PairPermitLimit, settings.Window);
        addressLimiter = Create(settings.AddressPermitLimit, settings.Window);
    }

    /// <summary>Returns how long to wait when the address is over its limit, or <see langword="null"/> when the attempt may go on.</summary>
    public TimeSpan? TryAcquireAddress(string address) => Acquire(addressLimiter, address);

    public TimeSpan? TryAcquirePair(string address, string email) => Acquire(pairLimiter, $"{address}|{Fingerprint(email)}");

    public void Dispose()
    {
        pairLimiter.Dispose();
        addressLimiter.Dispose();
    }

    private static PartitionedRateLimiter<string> Create(int permitLimit, TimeSpan window) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    private static TimeSpan? Acquire(PartitionedRateLimiter<string> limiter, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
        if (lease.IsAcquired)
        {
            return null;
        }

        var wait = lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : TimeSpan.FromSeconds(1);
        return TimeSpan.FromSeconds(Math.Max(1, Math.Ceiling(wait.TotalSeconds)));
    }

    private static string Fingerprint(string email) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())))[..32];
}
