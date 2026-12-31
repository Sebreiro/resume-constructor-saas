using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Outbox;

/// <summary>
/// Proofs of the queue port <see cref="IOutboxStore"/> on the database of a test host: which rows are due and in
/// which order, and that a row is taken by exactly one caller. A test makes its account as a stored row and its
/// queue rows through a context of the host, calls no route, and asserts only on the rows it added, by id. Every
/// moment of the tests lies far in the future, so nothing that reads the real clock finds a row of a test due.
/// </summary>
public sealed class OutboxStoreTests
{
    /// <summary>
    /// Of three pending rows, one due an hour before the moment, one due two hours before it and one due an hour
    /// after it, the answer holds the first two, the earlier one first. A listed row carries the account, the
    /// kind, the language and the attempts of its stored row.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindDueAsync_PendingRows_ReturnsTheDueOnesOldestFirst()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        OutboxMessage dueBefore = NewMessage(accountId: accountId, dueAt: _now.AddHours(hours: -1));
        OutboxMessage dueEarlier = NewMessage(
                accountId: accountId,
                dueAt: _now.AddHours(hours: -2),
                kind: MailKind.ResetPassword);
        OutboxMessage dueLater = NewMessage(accountId: accountId, dueAt: _now.AddHours(hours: 1));
        await AddAsync(factory: factory, dueLater, dueBefore, dueEarlier);

        IReadOnlyList<OutboxMessageDto> due = await StoreOf(factory: factory).FindDueAsync(
                now: _now,
                count: 10,
                cancellationToken: TestContext.Current.CancellationToken);

        Guid[] expected = [dueEarlier.Id, dueBefore.Id];
        IdsOf(messages: due).ShouldBe(expected: expected);
        OutboxMessageDto first = due[0];
        first.AccountId.ShouldBe(expected: accountId);
        first.Kind.ShouldBe(expected: MailKind.ResetPassword);
        first.Language.ShouldBe(expected: TestAccounts.Language);
        first.Attempts.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Of three pending rows that are due at the same moment, a call for two rows answers two: the ones with the
    /// two lowest ids, in the order of their ids.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindDueAsync_Count_LimitsTheAnswer()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        DateTimeOffset dueAt = _now.AddHours(hours: -1);
        OutboxMessage first = NewMessage(id: IdAt(moment: _now), accountId: accountId, dueAt: dueAt);
        OutboxMessage second = NewMessage(
                id: IdAt(moment: _now.AddSeconds(seconds: 1)),
                accountId: accountId,
                dueAt: dueAt);
        OutboxMessage third = NewMessage(
                id: IdAt(moment: _now.AddSeconds(seconds: 2)),
                accountId: accountId,
                dueAt: dueAt);
        await AddAsync(factory: factory, third, first, second);

        IReadOnlyList<OutboxMessageDto> due = await StoreOf(factory: factory).FindDueAsync(
                now: _now,
                count: 2,
                cancellationToken: TestContext.Current.CancellationToken);

