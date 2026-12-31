namespace ResumeConstructor.Core.Integration.Abstractions.Identity;

/// <summary>
/// The outcome of redeeming a code: the identity of the person, or a failure. A failure carries no detail, so
/// nothing of the provider's answer can reach a log or a response.
/// </summary>
public sealed class IdentityOutcomeDto
{
    /// <summary>Initializes a new instance of the <see cref="IdentityOutcomeDto"/> class.</summary>
    /// <param name="succeeded">Whether the code was redeemed and the answer passed every check.</param>
    /// <param name="identity">The identity of the person, or <see langword="null"/> for a failure.</param>
    public IdentityOutcomeDto(bool succeeded, ExternalIdentityDto? identity)
    {
        Succeeded = succeeded;
        Identity = identity;
    }

    /// <summary>Gets a value indicating whether the code was redeemed and the answer passed every check.</summary>
    public bool Succeeded { get; private set; }

    /// <summary>Gets the identity of the person, or <see langword="null"/> for a failure.</summary>
    public ExternalIdentityDto? Identity { get; private set; }
}
