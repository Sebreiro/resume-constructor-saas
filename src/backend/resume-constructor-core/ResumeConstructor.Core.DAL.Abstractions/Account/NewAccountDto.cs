using System;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the data access layer needs to make an account. The password is given as the visitor typed it and is
/// stored only as a hash.
/// </summary>
public sealed class NewAccountDto
{
    /// <summary>Initializes a new instance of the <see cref="NewAccountDto"/> class.</summary>
    /// <param name="id">The id of the new account.</param>
    /// <param name="email">The e-mail address of the new account, which is also its sign-in name.</param>
    /// <param name="password">The password of the new account, as the visitor typed it.</param>
    /// <param name="language">The code of the language the account reads its e-mails in.</param>
    /// <param name="createdAt">The moment the account is made.</param>
    public NewAccountDto(Guid id, string email, string password, string language, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        Password = password;
        Language = language;
        CreatedAt = createdAt;
    }

    /// <summary>Gets the id of the new account.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the e-mail address of the new account, which is also its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets the password of the new account, as the visitor typed it.</summary>
    public string Password { get; private set; }

    /// <summary>Gets the code of the language the account reads its e-mails in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the moment the account is made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
