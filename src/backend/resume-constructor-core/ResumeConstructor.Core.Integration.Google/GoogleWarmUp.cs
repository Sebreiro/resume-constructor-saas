using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// Loads the configuration of the identity provider once, right after the host started: by then the server
/// listens, so a host whose provider is its own stand-in can reach it. The health check reads
/// <c>Healthy</c> from the first request on, and the first sign-in does not wait for the load. The load is
/// bounded to five seconds on the clock of the host, which is shorter than the timeout of the HTTP client. It
/// never fails the start: a provider that cannot be reached is one warning of the cache, a load that does not
/// end in its bound is one warning of this class, and the host starts either way and reads <c>Degraded</c>
/// until a later load succeeds. A host that is stopped during the load ends it without a log line.
/// </summary>
internal sealed class GoogleWarmUp : IHostedLifecycleService
{
    /// <summary>Initializes a new instance of the <see cref="GoogleWarmUp"/> class.</summary>
    /// <param name="cache">The cache that loads and keeps the configuration of the provider.</param>
    /// <param name="lifetime">The lifetime of the host, which says when the host is stopping.</param>
    /// <param name="timeProvider">The clock the bound of the load is measured on.</param>
    /// <param name="logger">The logger that gets the warning of a load that did not end.</param>
    public GoogleWarmUp(
            ProviderConfigurationCache cache,
            IHostApplicationLifetime lifetime,
            TimeProvider timeProvider,
            ILogger<GoogleWarmUp> logger)
    {
        _cache = cache;
        _lifetime = lifetime;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        CancellationToken stopping = _lifetime.ApplicationStopping;
        using var bound = new CancellationTokenSource(delay: _bound, timeProvider: _timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
                tokens: [bound.Token, cancellationToken, stopping]);
        try
        {
            _ = await _cache.GetAsync(cancellationToken: linked.Token);
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested && !stopping.IsCancellationRequested)
            {
                GoogleLog.WarmUpFailed(logger: _logger, exception: exception);
            }
        }
    }

    /// <inheritdoc />
    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private static readonly TimeSpan _bound = TimeSpan.FromSeconds(seconds: 5);

    private readonly ProviderConfigurationCache _cache;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GoogleWarmUp> _logger;
}
