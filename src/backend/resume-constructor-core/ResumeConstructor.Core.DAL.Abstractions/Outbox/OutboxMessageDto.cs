using System;

namespace ResumeConstructor.Core.DAL.Abstractions.Outbox;

/// <summary>
/// One row of the e-mail queue, as the queue port gives it to whoever sends the e-mail. It says what to send and
/// how often sending was tried. It holds no token, no link and no address: the sender makes them when it sends.
/// </summary>
public sealed class OutboxMessageDto
{
    /// <summary>Initializes a new instance of the <see cref="OutboxMessageDto"/> class.</summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="accountId">The id of the account the e-mail is for.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="language">The code of the language the e-mail is written in.</param>
    /// <param name="attempts">How many times the row has been taken.</param>
    public OutboxMessageDto(Guid id, Guid accountId, MailKind kind, string language, int attempts)
    {
        Id = id;
        AccountId = accountId;
        Kind = kind;
        Language = language;
        Attempts = attempts;
    }

    /// <summary>Gets the id of the row.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the id of the account the e-mail is for.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the kind of the e-mail.</summary>
    public MailKind Kind { get; private set; }

    /// <summary>Gets the code of the language the e-mail is written in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets how many times the row has been taken.</summary>
    public int Attempts { get; private set; }
}
