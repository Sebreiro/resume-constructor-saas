using System;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The settings of the Google stand-in: the provider the host was given, the authority the stand-in answers
/// under, the one client it knows, and the public address of the web app. The values come from two sections of
/// the configuration, <c>Google</c> and <c>App</c>.
/// </summary>
internal sealed class GoogleStandInOptions
{
    /// <summary>The section of the configuration that holds the provider, the authority and the client.</summary>
    internal const string GoogleSection = "Google";

    /// <summary>The section of the configuration that holds the public address of the web app.</summary>
    internal const string AppSection = "App";

    /// <summary>The full key of the setting that names the identity provider of the host.</summary>
    internal const string ProviderKey = GoogleSection + ":" + nameof(Provider);

    /// <summary>The full key of the setting that holds the authority of the provider.</summary>
    internal const string AuthorityKey = GoogleSection + ":" + nameof(Authority);

    /// <summary>The full key of the setting that holds the client id.</summary>
    internal const string ClientIdKey = GoogleSection + ":" + nameof(ClientId);

    /// <summary>The full key of the setting that holds the client secret.</summary>
    internal const string ClientSecretKey = GoogleSection + ":" + nameof(ClientSecret);

    /// <summary>The full key of the setting that holds the public address of the web app.</summary>
    internal const string PublicAddressKey = AppSection + ":" + nameof(PublicAddress);

    /// <summary>
    /// Gets the name of the identity provider the host was given, from the setting <c>Google:Provider</c>. The
    /// stand-in works only on a host that names it.
    /// </summary>
    internal string Provider { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the authority of the provider, from the setting <c>Google:Authority</c>: the address the backend
    /// reaches the stand-in at, which is the issuer of its tokens.
    /// </summary>
    internal string Authority { get; private set; } = string.Empty;

    /// <summary>Gets the id of the one client the stand-in knows, from the setting <c>Google:ClientId</c>.</summary>
    internal string ClientId { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the secret of the one client the stand-in knows, from the setting <c>Google:ClientSecret</c>. It is
    /// a value of the local run and guards nothing real.
    /// </summary>
    internal string ClientSecret { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the address the web app is opened at, from the setting <c>App:PublicAddress</c>. The browser reaches
    /// the page of the stand-in under it.
    /// </summary>
    internal string PublicAddress { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the issuer of the stand-in: the authority without a slash at its end. The token endpoint and the
    /// keys are served under it.
    /// </summary>
    internal string Issuer
    {
        get { return Authority.TrimEnd(trimChar: '/'); }
    }

    /// <summary>
    /// Gets the one redirect address the stand-in has registered: the callback route of the product under the
    /// public address of the web app. The stand-in builds it from its own settings and from nothing of a request.
    /// </summary>
    internal string RedirectAddress
    {
        get { return PublicAddress.TrimEnd(trimChar: '/') + CallbackPath; }
    }

    /// <summary>
    /// Gets the address of the page of the stand-in as the browser reaches it: the authorize route under the
    /// public address of the web app.
    /// </summary>
    internal string AuthorizeAddress
    {
        get { return PublicAddress.TrimEnd(trimChar: '/') + StandInAuthorizeEndpoint.Path; }
    }

    /// <summary>
    /// Tells whether a host uses the stand-in: its environment is Development and its setting
    /// <c>Google:Provider</c> names the stand-in, letter for letter.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="provider">The value of the setting <c>Google:Provider</c>, or nothing when it is missing.</param>
    /// <returns><see langword="true"/> when the host uses the stand-in.</returns>
    internal static bool IsActive(IHostEnvironment environment, string? provider)
    {
        return environment.IsDevelopment()
                && string.Equals(
                        a: provider,
                        b: GoogleStandInRegistration.ProviderName,
                        comparisonType: StringComparison.Ordinal);
    }

    private const string CallbackPath = "/api/account/google/callback";
}
