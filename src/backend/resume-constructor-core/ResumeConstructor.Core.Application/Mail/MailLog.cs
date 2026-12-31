using System;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The log messages of the e-mails, source-generated with fixed event ids. The application layer has the event
/// ids from 3000 to 3999. No message holds an e-mail address, a subject, a token or a link: a message names a
/// row of the e-mail queue by its id.
/// </summary>
internal static partial class MailLog
{
    /// <summary>The event id of the warning that a pass of the mail worker failed.</summary>
    internal const int PassFailedEventId = 3000;

    /// <summary>The event id of the warning that one queued e-mail could not be sent and is tried again.</summary>
    internal const int SendFailedEventId = 3001;

    /// <summary>The event id of the line that says an e-mail was handed to the mail port.</summary>
    internal const int MailHandedOverEventId = 3002;

    /// <summary>The event id of the error that a queued e-mail was parked after its last try failed.</summary>
    internal const int SendParkedEventId = 3003;

    /// <summary>
    /// Logs that a pass of the mail worker failed before it reached a row, for example because the queue could
    /// not be read. The worker goes on and tries again at its next pass.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure of the pass. It comes from the queue and holds nothing of an e-mail.</param>
    [LoggerMessage(
            EventId = PassFailedEventId,
            Level = LogLevel.Warning,
            Message = "A pass of the mail worker failed; the worker tries again at its next pass")]
    internal static partial void PassFailed(ILogger logger, Exception exception);

    /// <summary>
    /// Logs that one queued e-mail could not be sent, with the id of its row, its kind and the type of the
    /// failure. The text of the failure is left out, because the failure of a mail adapter can name the
    /// recipient. The row is pending again and is tried after a delay that grows with every failed try.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="messageId">The id of the queue row.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="failureType">The full name of the type of the failure.</param>
    [LoggerMessage(
            EventId = SendFailedEventId,
            Level = LogLevel.Warning,
            Message = "The queued e-mail {MessageId} of the kind {Kind} could not be sent ({FailureType}); "
                    + "it is tried again later")]
    internal static partial void SendFailed(ILogger logger, Guid messageId, MailKind kind, string failureType);

    /// <summary>
    /// Logs that an e-mail was handed to the mail port, with the id of its queue row and its kind and nothing of
    /// the e-mail itself.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="messageId">The id of the queue row.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    [LoggerMessage(
            EventId = MailHandedOverEventId,
            Level = LogLevel.Information,
            Message = "The queued e-mail {MessageId} of the kind {Kind} was handed to the mail port")]
    internal static partial void MailHandedOver(ILogger logger, Guid messageId, MailKind kind);

    /// <summary>
    /// Logs that a queued e-mail was parked, with the id of its row, its kind and the type of the last failure:
    /// sending it failed as often as the settings allow, and it is not sent again. It is an error because only
    /// a person can act on it. The text of the failure is left out, as in the line of a failed try.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="messageId">The id of the queue row.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="failureType">The full name of the type of the last failure.</param>
    [LoggerMessage(
            EventId = SendParkedEventId,
            Level = LogLevel.Error,
            Message = "The queued e-mail {MessageId} of the kind {Kind} could not be sent ({FailureType}) and was "
                    + "parked after its last try; it is not sent again")]
    internal static partial void SendParked(ILogger logger, Guid messageId, MailKind kind, string failureType);
}
