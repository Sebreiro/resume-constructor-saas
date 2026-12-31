using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the data access layer needs to make an account that is linked to an account at an identity provider. It
/// holds no password, because such an account is made without one. Each consent is stored as the proof that the
/// account accepted that version of that document at the moment the account is made.
/// </summary>
public sealed class NewLinkedAccountDto
{
    /// <summary>Initializes a new instance of the <see cref="NewLinkedAccountDto"/> class.</summary>
    /// <param name="id">The id of the new account.</param>
    /// <param name="email">The e-mail address of the new account, which the identity provider vouches for.</param>
    /// <param name="language">The code of the language the account reads its e-mails in.</param>
    /// <param name="consents">The legal documents the new account accepts, one per document.</param>
    /// <param name="createdAt">The moment the account is made.</param>
    /// <param name="loginProvider">
    /// The name of the identity provider, one of <see cref="AccountLoginProviders"/>.
    /// </param>
    /// <param name="providerKey">The subject: the identifier the provider gives its account.</param>
    public NewLinkedAccountDto(
            Guid id,
            string email,
            string language,
            IReadOnlyList<AccountConsentDto> consents,
            DateTimeOffset createdAt,
            string loginProvider,
            string providerKey)
    {
        Id = id;
        Email = email;
        Language = language;
        Consents = consents;
        CreatedAt = createdAt;
        LoginProvider = loginProvider;
        ProviderKey = providerKey;
    }

    /// <summary>Gets the id of the new account.</summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the e-mail address of the new account, which is also its sign-in name. It is stored as verified.
    /// </summary>
    public string Email { get; private set; }

    /// <summary>Gets the code of the language the account reads its e-mails in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the legal documents the new account accepts, one per document.</summary>
    public IReadOnlyList<AccountConsentDto> Consents { get; private set; }

    /// <summary>Gets the moment the account is made, which is also the moment its consents are given.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the identity provider the account is linked to.</summary>
    public string LoginProvider { get; private set; }

    /// <summary>Gets the subject: the identifier the provider gives its account.</summary>
    public string ProviderKey { get; private set; }
}