        Guid[] expected = [first.Id, second.Id];
        IdsOf(messages: due).ShouldBe(expected: expected);
    }

    /// <summary>
    /// Of three rows that are due, one pending, one taken and one parked, the answer holds only the pending one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindDueAsync_TakenAndParkedRows_AreLeftOut()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        DateTimeOffset dueAt = _now.AddHours(hours: -1);
        OutboxMessage pending = NewMessage(accountId: accountId, dueAt: dueAt);
        OutboxMessage taken = NewMessage(accountId: accountId, dueAt: dueAt);
        OutboxMessage parked = NewMessage(accountId: accountId, dueAt: dueAt);
        await AddAsync(factory: factory, pending, taken, parked);
        await SetStateAsync(factory: factory, id: taken.Id, state: OutboxState.Taken);
        await SetStateAsync(factory: factory, id: parked.Id, state: OutboxState.Parked);

        IReadOnlyList<OutboxMessageDto> due = await StoreOf(factory: factory).FindDueAsync(
                now: _now,
                count: 10,
                cancellationToken: TestContext.Current.CancellationToken);

        Guid[] expected = [pending.Id];
        IdsOf(messages: due).ShouldBe(expected: expected);
    }

    /// <summary>
    /// Taking a pending row answers true, and the stored row is taken, has the given moment as its taken time and
    /// has one attempt. Its due time is not changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TryTakeAsync_PendingRow_TakesItAndCountsTheAttempt()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        DateTimeOffset dueAt = _now.AddHours(hours: -1);
        OutboxMessage message = NewMessage(accountId: accountId, dueAt: dueAt);
        await AddAsync(factory: factory, message);

        bool took = await StoreOf(factory: factory).TryTakeAsync(
                id: message.Id,
                now: _now,
                cancellationToken: TestContext.Current.CancellationToken);

        took.ShouldBeTrue();
        OutboxMessage stored = await ReadAsync(factory: factory, id: message.Id);
        stored.State.ShouldBe(expected: OutboxState.Taken);
        stored.TakenAt.ShouldBe(expected: _now);
        stored.Attempts.ShouldBe(expected: 1);
        stored.DueAt.ShouldBe(expected: dueAt);
    }

    /// <summary>
    /// Taking a row that is already taken answers false and changes nothing: the row keeps the taken time of the
    /// first taker and its one attempt.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TryTakeAsync_TakenRow_AnswersFalse()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        OutboxMessage message = NewMessage(accountId: accountId, dueAt: _now.AddHours(hours: -1));
        await AddAsync(factory: factory, message);
        IOutboxStore store = StoreOf(factory: factory);
        bool first = await store.TryTakeAsync(
                id: message.Id,
                now: _now,
                cancellationToken: TestContext.Current.CancellationToken);

        bool second = await store.TryTakeAsync(
                id: message.Id,
                now: _now.AddMinutes(minutes: 1),
                cancellationToken: TestContext.Current.CancellationToken);

        first.ShouldBeTrue();
        second.ShouldBeFalse();
        OutboxMessage stored = await ReadAsync(factory: factory, id: message.Id);
        stored.State.ShouldBe(expected: OutboxState.Taken);
        stored.TakenAt.ShouldBe(expected: _now);
        stored.Attempts.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Eight callers try to take one pending row at the same time: one answers true and seven answer false, and
    /// the stored row is taken and has one attempt. The race is small on purpose, because the database lets one
    /// writer in at a time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TryTakeAsync_EightCallersAtOnce_ExactlyOneTakes()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        OutboxMessage message = NewMessage(accountId: accountId, dueAt: _now.AddHours(hours: -1));
        await AddAsync(factory: factory, message);
        IOutboxStore store = StoreOf(factory: factory);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var start = new TaskCompletionSource(creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool>[] callers =
        [
            .. Enumerable.Range(start: 0, count: Callers).Select(selector: _ => TakeAfterAsync(
                    store: store,
                    start: start.Task,
                    id: message.Id,
                    cancellationToken: cancellationToken)),
        ];

        start.SetResult();
        bool[] answers = await Task.WhenAll(tasks: callers);

        answers.Count(predicate: answer => answer).ShouldBe(expected: 1);
        answers.Count(predicate: answer => !answer).ShouldBe(expected: Callers - 1);
        OutboxMessage stored = await ReadAsync(factory: factory, id: message.Id);
        stored.State.ShouldBe(expected: OutboxState.Taken);
        stored.TakenAt.ShouldBe(expected: _now);
        stored.Attempts.ShouldBe(expected: 1);
    }

    private const string Email = "queue.owner@example.test";

    private const int Callers = 8;

    private static readonly DateTimeOffset _createdAt = new(
            year: 2100,
            month: 6,
            day: 14,
            hour: 9,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _now = new(
            year: 2100,
            month: 6,
            day: 15,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static IOutboxStore StoreOf(ResumeApiFactory factory)
    {
        return factory.Services.GetRequiredService<IOutboxStore>();
    }

    private static Guid IdAt(DateTimeOffset moment)
    {
        return Guid.CreateVersion7(timestamp: moment);
    }

    private static OutboxMessage NewMessage(Guid accountId, DateTimeOffset dueAt)
    {
        return NewMessage(accountId: accountId, dueAt: dueAt, kind: MailKind.VerifyEmail);
    }

    private static OutboxMessage NewMessage(Guid accountId, DateTimeOffset dueAt, MailKind kind)
    {
        return new OutboxMessage(
                id: IdAt(moment: dueAt),
                accountId: accountId,
                kind: kind,
                language: TestAccounts.Language,
                createdAt: _createdAt,
                dueAt: dueAt);
    }

    private static OutboxMessage NewMessage(Guid id, Guid accountId, DateTimeOffset dueAt)
    {
        return new OutboxMessage(
                id: id,
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                language: TestAccounts.Language,
                createdAt: _createdAt,
                dueAt: dueAt);
    }

    private static Guid[] IdsOf(IReadOnlyList<OutboxMessageDto> messages)
    {
        return [.. messages.Select(selector: message => message.Id)];
    }

    private static async Task<bool> TakeAfterAsync(
            IOutboxStore store,
            Task start,
            Guid id,
            CancellationToken cancellationToken)
    {
        await start.WaitAsync(cancellationToken: cancellationToken);
        return await store.TryTakeAsync(id: id, now: _now, cancellationToken: cancellationToken);
    }

    private static async Task<ResumeDbContext> CreateContextAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task AddAsync(ResumeApiFactory factory, params OutboxMessage[] messages)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        context.Set<OutboxMessage>().AddRange(entities: messages);
        await context.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task<OutboxMessage> ReadAsync(ResumeApiFactory factory, Guid id)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<OutboxMessage>().AsNoTracking().SingleAsync(
                predicate: message => message.Id == id,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task SetStateAsync(ResumeApiFactory factory, Guid id, OutboxState state)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        int changed = await context.Set<OutboxMessage>()
                .Where(predicate: message => message.Id == id)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: message => message.State,
                                valueExpression: state),
                        cancellationToken: TestContext.Current.CancellationToken);
        changed.ShouldBe(expected: 1);
    }
}
