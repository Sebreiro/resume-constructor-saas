using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The health check of the identity provider. It reads one flag of the cache of the configuration of the
/// provider and asks the provider nothing, so a request to the health endpoint never causes a call:
/// <c>Healthy</c> when a configuration is held, and <c>Degraded</c> when none was loaded yet. The warm-up of
/// the host loads the configuration, and so does the first sign-in that needs it. The result has no
/// description, no exception and no data, so nothing of the provider or of the settings can leave the server
/// through the health report.
/// </summary>
internal sealed class GoogleHealthCheck : IHealthCheck
{
    /// <summary>Initializes a new instance of the <see cref="GoogleHealthCheck"/> class.</summary>
    /// <param name="cache">The cache of the configuration of the provider, whose flag the check reads.</param>
    public GoogleHealthCheck(ProviderConfigurationCache cache)
    {
        _cache = cache;
    }

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
    {
        HealthCheckResult result = _cache.IsLoaded ? HealthCheckResult.Healthy() : HealthCheckResult.Degraded();
        return Task.FromResult(result: result);
    }

    /// <summary>The name of the check in the health report.</summary>
    internal const string Name = "google";

    /// <summary>
    /// The tag of the check. Sign-in with a password works while the identity provider is away, so the check
    /// never makes the health endpoint answer <c>Unhealthy</c>.
    /// </summary>
    internal const string Tag = "non-critical";

    private readonly ProviderConfigurationCache _cache;
}
