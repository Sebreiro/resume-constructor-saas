using System;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The moment an e-mail of one kind was last queued for an account, stored in the table
/// <c>account_mail_stamp</c>. An account has one row per kind. The row is what keeps the same e-mail from being
/// sent to one account more often than the settings allow; it stays when the queued e-mail is sent and its queue
/// row is gone.
/// </summary>
internal sealed class AccountMailStamp
{
    /// <summary>Initializes a new instance of the <see cref="AccountMailStamp"/> class.</summary>
    /// <param name="accountId">The id of the account the e-mail was queued for.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="lastQueuedAt">The moment an e-mail of that kind was last queued for the account.</param>
    public AccountMailStamp(Guid accountId, MailKind kind, DateTimeOffset lastQueuedAt)
    {
        AccountId = accountId;
        Kind = kind;
        LastQueuedAt = lastQueuedAt;
    }

    /// <summary>Gets the id of the account the e-mail was queued for.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the kind of the e-mail.</summary>
    public MailKind Kind { get; private set; }

    /// <summary>Gets the moment an e-mail of that kind was last queued for the account.</summary>
    public DateTimeOffset LastQueuedAt { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private AccountMailStamp()
    {
    }
}
