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
}
