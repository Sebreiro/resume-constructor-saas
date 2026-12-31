using System;
using Microsoft.AspNetCore.Identity;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// An account of the product, stored in the table <c>account</c>. It derives from Identity's user type, whose
/// setters are public because Identity's user manager and stores write them; this is the one recorded exemption
/// of the entity rule. The members added here follow the rule: private setters and a constructor that takes every
/// required value. The address is the user name, so an account has one name to sign in with.
/// </summary>
internal sealed class Account : IdentityUser<Guid>
{
    /// <summary>Initializes a new instance of the <see cref="Account"/> class.</summary>
    /// <param name="id">The id of the account.</param>
    /// <param name="email">The e-mail address of the account, which is also its user name.</param>
    /// <param name="language">The code of the language the account reads its e-mails in.</param>
    /// <param name="createdAt">The moment the account was made.</param>
    public Account(Guid id, string email, string language, DateTimeOffset createdAt)
    {
        Id = id;
        UserName = email;
        Email = email;
        Language = language;
        CreatedAt = createdAt;
    }

    /// <summary>Gets the code of the language the account reads its e-mails in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the moment the account was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private Account()
    {
        Language = string.Empty;
    }
}
