namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/sign-in</c>: the e-mail address and the password of the account the caller
/// signs in to.
/// </summary>
public sealed class SignInRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="SignInRequestDto"/> class.</summary>
    /// <param name="email">The e-mail address of the account, which is its sign-in name.</param>
    /// <param name="password">The password of the account.</param>
    public SignInRequestDto(string email, string password)
    {
        Email = email;
        Password = password;
    }

    /// <summary>Gets the e-mail address of the account, which is its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets the password of the account.</summary>
    public string Password { get; private set; }
}
