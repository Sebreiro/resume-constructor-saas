using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.Integration.Abstractions.Mail;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Sends the queued e-mails that are due, one pass at a time. A pass gives back the rows whose taker did not
/// finish within the time-out, lists the due rows and, for each, takes it, composes its e-mail, hands the e-mail
/// to the mail port and deletes the row. A row is taken before anything is sent, so two senders never send the
/// same row at the same time; a row whose e-mail was sent and whose delete failed is sent again after the
/// time-out, so an e-mail leaves at least once. A row whose e-mail could not be sent does not stop the pass: it
/// becomes pending again with a due time that <see cref="RetryDelay"/> moves further away with every failed
/// try, and the try that reaches the number of tries of the settings parks it, so it is never sent again. Only
/// a failure of the mail port is a failed send. An e-mail is composed before anything is handed to the mail
/// port, and composing reads the account and makes the token of a link through the account port: a failure
/// there is a failure of the stored data, as one of the queue is, so it ends the pass and is passed on. Its row
/// is neither delayed nor parked: it stays taken, and a later pass gives it back after the time-out.
/// </summary>
internal sealed class OutboxSender
{
    /// <summary>Initializes a new instance of the <see cref="OutboxSender"/> class.</summary>
    /// <param name="outboxStore">The port of the e-mail queue.</param>
    /// <param name="accountStore">The port that finds the account of a row.</param>
    /// <param name="composer">The composer that turns a row into an e-mail.</param>
    /// <param name="mailSender">The mail port the e-mails leave through.</param>
    /// <param name="options">
    /// The settings that hold the time-out of a taken row, the number of tries and the base delay between them.
    /// </param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    /// <param name="logger">The logger that gets the lines of a sent, of a failed and of a parked e-mail.</param>
    public OutboxSender(
            IOutboxStore outboxStore,
            IAccountStore accountStore,
            MailComposer composer,
            IMailSender mailSender,
            IOptions<MailOptions> options,
            TimeProvider timeProvider,
            ILogger<OutboxSender> logger)
    {
        _outboxStore = outboxStore;
        _accountStore = accountStore;
        _composer = composer;
        _mailSender = mailSender;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Runs one pass: gives back the rows taken longer ago than the time-out and sends up to twenty rows that
    /// are due. An e-mail that the mail port does not take is logged, its row is tried again later or parked,
    /// and the pass goes on with the next row; a failure of the queue itself, or of the account port while an
    /// e-mail is composed, is passed on to the caller.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the pass; a cancelled pass is passed on.</param>
    /// <returns>A task that completes when the pass is over.</returns>
    internal async Task SendDueAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        _ = await _outboxStore.ReleaseExpiredAsync(
                takenAtOrBefore: now - _options.TakeTimeout,
                cancellationToken: cancellationToken);
        IReadOnlyList<OutboxMessageDto> due = await _outboxStore.FindDueAsync(
                now: now,
                count: RowsInOnePass,
                cancellationToken: cancellationToken);
        foreach (OutboxMessageDto message in due)
        {
            await TrySendAsync(message: message, cancellationToken: cancellationToken);
        }
    }

    private const int RowsInOnePass = 20;

    private readonly IOutboxStore _outboxStore;
    private readonly IAccountStore _accountStore;
    private readonly MailComposer _composer;
    private readonly IMailSender _mailSender;
    private readonly MailOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxSender> _logger;

    private async Task TrySendAsync(OutboxMessageDto message, CancellationToken cancellationToken)
    {
        bool isTaken = await _outboxStore.TryTakeAsync(
                id: message.Id,
                now: _timeProvider.GetUtcNow(),
                cancellationToken: cancellationToken);
        if (!isTaken)
        {
            return;
        }

        MailMessageDto? mail = await ComposeAsync(message: message, cancellationToken: cancellationToken);
        bool isDone = mail is null
                || await TryHandOverAsync(message: message, mail: mail, cancellationToken: cancellationToken);
        if (isDone)
        {
            await _outboxStore.DeleteAsync(id: message.Id, cancellationToken: cancellationToken);
        }
    }

    private async Task<bool> TryHandOverAsync(
            OutboxMessageDto message,
            MailMessageDto mail,
            CancellationToken cancellationToken)
    {
        try
        {
            await _mailSender.SendAsync(message: mail, cancellationToken: cancellationToken);
        }
        catch (Exception exception)
                when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            await RetryOrParkAsync(
                    message: message,
                    failureType: exception.GetType().ToString(),
                    cancellationToken: cancellationToken);
            return false;
        }

        MailLog.MailHandedOver(logger: _logger, messageId: message.Id, kind: message.Kind);
        return true;
    }

    private async Task RetryOrParkAsync(
            OutboxMessageDto message,
            string failureType,
            CancellationToken cancellationToken)
    {
        int failedTry = message.Attempts + 1;
        if (failedTry < _options.MaxAttempts)
        {
            TimeSpan delay = RetryDelay.For(attempts: failedTry, baseDelay: _options.RetryBaseDelay);
            await _outboxStore.RescheduleAsync(
                    id: message.Id,
                    dueAt: _timeProvider.GetUtcNow() + delay,
                    cancellationToken: cancellationToken);
            MailLog.SendFailed(
                    logger: _logger,
                    messageId: message.Id,
                    kind: message.Kind,
                    failureType: failureType);
            return;
        }

        await _outboxStore.ParkAsync(id: message.Id, cancellationToken: cancellationToken);
        MailLog.SendParked(logger: _logger, messageId: message.Id, kind: message.Kind, failureType: failureType);
    }

    private async Task<MailMessageDto?> ComposeAsync(OutboxMessageDto message, CancellationToken cancellationToken)
    {
        AccountDto? account = await _accountStore.FindByIdAsync(
                accountId: message.AccountId,
                cancellationToken: cancellationToken);
        return account is null
                ? null
                : await _composer.ComposeAsync(
                        message: message,
                        account: account,
                        cancellationToken: cancellationToken);
    }
}
