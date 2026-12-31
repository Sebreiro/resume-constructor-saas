namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/reset-password</c>: the account id and the token of a reset link, both as
/// the link carries them, and the new password of the account. The account id is a text and not an id on
/// purpose: a text that is no id is a wrong link like any other, and gets the answer of every wrong link.
/// </summary>
public sealed class ResetPasswordRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="ResetPasswordRequestDto"/> class.</summary>
    /// <param name="accountId">The account id of the link, as the link carries it.</param>
    /// <param name="token">The token of the link, as the link carries it.</param>
    /// <param name="newPassword">The new password of the account.</param>
    public ResetPasswordRequestDto(string accountId, string token, string newPassword)
    {
        AccountId = accountId;
        Token = token;
        NewPassword = newPassword;
    }

    /// <summary>Gets the account id of the link, as the link carries it.</summary>
    public string AccountId { get; private set; }

    /// <summary>Gets the token of the link, as the link carries it.</summary>
    public string Token { get; private set; }

    /// <summary>Gets the new password of the account.</summary>
    public string NewPassword { get; private set; }
}
