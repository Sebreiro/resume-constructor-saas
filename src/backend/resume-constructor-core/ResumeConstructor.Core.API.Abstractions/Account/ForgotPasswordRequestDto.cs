namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/forgot-password</c>: the e-mail address of the user who forgot the password
/// and asks for the e-mail with the reset link.
/// </summary>
public sealed class ForgotPasswordRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="ForgotPasswordRequestDto"/> class.</summary>
    /// <param name="email">The e-mail address the reset link is asked for.</param>
    public ForgotPasswordRequestDto(string email)
    {
        Email = email;
    }

    /// <summary>Gets the e-mail address the reset link is asked for.</summary>
    public string Email { get; private set; }
}
