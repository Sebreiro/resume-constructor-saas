using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>Registers the services of the Google stand-in and maps its routes.</summary>
public static class GoogleStandInRegistration
{
    /// <summary>
    /// The name of the stand-in as an identity provider. A host uses the stand-in only when its setting
    /// <c>Google:Provider</c> holds this name and its environment is Development.
    /// </summary>
    public const string ProviderName = "StandIn";

    /// <summary>
    /// The path every route of the stand-in starts with. It is outside <c>/api</c> and outside the published
    /// contract.
    /// </summary>
    public const string BasePath = "/dev/google-stand-in";

    /// <summary>
    /// Adds the services of the stand-in, one of each for the whole host: its settings from the sections
    /// <c>Google</c> and <c>App</c>, the check of them, the state that holds the signing key and the one-use
    /// codes, and the signer of the ID tokens. The services are added on every host and cost nothing until a
    /// route of the stand-in uses them. The settings are checked when the host starts, and only on a host that
    /// uses the stand-in: there a missing authority, client id, client secret or public address stops the start,
    /// and the error names the setting. The stand-in reads the time from the <see cref="System.TimeProvider"/>
    /// of the host.
    /// </summary>
    /// <param name="services">The service collection to add the services of the stand-in to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddGoogleStandIn(this IServiceCollection services)
    {
        services.AddOptions<GoogleStandInOptions>()
                .BindConfiguration(
                        configSectionPath: GoogleStandInOptions.GoogleSection,
                        configureBinder: BindPrivateSetters)
                .BindConfiguration(
                        configSectionPath: GoogleStandInOptions.AppSection,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<GoogleStandInOptions>, GoogleStandInOptionsValidator>();
        services.AddSingleton<StandInState>();
        services.AddSingleton<StandInTokenSigner>();
        return services;
    }

    /// <summary>
    /// Maps the four routes of the stand-in under <see cref="BasePath"/>: the discovery document, the public
    /// keys, the authorize page and the token endpoint. It maps nothing unless the environment of the host is
    /// Development and its setting <c>Google:Provider</c> is <see cref="ProviderName"/>, so no other host has a
    /// route of the stand-in. No route is part of the published OpenAPI document.
    /// </summary>
    /// <param name="app">The application to map the routes on.</param>
    /// <returns>The same application, so that calls can be chained.</returns>
    public static WebApplication MapGoogleStandIn(this WebApplication app)
    {
        string? provider = app.Configuration[GoogleStandInOptions.ProviderKey];
        if (!GoogleStandInOptions.IsActive(environment: app.Environment, provider: provider))
        {
            return app;
        }

        StandInDiscoveryEndpoints.Map(app: app);
        StandInAuthorizeEndpoint.Map(app: app);
        StandInTokenEndpoint.Map(app: app);
        return app;
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
