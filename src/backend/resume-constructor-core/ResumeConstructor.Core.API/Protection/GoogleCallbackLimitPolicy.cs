using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the callback of a Google sign-in, the route the identity provider sends the browser back to, per
/// client address, counted in a fixed window with the numbers of the setting <c>RateLimits:GoogleCallback</c>.
/// </summary>
internal sealed class GoogleCallbackLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="GoogleCallbackLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    public GoogleCallbackLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.GoogleCallback)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "google-callback";
}
