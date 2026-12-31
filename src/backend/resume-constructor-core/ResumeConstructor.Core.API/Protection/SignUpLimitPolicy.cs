using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the sign-up route per client address, counted in a fixed window with the numbers of the setting
/// <c>RateLimits:SignUp</c>.
/// </summary>
internal sealed class SignUpLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="SignUpLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the four limits.</param>
    public SignUpLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.SignUp)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "sign-up";
}
