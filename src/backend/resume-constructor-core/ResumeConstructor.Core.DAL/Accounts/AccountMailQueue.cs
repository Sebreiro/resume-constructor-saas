using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Queues an e-mail for an account: the pending row of the e-mail queue together with the mail stamp of the
/// account and the kind, which says when an e-mail of that kind was last queued. The two are always written
/// together, so the stamp never lags behind the queue. The class works on the context it is given and is no
/// service: the account store calls it with the context of its scope.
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
}
