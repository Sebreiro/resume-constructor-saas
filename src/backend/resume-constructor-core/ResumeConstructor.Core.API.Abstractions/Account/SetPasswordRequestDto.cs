namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/set-password</c>: the password that the signed-in account gets. The account
/// is the account of the session, so the body names no account and no e-mail address, and it holds no present
/// password, because the route serves only an account that has none.
/// </summary>
public sealed class SetPasswordRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="SetPasswordRequestDto"/> class.</summary>
    /// <param name="newPassword">The password the account gets.</param>
    public SetPasswordRequestDto(string newPassword)
    {
        NewPassword = newPassword;
    }

    /// <summary>Gets the password the account gets.</summary>
    public string NewPassword { get; private set; }
}
