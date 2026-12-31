using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the forgot-password route per client address, counted in a fixed window with the numbers of the setting
/// <c>RateLimits:ForgotPassword</c>.
/// </summary>
internal sealed class ForgotPasswordLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="ForgotPasswordLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the four limits.</param>
    public ForgotPasswordLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.ForgotPassword)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "forgot-password";
}
