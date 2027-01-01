using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the data access layer needs to start the sign-up of an account again: the account, and the values of the
/// sign-up that restarts it. The password of that sign-up is not among them, because a restart stores none.
/// </summary>
public sealed class RestartSignUpDto
{
    /// <summary>Initializes a new instance of the <see cref="RestartSignUpDto"/> class.</summary>
    /// <param name="accountId">The id of the account whose sign-up starts again.</param>
    /// <param name="language">The code of the language the account reads its e-mails in from now on.</param>
    /// <param name="consents">The legal documents this sign-up accepts, one per document.</param>
    /// <param name="createdAt">The moment of this sign-up.</param>
    /// <param name="mailInterval">The least time between two verification e-mails to the account.</param>
    public RestartSignUpDto(
            Guid accountId,
            string language,
            IReadOnlyList<AccountConsentDto> consents,
            DateTimeOffset createdAt,
            TimeSpan mailInterval)
    {
        AccountId = accountId;
        Language = language;
        Consents = consents;
        CreatedAt = createdAt;
        MailInterval = mailInterval;
    }

    /// <summary>Gets the id of the account whose sign-up starts again.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the code of the language the account reads its e-mails in from now on.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the legal documents this sign-up accepts, one per document.</summary>
    public IReadOnlyList<AccountConsentDto> Consents { get; private set; }

    /// <summary>
    /// Gets the moment of this sign-up, which is the moment its consents are given and its e-mail is queued.
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Gets the least time between two verification e-mails to the account. Zero or less always queues one.
    /// </summary>
    public TimeSpan MailInterval { get; private set; }
}
