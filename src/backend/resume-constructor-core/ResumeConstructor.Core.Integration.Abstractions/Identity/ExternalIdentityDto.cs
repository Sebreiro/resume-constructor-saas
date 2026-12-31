namespace ResumeConstructor.Core.Integration.Abstractions.Identity;

/// <summary>
/// What the identity provider says about a person: who it is at the provider, the e-mail address, and whether
/// the provider states that the address is verified. Nothing else of the provider's answer crosses the port.
/// </summary>
public sealed class ExternalIdentityDto
{
    /// <summary>Initializes a new instance of the <see cref="ExternalIdentityDto"/> class.</summary>
    /// <param name="subject">The identifier of the person at the provider, which never changes.</param>
    /// <param name="email">The e-mail address the provider reports for the person.</param>
    /// <param name="emailVerified">Whether the provider states that the e-mail address is verified.</param>
    public ExternalIdentityDto(string subject, string email, bool emailVerified)
    {
        Subject = subject;
        Email = email;
        EmailVerified = emailVerified;
    }

    /// <summary>Gets the identifier of the person at the provider, which never changes.</summary>
    public string Subject { get; private set; }

    /// <summary>Gets the e-mail address the provider reports for the person.</summary>
    public string Email { get; private set; }

    /// <summary>Gets a value indicating whether the provider states that the e-mail address is verified.</summary>
    public bool EmailVerified { get; private set; }
}
