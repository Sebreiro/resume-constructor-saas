using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Queues an e-mail for an account: the pending row of the e-mail queue together with the mail stamp of the
/// account and the kind, which says when an e-mail of that kind was last queued. The two are always written
/// together, so the stamp never lags behind the queue. The stamp is also the throttle: it keeps the same e-mail
/// from being queued for one account more often than an interval allows. The class works on the context it is
/// given and is no service: the account store calls it with the context of its scope.
/// </summary>
internal static class AccountMailQueue
{
    /// <summary>
    /// Adds the queue row of the first e-mail of its kind for a new account, and the mail stamp of that kind at
    /// the time the row was queued, to the context. It saves nothing: the caller saves both with the account, in
    /// the transaction that makes the account.
    /// </summary>
    /// <param name="context">The context to add the two rows to.</param>
    /// <param name="message">The pending queue row of the e-mail.</param>
    internal static void AddFirst(ResumeDbContext context, OutboxMessage message)
    {
        context.Add(entity: message);
        context.Add(
                entity: new AccountMailStamp(
                        accountId: message.AccountId,
                        kind: message.Kind,
                        lastQueuedAt: message.CreatedAt));
    }

    /// <summary>
    /// Stores the queue row of an e-mail unless an e-mail of its kind was queued for its account less than the
    /// given interval before the row was queued. In one transaction it moves the mail stamp of the account and
    /// the kind to the time of the row, with an update that takes only when the stamp is at least the interval
    /// old, or adds the stamp when the account has none of that kind; the row is stored only when the stamp was
    /// moved or added. An interval of zero or less always stores the row. A call that stores nothing leaves
    /// nothing in the context.
    /// </summary>
    /// <param name="context">The context to write through.</param>
    /// <param name="message">The pending queue row of the e-mail, queued and due now.</param>
    /// <param name="minimumInterval">The least time between two queued e-mails of the kind for the account.</param>
    /// <param name="cancellationToken">A token that cancels the call before the row is stored.</param>
    /// <returns>A task whose result is true when the row was stored, and false when the stamp held it back.</returns>
    internal static async Task<bool> AddUnlessRecentAsync(
            ResumeDbContext context,
            OutboxMessage message,
            TimeSpan minimumInterval,
            CancellationToken cancellationToken)
    {
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(
                cancellationToken: cancellationToken);
        bool stored = false;
        try
        {
            if (await TakeStampAsync(
                    context: context,
                    message: message,
                    minimumInterval: minimumInterval,
                    cancellationToken: cancellationToken))
            {
                context.Add(entity: message);
                await context.SaveChangesAsync(cancellationToken: cancellationToken);
                await transaction.CommitAsync(cancellationToken: cancellationToken);
                stored = true;
            }

            return stored;
        }
        finally
        {
            if (!stored)
            {
                context.ChangeTracker.Clear();
            }
        }
    }

    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "It writes only account_mail_stamp, which holds no data of a library (record 0008).")]
    private static async Task<bool> TakeStampAsync(
            ResumeDbContext context,
            OutboxMessage message,
            TimeSpan minimumInterval,
            CancellationToken cancellationToken)
    {
        Guid accountId = message.AccountId;
        MailKind kind = message.Kind;
        DateTimeOffset now = message.CreatedAt;
        bool always = minimumInterval <= TimeSpan.Zero;
        DateTimeOffset latest = always ? now : now - minimumInterval;

        int moved = await context.Set<AccountMailStamp>()
                .Where(predicate: stamp => stamp.AccountId == accountId
                        && stamp.Kind == kind
                        && (always || stamp.LastQueuedAt <= latest))
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: stamp => stamp.LastQueuedAt,
                                valueExpression: now),
                        cancellationToken: cancellationToken);
        if (moved > 0)
        {
            return true;
        }

        bool held = await context.Set<AccountMailStamp>().AnyAsync(
                predicate: stamp => stamp.AccountId == accountId && stamp.Kind == kind,
                cancellationToken: cancellationToken);
        if (held)
        {
            return false;
        }

        context.Add(entity: new AccountMailStamp(accountId: accountId, kind: kind, lastQueuedAt: now));
        return true;
    }
}
