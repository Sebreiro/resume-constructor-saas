namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>GET /api/account/sign-in-methods</c>: the ways to sign in that the signed-in account has. A
/// way in is a password or a link to a Google account. The body holds the two values and nothing else: no
/// password hash and nothing of the Google account.
/// </summary>
public sealed class SignInMethodsResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SignInMethodsResponseDto"/> class.</summary>
    /// <param name="hasPassword">Whether the account has a password.</param>
    /// <param name="hasGoogle">Whether the account is linked to a Google account.</param>
    public SignInMethodsResponseDto(bool hasPassword, bool hasGoogle)
    {
        HasPassword = hasPassword;
        HasGoogle = hasGoogle;
    }

    /// <summary>Gets a value indicating whether the account has a password.</summary>
    public bool HasPassword { get; private set; }

    /// <summary>Gets a value indicating whether the account is linked to a Google account.</summary>
    public bool HasGoogle { get; private set; }
}
