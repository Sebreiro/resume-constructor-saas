using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the route that uses a verification link per client address, counted in a fixed window. It takes
/// its numbers from the setting <c>RateLimits:ResendVerification</c>, the limit of the route that sends such a
/// link, and counts on its own: the two routes do not share their permits.
/// </summary>
internal sealed class VerifyEmailLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="VerifyEmailLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    public VerifyEmailLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.ResendVerification)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "verify-email";
}
