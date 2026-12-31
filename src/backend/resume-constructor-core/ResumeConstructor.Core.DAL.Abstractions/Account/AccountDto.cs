using System;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the account port tells about a stored account: its id, its address, whether the address is verified,
/// and its language. It holds no password hash and no security stamp.
/// </summary>
public sealed class AccountDto
{
    /// <summary>Initializes a new instance of the <see cref="AccountDto"/> class.</summary>
    /// <param name="id">The id of the account.</param>
    /// <param name="email">The e-mail address of the account, which is also its sign-in name.</param>
    /// <param name="emailVerified">Whether the address of the account is verified.</param>
    /// <param name="language">The code of the language the account reads its e-mails in.</param>
    public AccountDto(Guid id, string email, bool emailVerified, string language)
    {
        Id = id;
        Email = email;
        EmailVerified = emailVerified;
        Language = language;
    }

    /// <summary>Gets the id of the account.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the e-mail address of the account, which is also its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets a value indicating whether the address of the account is verified.</summary>
    public bool EmailVerified { get; private set; }

    /// <summary>Gets the code of the language the account reads its e-mails in.</summary>
    public string Language { get; private set; }
}
