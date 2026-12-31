using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the data access layer needs to make an account. The password is given as the visitor typed it and is
/// stored only as a hash. Each consent is stored as the proof that the account accepted that version of that
/// document at the moment the account is made.
/// </summary>
public sealed class NewAccountDto
{
    /// <summary>Initializes a new instance of the <see cref="NewAccountDto"/> class.</summary>
    /// <param name="id">The id of the new account.</param>
    /// <param name="email">The e-mail address of the new account, which is also its sign-in name.</param>
    /// <param name="password">The password of the new account, as the visitor typed it.</param>
    /// <param name="language">The code of the language the account reads its e-mails in.</param>
    /// <param name="createdAt">The moment the account is made.</param>
    /// <param name="consents">The legal documents the new account accepts, one per document.</param>
    public NewAccountDto(
            Guid id,
            string email,
            string password,
            string language,
            DateTimeOffset createdAt,
            IReadOnlyList<AccountConsentDto> consents)
    {
        Id = id;
        Email = email;
        Password = password;
        Language = language;
        CreatedAt = createdAt;
        Consents = consents;
    }

    /// <summary>Gets the id of the new account.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the e-mail address of the new account, which is also its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets the password of the new account, as the visitor typed it.</summary>
    public string Password { get; private set; }

    /// <summary>Gets the code of the language the account reads its e-mails in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the moment the account is made, which is also the moment its consents are given.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the legal documents the new account accepts, one per document.</summary>
    public IReadOnlyList<AccountConsentDto> Consents { get; private set; }
}
