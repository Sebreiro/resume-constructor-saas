using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the route that starts a Google sign-in, per client address, counted in a fixed window with the
/// numbers of the setting <c>RateLimits:GoogleStart</c>.
/// </summary>
internal sealed class GoogleStartLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="GoogleStartLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    public GoogleStartLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.GoogleStart)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "google-start";
}
