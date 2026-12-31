using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the sign-up with Google, per client address, counted in a fixed window with the numbers of the
/// setting <c>RateLimits:GoogleSignUp</c>.
/// </summary>
internal sealed class GoogleSignUpLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignUpLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    public GoogleSignUpLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.GoogleSignUp)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "google-sign-up";
}
