using System;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The settings of the client of the identity provider: the provider the host was given, the authority under
/// which the provider's discovery document is read, and the client of the product at the provider. The values
/// come from the section <c>Google</c> of the configuration.
/// </summary>
internal sealed class GoogleOptions
{
    /// <summary>The section of the configuration that holds the provider, the authority and the client.</summary>
    internal const string Section = "Google";

    /// <summary>The full key of the setting that names the identity provider.</summary>
    internal const string ProviderKey = Section + ":" + nameof(Provider);

    /// <summary>The full key of the setting that holds the authority of the provider.</summary>
    internal const string AuthorityKey = Section + ":" + nameof(Authority);

    /// <summary>The full key of the setting that holds the client id.</summary>
    internal const string ClientIdKey = Section + ":" + nameof(ClientId);

    /// <summary>The full key of the setting that holds the client secret.</summary>
    internal const string ClientSecretKey = Section + ":" + nameof(ClientSecret);

    /// <summary>The name of Google as the identity provider: the one provider of a host outside Development.</summary>
    internal const string GoogleProvider = "Google";

    /// <summary>
    /// The name of the stand-in as the identity provider. Only a host in the Development environment may name
    /// it. The project of the stand-in is not referenced here, so the name is written once more.
    /// </summary>
    internal const string StandInProvider = "StandIn";

    /// <summary>
    /// Gets the name of the identity provider the host was given, from the setting <c>Google:Provider</c>.
    /// </summary>
    internal string Provider { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the authority of the provider, from the setting <c>Google:Authority</c>: the address under which the
    /// discovery document is read.
    /// </summary>
    internal string Authority { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the id under which the product is known to the provider, from the setting <c>Google:ClientId</c>. It
    /// is the audience an ID token must name.
    /// </summary>
    internal string ClientId { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the secret that belongs to the client id, from the setting <c>Google:ClientSecret</c>. It is sent to
    /// the token endpoint of the provider and never written to a log.
    /// </summary>
    internal string ClientSecret { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the address of the discovery document of the provider: the well-known path of OpenID Connect under
    /// the authority, without a slash at the end of the authority.
    /// </summary>
    internal string MetadataAddress
    {
        get { return Authority.TrimEnd(trimChar: '/') + DiscoveryPath; }
    }

    /// <summary>
    /// Tells whether the client may call an address the provider named. Under an <c>https</c> authority only
    /// an <c>https</c> address is allowed, so a document of the provider cannot point the client at a plain
    /// address. Under another authority, the stand-in of a local run, every address is allowed.
    /// </summary>
    /// <param name="address">The address the provider named, or nothing when it named none.</param>
    /// <returns><see langword="true"/> when the client may call the address.</returns>
    internal bool Allows(string? address)
    {
        return !IsHttps(address: Authority) || IsHttps(address: address);
    }

    private const string DiscoveryPath = "/.well-known/openid-configuration";
    private const string HttpsScheme = "https://";

    private static bool IsHttps(string? address)
    {
        return address is not null
                && address.StartsWith(value: HttpsScheme, comparisonType: StringComparison.OrdinalIgnoreCase);
    }
}
