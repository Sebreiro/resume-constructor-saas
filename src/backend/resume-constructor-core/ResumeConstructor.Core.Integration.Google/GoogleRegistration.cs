using System;
using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>Registers the services of the client of the identity provider.</summary>
public static class GoogleRegistration
{
    /// <summary>
    /// Adds the client of the identity provider as the identity port of the product, one for the whole host:
    /// its settings from the section <c>Google</c>, the named <see cref="HttpClient"/> every call to the
    /// provider goes through, which gives up after ten seconds, the reader of the documents of the provider,
    /// the cache of the configuration of the provider, and the check of an ID token. The settings are checked
    /// when the host starts: a host whose provider, authority, client id or client secret is wrong or missing
    /// for its environment does not start, and the error names the setting. Right after the host started, the
    /// warm-up loads the configuration of the provider once, bounded to five seconds; a host that cannot reach
    /// its provider still starts and writes one warning. The client comes with its health check, registered
    /// under the name <c>google</c> and tagged <c>non-critical</c>: it says whether a configuration is held and
    /// asks the provider nothing. The client reads the time from the <see cref="TimeProvider"/> of the host.
    /// The same client talks to Google and to the stand-in of local runs; only the settings differ.
    /// </summary>
    /// <param name="services">The service collection to add the services of the client to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddGoogle(this IServiceCollection services)
    {
        services.AddOptions<GoogleOptions>()
                .BindConfiguration(
                        configSectionPath: GoogleOptions.Section,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<GoogleOptions>, GoogleOptionsValidator>();
        services.AddHttpClient(name: HttpClientName, configureClient: SetTimeout);
        services.AddSingleton<FactoryDocumentRetriever>();
        services.AddSingleton<ProviderConfigurationCache>();
        services.AddSingleton<GoogleTokenCheck>();
        services.AddSingleton<IIdentityProvider, GoogleIdentityProvider>();
        services.AddHostedService<GoogleWarmUp>();
        services.AddHealthChecks().AddCheck<GoogleHealthCheck>(
                name: GoogleHealthCheck.Name,
                tags: [GoogleHealthCheck.Tag]);
        return services;
    }

    /// <summary>
    /// The name of the one <see cref="HttpClient"/> the adapter reaches the provider with. The client factory of
    /// the host makes it, and a test host gives it the handler of its in-process server under this name.
    /// </summary>
    internal const string HttpClientName = "google-identity";

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(seconds: 10);

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }

    private static void SetTimeout(HttpClient client)
    {
        client.Timeout = _timeout;
    }
}
