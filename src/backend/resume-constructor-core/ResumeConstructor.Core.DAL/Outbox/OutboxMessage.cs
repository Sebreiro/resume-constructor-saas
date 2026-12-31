using System;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.DAL.Outbox;

/// <summary>
/// One e-mail that waits to be sent, stored in the table <c>outbox_message</c>. A row says what to send: the kind
/// of the e-mail, the account and the language. It holds no token, no link and no address: whoever sends the
/// e-mail makes them at that moment, so nothing that opens an account lies in the queue. A new row is pending,
/// was never taken and has no attempt.
/// </summary>
internal sealed class OutboxMessage
{
    /// <summary>Initializes a new instance of the <see cref="OutboxMessage"/> class.</summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="accountId">The id of the account the e-mail is for.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="language">The code of the language the e-mail is written in.</param>
    /// <param name="createdAt">The moment the row was queued.</param>
    /// <param name="dueAt">The moment from which the e-mail may be sent.</param>
    public OutboxMessage(
            Guid id,
            Guid accountId,
            MailKind kind,
            string language,
            DateTimeOffset createdAt,
            DateTimeOffset dueAt)
    {
        Id = id;
        AccountId = accountId;
        Kind = kind;
        Language = language;
        State = OutboxState.Pending;
        CreatedAt = createdAt;
        DueAt = dueAt;
    }

    /// <summary>Gets the id of the row.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the id of the account the e-mail is for.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the kind of the e-mail.</summary>
    public MailKind Kind { get; private set; }

    /// <summary>Gets the code of the language the e-mail is written in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the state of the row.</summary>
    public OutboxState State { get; private set; }

    /// <summary>Gets the moment the row was queued.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the moment from which the e-mail may be sent.</summary>
    public DateTimeOffset DueAt { get; private set; }

    /// <summary>Gets the moment a taker last took the row, or nothing when it was never taken.</summary>
    public DateTimeOffset? TakenAt { get; private set; }

    /// <summary>Gets how many times a taker has taken the row.</summary>
    public int Attempts { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private OutboxMessage()
    {
        Language = string.Empty;
    }
}
