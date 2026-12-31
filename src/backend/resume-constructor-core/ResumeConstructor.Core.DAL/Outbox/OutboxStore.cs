using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Outbox;

/// <summary>
/// The e-mail queue on the table <c>outbox_message</c>. Each call makes a short-lived context. A change of a row
/// is one conditional statement with the expected state in its filter, never a read followed by a write, so of
/// several callers that try the same change at once the database lets exactly one succeed.
/// </summary>
internal sealed class OutboxStore : IOutboxStore
{
    /// <summary>Initializes a new instance of the <see cref="OutboxStore"/> class.</summary>
    /// <param name="contexts">The factory that makes a short-lived context.</param>
    public OutboxStore(IDbContextFactory<ResumeDbContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OutboxMessageDto>> FindDueAsync(
            DateTimeOffset now,
            int count,
            CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                cancellationToken: cancellationToken);
        OutboxMessage[] due = await context.Set<OutboxMessage>()
                .AsNoTracking()
                .Where(predicate: message => message.State == OutboxState.Pending && message.DueAt <= now)
                .OrderBy(keySelector: message => message.DueAt)
                .ThenBy(keySelector: message => message.Id)
                .Take(count: count)
                .ToArrayAsync(cancellationToken: cancellationToken);
        return [.. due.Select(selector: ToDto)];
    }

    /// <inheritdoc />
    public async Task<bool> TryTakeAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                cancellationToken: cancellationToken);
        int taken = await context.Set<OutboxMessage>()
                .Where(predicate: message => message.Id == id && message.State == OutboxState.Pending)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters
                                .SetProperty(
                                        propertyExpression: message => message.State,
                                        valueExpression: OutboxState.Taken)
                                .SetProperty(propertyExpression: message => message.TakenAt, valueExpression: now)
                                .SetProperty(
                                        propertyExpression: message => message.Attempts,
                                        valueExpression: message => message.Attempts + 1),
                        cancellationToken: cancellationToken);
        return taken == 1;
    }

    /// <inheritdoc />
    public Task<int> ReleaseExpiredAsync(DateTimeOffset takenAtOrBefore, CancellationToken cancellationToken)
    {
        return Task.FromResult(result: 0);
    }

    /// <inheritdoc />
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RescheduleAsync(Guid id, DateTimeOffset dueAt, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ParkAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private readonly IDbContextFactory<ResumeDbContext> _contexts;

    private static OutboxMessageDto ToDto(OutboxMessage message)
    {
        return new OutboxMessageDto(
                id: message.Id,
                accountId: message.AccountId,
                kind: message.Kind,
                language: message.Language,
                attempts: message.Attempts);
    }
}
