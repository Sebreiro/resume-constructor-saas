using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the route that sends the verification e-mail again per client address, counted in a fixed
/// window with the numbers of the setting <c>RateLimits:ResendVerification</c>.
/// </summary>
internal sealed class ResendVerificationLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="ResendVerificationLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the four limits.</param>
    public ResendVerificationLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.ResendVerification)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "resend-verification";
}
