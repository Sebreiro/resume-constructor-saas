using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The configuration of the identity provider, one for the whole host: the endpoints, the issuer and the
/// signing keys that the token library reads from the discovery document and the key set. The cache keeps one
/// configuration and the time it was loaded on the clock of the host. It loads the configuration when it is
/// first needed and again when it is older than twelve hours. For a token whose key id the configuration does
/// not hold it loads once more, and only when the last load, or the last try of one, is older than thirty
/// seconds, so a stream of forged tokens cannot make the host call the provider for each one. A load that fails
/// keeps the old configuration, or nothing when none was ever loaded, and is tried again after thirty seconds
/// at the earliest, so the sign-ins that wait for a provider that does not answer make one load and not one
/// each. One load runs at a time. A configuration is kept only when it names its endpoints, its issuer and a
/// signing key, and when every endpoint the client calls is allowed under the authority.
/// </summary>
internal sealed class ProviderConfigurationCache : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ProviderConfigurationCache"/> class.</summary>
    /// <param name="options">The settings of the client, which hold the authority of the provider.</param>
    /// <param name="retriever">The reader of the documents of the provider.</param>
    /// <param name="timeProvider">The clock that says how old the kept configuration is.</param>
    /// <param name="logger">The logger that gets the warning of a failed load.</param>
    public ProviderConfigurationCache(
            IOptions<GoogleOptions> options,
            FactoryDocumentRetriever retriever,
            TimeProvider timeProvider,
            ILogger<ProviderConfigurationCache> logger)
    {
        _options = options;
        _retriever = retriever;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Releases the gate that lets one load run at a time.</summary>
    public void Dispose()
    {
        _gate.Dispose();
    }

    /// <summary>
    /// Gets a value indicating whether a configuration is kept. Reading it calls nothing, so a health check can
    /// ask on every request.
    /// </summary>
    internal bool IsLoaded
    {
        get { return _kept?.Configuration is not null; }
    }

    /// <summary>
    /// Gets the configuration of the provider: the kept one while it is younger than twelve hours, or else a
    /// newly loaded one. When the load fails, the answer is the old configuration, or nothing when none was
    /// ever loaded, and it stays the answer for thirty seconds; the failure is logged as one warning that names
    /// the type of the exception.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the call; a cancelled call is not a failed load.</param>
    /// <returns>The configuration, or <see langword="null"/> when the provider could not be reached yet.</returns>
    internal Task<OpenIdConnectConfiguration?> GetAsync(CancellationToken cancellationToken)
    {
        return GetAsync(unknownKey: false, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Gets the configuration of the provider for a token that was signed with a key the kept configuration does
    /// not hold: the provider may have changed its keys. The configuration is loaded again when the last load,
    /// or the last try of one, is older than thirty seconds; inside that time the kept one is the answer and
    /// nothing is asked of the provider.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the call; a cancelled call is not a failed load.</param>
    /// <returns>The configuration, or <see langword="null"/> when the provider could not be reached yet.</returns>
    internal Task<OpenIdConnectConfiguration?> GetAfterUnknownKeyAsync(CancellationToken cancellationToken)
    {
        return GetAsync(unknownKey: true, cancellationToken: cancellationToken);
    }

    private const string IncompleteConfiguration =
            "The configuration of the identity provider lacks an endpoint, the issuer or a signing key, "
                    + "or names an endpoint the client may not call.";

    private static readonly TimeSpan _maxAge = TimeSpan.FromHours(hours: 12);
    private static readonly TimeSpan _retryAfter = TimeSpan.FromSeconds(seconds: 30);

    private readonly SemaphoreSlim _gate = new(initialCount: 1, maxCount: 1);
    private readonly IOptions<GoogleOptions> _options;
    private readonly FactoryDocumentRetriever _retriever;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProviderConfigurationCache> _logger;

    private volatile Kept? _kept;

    private async Task<OpenIdConnectConfiguration?> GetAsync(bool unknownKey, CancellationToken cancellationToken)
    {
        Kept? kept = _kept;
        if (IsFresh(kept: kept, unknownKey: unknownKey))
        {
            return kept?.Configuration;
        }

        await _gate.WaitAsync(cancellationToken: cancellationToken);
        try
        {
            kept = _kept;
            return IsFresh(kept: kept, unknownKey: unknownKey)
                    ? kept?.Configuration
                    : await ReloadAsync(kept: kept, cancellationToken: cancellationToken);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>
    /// Says whether what is kept is the answer without a load. A load or a try of one in the last thirty
    /// seconds always is enough. Beyond that a configuration younger than twelve hours is enough, unless a
    /// token named a key id it does not hold.
    /// </summary>
    private bool IsFresh(Kept? kept, bool unknownKey)
    {
        if (kept is null)
        {
            return false;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        return now - kept.TriedAt < _retryAfter || (!unknownKey && now - kept.LoadedAt < _maxAge);
    }

    private async Task<OpenIdConnectConfiguration?> ReloadAsync(Kept? kept, CancellationToken cancellationToken)
    {
        try
        {
            OpenIdConnectConfiguration loaded = await OpenIdConnectConfigurationRetriever.GetAsync(
                    address: _options.Value.MetadataAddress,
                    retriever: _retriever,
                    cancel: cancellationToken);
            if (!IsUsable(configuration: loaded))
            {
                throw new InvalidOperationException(message: IncompleteConfiguration);
            }

            DateTimeOffset now = _timeProvider.GetUtcNow();
            _kept = new Kept(configuration: loaded, loadedAt: now, triedAt: now);
            return loaded;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GoogleLog.ConfigurationLoadFailed(logger: _logger, exception: exception);
            _kept = new Kept(
                    configuration: kept?.Configuration,
                    loadedAt: kept?.LoadedAt ?? DateTimeOffset.MinValue,
                    triedAt: _timeProvider.GetUtcNow());
            return kept?.Configuration;
        }
    }

    private bool IsUsable(OpenIdConnectConfiguration configuration)
    {
        GoogleOptions options = _options.Value;
        return !string.IsNullOrWhiteSpace(value: configuration.Issuer)
                && !string.IsNullOrWhiteSpace(value: configuration.AuthorizationEndpoint)
                && !string.IsNullOrWhiteSpace(value: configuration.TokenEndpoint)
                && configuration.SigningKeys.Count > 0
                && options.Allows(address: configuration.AuthorizationEndpoint)
                && options.Allows(address: configuration.TokenEndpoint);
    }

    /// <summary>
    /// One kept configuration with the time it was loaded and the time of the last try to load one, which is
    /// the same time until a reload fails. While no load succeeded yet it holds no configuration, the time of
    /// the last try and the least time there is as the time of the load. It never changes, so a reader sees the
    /// three values of one moment.
    /// </summary>
    private sealed class Kept
    {
        internal Kept(OpenIdConnectConfiguration? configuration, DateTimeOffset loadedAt, DateTimeOffset triedAt)
        {
            Configuration = configuration;
            LoadedAt = loadedAt;
            TriedAt = triedAt;
        }

        internal OpenIdConnectConfiguration? Configuration { get; }

        internal DateTimeOffset LoadedAt { get; }

        internal DateTimeOffset TriedAt { get; }
    }
}
