namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/verify-email</c>: the account id and the token of a verification link, both
/// as the link carries them. The account id is a text and not an id on purpose: a text that is no id is a wrong
/// link like any other, and gets the answer of every wrong link.
/// </summary>
public sealed class VerifyEmailRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="VerifyEmailRequestDto"/> class.</summary>
    /// <param name="accountId">The account id of the link, as the link carries it.</param>
    /// <param name="token">The token of the link, as the link carries it.</param>
    public VerifyEmailRequestDto(string accountId, string token)
    {
        AccountId = accountId;
        Token = token;
    }

    /// <summary>Gets the account id of the link, as the link carries it.</summary>
    public string AccountId { get; private set; }

    /// <summary>Gets the token of the link, as the link carries it.</summary>
    public string Token { get; private set; }
}
