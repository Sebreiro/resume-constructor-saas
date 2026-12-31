namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// The ways into an account, as they are stored now: whether it has a password, and whether it has a link to an
/// account at one identity provider. It holds no password hash and nothing of the provider's account.
/// </summary>
public sealed class SignInMethodsDto
{
    /// <summary>Initializes a new instance of the <see cref="SignInMethodsDto"/> class.</summary>
    /// <param name="hasPassword">Whether the account has a password.</param>
    /// <param name="hasLogin">Whether the account has a link of the provider that was asked for.</param>
    public SignInMethodsDto(bool hasPassword, bool hasLogin)
    {
        HasPassword = hasPassword;
        HasLogin = hasLogin;
    }

    /// <summary>Gets a value indicating whether the account has a password.</summary>
    public bool HasPassword { get; private set; }

    /// <summary>Gets a value indicating whether the account has a link of the provider that was asked for.</summary>
    public bool HasLogin { get; private set; }
}
