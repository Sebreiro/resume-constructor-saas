using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the time convention over the whole model of the host: every moment is stored as UTC ticks in a
/// whole-number column, a moment written with any offset is read back as the same instant in UTC, and the
/// database itself compares and orders moments. The rows of the e-mail queue carry the proofs, because the queue
/// is what asks "which rows are due". The class also proves that a queue row has no column for a token, a link or
/// an address. A test makes its account as a stored row and its queue rows through a context of the host, so
/// nothing but the test changes a queue row.
/// </summary>
public sealed class TimeConventionTests
{
    /// <summary>
    /// Every property of the model that holds a moment, nullable or not, has the UTC ticks conversion and a
    /// whole-number column. The model has such properties, and the time columns of every table of the accounts,
    /// of the library and of the resumes are among them.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_EveryDateTimeOffsetProperty_UsesTheUtcTicksConverter()
    {
        await using var factory = new ResumeApiFactory();
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);

        IProperty[] times = [.. context.Model.GetEntityTypes().SelectMany(selector: TimePropertiesOf)];

        times.ShouldNotBeEmpty();
        string[] columns = [.. times.Select(selector: ColumnOf)];
        foreach (string expected in _timeColumns)
        {
            columns.ShouldContain(expected: expected, comparer: StringComparer.Ordinal);
        }

        foreach (IProperty time in times)
        {
            string column = ColumnOf(property: time);
            time.GetValueConverter().ShouldBeOfType<UtcTicksConverter>(customMessage: column);
            time.GetColumnType().ShouldBe(expected: "INTEGER", customMessage: column);
        }
    }

    /// <summary>
    /// A queue row saved with a due time at the offset +03:00 is read back with the offset zero and the same
    /// instant. The row holds the kind, the account and the language it was made with, is pending, was never
    /// taken and has no attempt.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_TimeWithAnotherOffset_IsReadBackAsTheSameInstantInUtc()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        DateTimeOffset dueAt = _moment.ToOffset(offset: TimeSpan.FromHours(hours: 3));

        await AddAsync(factory: factory, messages: NewMessage(accountId: accountId, dueAt: dueAt));
        OutboxMessage[] stored = await ReadAsync(factory: factory);

        OutboxMessage message = stored.ShouldHaveSingleItem();
        dueAt.Offset.ShouldBe(expected: TimeSpan.FromHours(hours: 3));
        message.DueAt.Offset.ShouldBe(expected: TimeSpan.Zero);
        message.DueAt.UtcTicks.ShouldBe(expected: _moment.UtcTicks);
        message.CreatedAt.Offset.ShouldBe(expected: TimeSpan.Zero);
        message.CreatedAt.UtcTicks.ShouldBe(expected: _createdAt.UtcTicks);
        message.TakenAt.ShouldBeNull();
        message.AccountId.ShouldBe(expected: accountId);
        message.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        message.Language.ShouldBe(expected: TestAccounts.Language);
        message.State.ShouldBe(expected: OutboxState.Pending);
        message.Attempts.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A query of the queue rows that are due at a moment, ordered by their due time, is answered by the
    /// database: its SQL text holds the comparison and the order on the column <c>due_at</c>, and it returns the
    /// two due rows, the earlier one first. The three rows and the moment are written with four different
    /// offsets, chosen so that the order of their local times is the reverse of the order of their instants.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Query_ComparisonAndOrderByTime_RunInTheDatabase()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        OutboxMessage early = NewMessage(
                accountId: accountId,
                dueAt: _moment.AddHours(hours: -1).ToOffset(offset: TimeSpan.FromHours(hours: 3)));
        OutboxMessage atTheMoment = NewMessage(accountId: accountId, dueAt: _moment);
        OutboxMessage late = NewMessage(
                accountId: accountId,
                dueAt: _moment.AddHours(hours: 1).ToOffset(offset: TimeSpan.FromHours(hours: -5)));
        await AddAsync(factory: factory, late, atTheMoment, early);
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        DateTimeOffset moment = _moment.ToOffset(offset: TimeSpan.FromHours(hours: 9));

        IQueryable<Guid> due = context.Set<OutboxMessage>()
                .Where(predicate: message => message.DueAt <= moment)
                .OrderBy(keySelector: message => message.DueAt)
                .Select(selector: message => message.Id);
        string sql = due.ToQueryString();
        Guid[] ids = await due.ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);

        Guid[] expected = [early.Id, atTheMoment.Id];
        sql.ShouldContain(expected: "\"due_at\" <= ", caseSensitivity: Case.Sensitive);
        sql.ShouldContain(expected: "ORDER BY \"o\".\"due_at\"", caseSensitivity: Case.Sensitive);
        ids.ShouldBe(expected: expected);
    }

    /// <summary>
    /// The table of the e-mail queue has exactly nine columns: the id, the account, the kind, the language, the
    /// state, the three times and the attempts. None of them can hold a token, a link or an address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OutboxMessage_Columns_HoldNoTokenLinkOrAddress()
    {
        await using var factory = new ResumeApiFactory();
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);

        IEntityType? entity = context.Model.FindEntityType(type: typeof(OutboxMessage));

        entity.ShouldNotBeNull();
        entity.GetTableName().ShouldBe(expected: "outbox_message");
        string[] columns = [.. entity.GetProperties().Select(selector: property => property.GetColumnName())];
        columns.ShouldBe(expected: _outboxColumns, ignoreOrder: true);
    }

    private const string Email = "queue.owner@example.test";

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _moment = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly string[] _timeColumns =
    [
        "account.created_at",
        "account.lockout_end",
        "account_consent.accepted_at",
        "account_mail_stamp.last_queued_at",
        "change_set.created_at",
        "library_item.created_at",
        "library_item.deleted_at",
        "outbox_message.created_at",
        "outbox_message.due_at",
        "outbox_message.taken_at",
        "resume.created_at",
        "resume.deleted_at",
    ];

    private static readonly string[] _outboxColumns =
    [
        "id",
        "account_id",
        "kind",
        "language",
        "state",
        "created_at",
        "due_at",
        "taken_at",
        "attempts",
    ];

    private static IEnumerable<IProperty> TimePropertiesOf(IEntityType entity)
    {
        return entity.GetProperties().Where(predicate: IsTime);
    }

    private static bool IsTime(IProperty property)
    {
        return property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?);
    }

    private static string ColumnOf(IProperty property)
    {
        return $"{property.DeclaringType.ContainingEntityType.GetTableName()}.{property.GetColumnName()}";
    }

    private static OutboxMessage NewMessage(Guid accountId, DateTimeOffset dueAt)
    {
        return new OutboxMessage(
                id: Guid.CreateVersion7(timestamp: dueAt),
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                language: TestAccounts.Language,
                createdAt: _createdAt,
                dueAt: dueAt);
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

    private static async Task<OutboxMessage[]> ReadAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<OutboxMessage>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }
}
