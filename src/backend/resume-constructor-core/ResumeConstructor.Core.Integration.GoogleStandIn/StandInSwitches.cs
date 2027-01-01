namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The misbehaviours a test can ask of the stand-in, so that the client of the identity provider can be proved
/// against a provider that breaks one rule at a time. Every switch is off at first, and a switch changes only
/// what the stand-in makes or answers while it is on. The state of the stand-in holds the one instance of a
/// host, and a test reaches it through the services of its host. No route reads a switch from a request: no
/// query value, no form field and no header sets one.
/// </summary>
internal sealed class StandInSwitches
{
    /// <summary>
    /// Gets or sets a value indicating whether the ID token holds another nonce than the one the request asked
    /// for.
    /// </summary>
    internal bool WrongNonce { get; set; }

    /// <summary>Gets or sets a value indicating whether the ID token is made for another client.</summary>
    internal bool WrongAudience { get; set; }

    /// <summary>Gets or sets a value indicating whether the ID token names another issuer.</summary>
    internal bool WrongIssuer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the ID token ended an hour before the time of the clock of the
    /// host, which is beyond any allowed skew.
    /// </summary>
    internal bool Expired { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the ID token is signed by a second key, with a key id of its own,
    /// that the keys route never serves.
    /// </summary>
    internal bool SignWithUnpublishedKey { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the verified flag of the ID token is the JSON string
    /// <c>"true"</c> or <c>"false"</c> and not a JSON boolean.
    /// </summary>
    internal bool VerifiedAsString { get; set; }

    /// <summary>Gets or sets a value indicating whether the ID token lacks the subject.</summary>
    internal bool OmitSubject { get; set; }

    /// <summary>Gets or sets a value indicating whether the ID token lacks the e-mail address.</summary>
    internal bool OmitEmail { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the discovery document and the keys answer 503, as a provider
    /// that cannot be reached does.
    /// </summary>
    internal bool DiscoveryUnavailable { get; set; }
}
