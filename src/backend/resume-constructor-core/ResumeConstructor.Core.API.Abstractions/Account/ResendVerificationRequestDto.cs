namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/resend-verification</c>: the e-mail address of the user who asks for the
/// verification e-mail again.
/// </summary>
public sealed class ResendVerificationRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="ResendVerificationRequestDto"/> class.</summary>
    /// <param name="email">The e-mail address the verification e-mail is asked for.</param>
    public ResendVerificationRequestDto(string email)
    {
        Email = email;
    }

    /// <summary>Gets the e-mail address the verification e-mail is asked for.</summary>
    public string Email { get; private set; }
}
