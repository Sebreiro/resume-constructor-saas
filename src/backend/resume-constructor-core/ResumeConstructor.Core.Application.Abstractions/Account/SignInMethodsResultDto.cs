namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The ways to sign in that an account has now: whether it has a password, and whether it is linked to a Google
/// account. It holds no id, no password hash and nothing of the Google account.
/// </summary>
public sealed class SignInMethodsResultDto
{
    /// <summary>Initializes a new instance of the <see cref="SignInMethodsResultDto"/> class.</summary>
    /// <param name="hasPassword">Whether the account has a password.</param>
    /// <param name="hasGoogle">Whether the account is linked to a Google account.</param>
    public SignInMethodsResultDto(bool hasPassword, bool hasGoogle)
    {
        HasPassword = hasPassword;
        HasGoogle = hasGoogle;
    }

    /// <summary>Gets a value indicating whether the account has a password.</summary>
    public bool HasPassword { get; private set; }

    /// <summary>Gets a value indicating whether the account is linked to a Google account.</summary>
    public bool HasGoogle { get; private set; }
}
