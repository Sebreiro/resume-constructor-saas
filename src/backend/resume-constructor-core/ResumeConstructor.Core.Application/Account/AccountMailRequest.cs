using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Mail;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Queues an e-mail of one kind for an account on the request of a user, for the use cases that send an e-mail
/// again or on demand. It asks the account port to queue the e-mail, at most once in the mail interval of
/// <see cref="AccountOptions"/>, and when the port stored a queue row it notifies <see cref="OutboxSignal"/>, so
/// the mail worker sends the e-mail at once and not at its next poll. A request that queued nothing notifies
/// nobody. It answers nothing: a caller ends alike whether an e-mail was queued or not, and it writes no log
/// line.
/// </summary>
internal sealed class AccountMailRequest
{
    /// <summary>Initializes a new instance of the <see cref="AccountMailRequest"/> class.</summary>
    /// <param name="accountStore">The port that queues the e-mails of an account.</param>
    /// <param name="accountOptions">The numbers of the account rules, with the mail interval.</param>
    /// <param name="outboxSignal">The signal that tells the mail worker of a queued e-mail.</param>
    public AccountMailRequest(
            IAccountStore accountStore,
            IOptions<AccountOptions> accountOptions,
            OutboxSignal outboxSignal)
    {
        _accountStore = accountStore;
        _accountOptions = accountOptions.Value;
        _outboxSignal = outboxSignal;
    }

    /// <summary>
    /// Queues the e-mail of the given kind for the account, unless one of that kind was queued for it within
    /// the mail interval, and tells the mail worker when a row was queued.
    /// </summary>
    /// <param name="accountId">The id of the account the e-mail goes to.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="cancellationToken">A token that cancels the call before the e-mail is queued.</param>
    /// <returns>A task that completes when the request is taken.</returns>
    internal async Task QueueAsync(Guid accountId, MailKind kind, CancellationToken cancellationToken)
    {
        bool isQueued = await _accountStore.QueueMailAsync(
                accountId: accountId,
                kind: kind,
                minimumInterval: _accountOptions.MailInterval,
                cancellationToken: cancellationToken);
        if (isQueued)
        {
            _outboxSignal.Notify();
        }
    }

    private readonly IAccountStore _accountStore;
    private readonly AccountOptions _accountOptions;
    private readonly OutboxSignal _outboxSignal;
}
