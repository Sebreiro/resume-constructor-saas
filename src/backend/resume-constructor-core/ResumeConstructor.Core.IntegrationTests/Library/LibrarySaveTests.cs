using System;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the saves of a library that go wrong: one whose record cannot be written, one that another save beat,
/// and one that forgets the record or makes one by hand. Each time the library is either changed whole with its
/// record, or it is as it was. SQLite lets one writer in at a time, so a save that comes in between is made by the
/// test, just before the transaction of the first one starts.
/// </summary>
public sealed class LibrarySaveTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="LibrarySaveTests"/> class.</summary>
    public LibrarySaveTests()
    {
        _host = new ResumeApiFactory(testServices: services =>
        {
            _seam.AddTo(services: services);
            _failingLog.AddTo(services: services);
            services.ConfigureDbContext<ResumeDbContext>(
                    optionsAction: options => options.AddInterceptors(_secondRead),
                    optionsLifetime: ServiceLifetime.Singleton);
            services.AddSingleton<ILoggerProvider>(implementationInstance: _logs);
        });
    }

    /// <summary>
    /// When the record of a change cannot be written, nothing of the change is stored: the edited job keeps its
    /// values, and the revision and the changes are as before. The error reaches the caller after the last try.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_LogCannotBeWritten_StoresNothingAtAll()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await AddJobAsync(accountId: accountId, company: "First Ltd");
        _failingLog.IsFailing = true;

        _ = await Should.ThrowAsync<DbUpdateException>(actual: () => EditJobAsync(
                accountId: accountId,
                jobId: jobId,
                company: "Second Ltd"));
        _ = await Should.ThrowAsync<DbUpdateException>(actual: () => AddJobAsync(
                accountId: accountId,
                company: "Third Ltd"));

        _failingLog.Failures.ShouldBe(expected: 2 * Tries);
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// Another save that comes in between the read and the write of a change loses nothing: the change is made again
    /// on the fresh library, both jobs are stored, and the changes have the numbers 1 and 2. One line of the log
    /// tells of the beaten try and of nothing else.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AnotherSaveBetweenTheReadAndTheWrite_KeepsBoth()
    {
        Guid accountId = await AddAccountAsync();
        DoBeforeTheNextWrite(act: () => AddJobAsync(accountId: accountId, company: "Other Ltd"));

        int runs = await AddJobAndCountRunsAsync(accountId: accountId, company: "Own Ltd");

        runs.ShouldBe(expected: 2);
        await ShouldHoldAsync(accountId: accountId, companies: ["Other Ltd", "Own Ltd"], changes: 2);
        LoggedEntry line = _logs.Entries
                .Where(predicate: entry => entry.EventId == DalLog.LibrarySaveBeatenEventId)
                .ShouldHaveSingleItem();
        line.Level.ShouldBe(expected: LogLevel.Information);
        line.Text.ShouldContain(expected: "The try 1 to save a library", caseSensitivity: Case.Sensitive);
        line.Text.ShouldNotContain(expected: "Ltd", caseSensitivity: Case.Insensitive);
        line.Text.ShouldNotContain(expected: accountId.ToString(), caseSensitivity: Case.Insensitive);
        line.Text.ShouldNotContain(expected: "Exception", caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// When the other save changed the same job, the second try sees its new version and is refused, so the other
    /// text is not written over.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AnotherSaveChangedTheSameItem_AnswersVersionChanged()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await AddJobAsync(accountId: accountId, company: "First Ltd");
        DoBeforeTheNextWrite(act: () => EditJobAsync(accountId: accountId, jobId: jobId, company: "Other Ltd"));

        LibraryChangeResult result = await EditJobAsync(accountId: accountId, jobId: jobId, company: "Own Ltd");

        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.VersionChanged);
        await ShouldHoldAsync(accountId: accountId, companies: ["Other Ltd"], changes: 2);
    }

    /// <summary>
    /// The counter is read before the items, so a save that comes in between these two reads is seen as well: the
    /// change is made again and is refused, because the job has another version now.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AnotherSaveBetweenTheReads_AnswersVersionChanged()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await AddJobAsync(accountId: accountId, company: "First Ltd");
        _secondRead.Act = () => EditJobAsync(accountId: accountId, jobId: jobId, company: "Other Ltd");

        LibraryChangeResult result = await EditJobAsync(accountId: accountId, jobId: jobId, company: "Own Ltd");

        _secondRead.Act.ShouldBeNull();
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.VersionChanged);
        await ShouldHoldAsync(accountId: accountId, companies: ["Other Ltd"], changes: 2);
    }

    /// <summary>Two first changes of a library at the same moment are both stored, one after the other.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_FirstChangeOfALibraryTwiceAtOnce_KeepsBoth()
    {
        Guid accountId = await AddAccountAsync();
        var gate = new PairGate();
        _seam.BeforeWrite = gate.PassAsync;

        int[] runs = await Task.WhenAll(
                AddJobAndCountRunsAsync(accountId: accountId, company: "One Ltd"),
                AddJobAndCountRunsAsync(accountId: accountId, company: "Two Ltd"));

        runs.ShouldBe(expected: [1, 2], ignoreOrder: true);
        await ShouldHoldAsync(accountId: accountId, companies: ["One Ltd", "Two Ltd"], changes: 2);
    }

    /// <summary>
    /// Five changes that all read the library before the first of them writes are all stored, and their numbers have
    /// no gap. None of them needs more tries than there are writers.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_FiveAtOnce_AllHoldWithoutAGap()
    {
        string[] companies = ["A Ltd", "B Ltd", "C Ltd", "D Ltd", "E Ltd"];
        Guid accountId = await AddAccountAsync();
        var gate = new StartGate(calls: companies.Length);
        _seam.BeforeWrite = gate.PassAsync;

        int[] runs = await Task.WhenAll(tasks: companies.Select(selector: company =>
                AddJobAndCountRunsAsync(accountId: accountId, company: company)));

        runs.Count(predicate: count => count == 1).ShouldBe(expected: 1);
        runs.ShouldAllBe(elementPredicate: count => count <= Tries);
        await ShouldHoldAsync(accountId: accountId, companies: companies, changes: companies.Length);
    }

    /// <summary>
    /// A change that another save beats at every try ends with an error after five tries, and nothing of it is
    /// stored. The five other saves hold.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_BeatenFiveTimes_Throws()
    {
        Guid accountId = await AddAccountAsync();
        int others = 0;
        DoBeforeEveryWrite(act: () => AddJobAsync(accountId: accountId, company: $"Other {++others} Ltd"));

        _ = await Should.ThrowAsync<DbUpdateException>(
                actual: () => AddJobAsync(accountId: accountId, company: "Own Ltd"));

        others.ShouldBe(expected: Tries);
        await ShouldHoldAsync(
                accountId: accountId,
                companies: ["Other 1 Ltd", "Other 2 Ltd", "Other 3 Ltd", "Other 4 Ltd", "Other 5 Ltd"],
                changes: Tries);
    }

    /// <summary>
    /// When the account is deleted in between, the next try finds no account: the answer is nothing, and no row of a
    /// library is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AccountDeletedMeanwhile_AnswersNothingAndStoresNothing()
    {
        Guid accountId = await AddAccountAsync();
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 2);
        DoBeforeTheNextWrite(act: () => DeleteAccountAsync(accountId: accountId));
        int runs = 0;

        LibraryChangeResult? result = await Store.ChangeAsync(
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: (library, _) =>
                {
                    runs++;
                    return LibraryFiller.AddJob(library: library, job: seeds[0], role: seeds[1], company: "Own Ltd");
                },
                cancellationToken: Token);
        UserLibrary? library = await Store.ReadAsync(accountId: accountId, cancellationToken: Token);

        result.ShouldBeNull();
        library.ShouldBeNull();
        runs.ShouldBe(expected: 1);
        (await CountRowsOfEveryoneAsync()).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A save that adds, changes or removes a row of a library in a context where nobody named an action throws and
    /// stores nothing. The error names the kind of the row and nothing that a user typed.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_LibraryRowWithoutAnAction_Throws(bool isAsync)
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext adding = await OpenAsync(accountId: accountId);
        ProfileValues values = ProfileValues.Check(fullName: "Ada Example", location: null).Values.ShouldNotBeNull();
        adding.Add(entity: new Profile(accountId: accountId, values: values));
        await using ResumeDbContext changing = await OpenAsync(accountId: accountId);
        (await ReadJobAsync(context: changing)).Edit(values: LibraryFiller.JobOf(company: "Typed Ltd"))
                .ShouldBeTrue();
        await using ResumeDbContext deleting = await OpenAsync(accountId: accountId);
        deleting.Remove(entity: await deleting.Set<Role>().SingleAsync(cancellationToken: Token));

        await ShouldBeRefusedAsync(context: adding, isAsync: isAsync, kind: nameof(Profile));
        InvalidOperationException error = await ShouldBeRefusedAsync(
                context: changing,
                isAsync: isAsync,
                kind: nameof(Job));
        await ShouldBeRefusedAsync(context: deleting, isAsync: isAsync, kind: nameof(Role));

        error.Message.ShouldContain(expected: "without an action", caseSensitivity: Case.Sensitive);
        error.ToString().ShouldNotContain(expected: "Typed", caseSensitivity: Case.Insensitive);
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// A stored change and a stored entry are never changed and never deleted: the save throws, also under an action
    /// and beside a real change, and the log stays as it was.
    /// </summary>
    /// <param name="isEntry">Whether the row is an entry; otherwise it is the change.</param>
    /// <param name="isDeleted">Whether the row is deleted; otherwise it is changed.</param>
    /// <param name="hasAction">Whether the context has an action and a real change.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    [InlineData(false, false, false)]
    public async Task SaveChanges_ChangedOrDeletedLogRow_Throws(bool isEntry, bool isDeleted, bool hasAction)
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        object row = isEntry
                ? await context.Set<ChangeEntry>().FirstAsync(
                        predicate: entry => entry.Kind == ChangedItemKind.Job,
                        cancellationToken: Token)
                : await context.Set<ChangeSet>().SingleAsync(cancellationToken: Token);
        if (isDeleted)
        {
            context.Remove(entity: row);
        }
        else
        {
            context.Entry(entity: row)
                    .Property(propertyName: isEntry ? nameof(ChangeEntry.After) : nameof(ChangeSet.Number))
                    .CurrentValue = isEntry ? "{}" : 7;
        }

        if (hasAction)
        {
            await ChangeTheJobAsync(context: context);
        }

        await ShouldBeRefusedAsync(
                context: context,
                isAsync: true,
                kind: isEntry ? nameof(ChangeEntry) : nameof(ChangeSet));
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// A change and an entry that somebody adds by hand are not stored: the save throws, also under an action and
    /// beside a real change, so no record exists without its change.
    /// </summary>
    /// <param name="isEntry">Whether the row is an entry of the stored change; otherwise it is a change.</param>
    /// <param name="hasAction">Whether the context has an action and a real change.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task SaveChanges_LogRowThatTheCaptureDidNotMake_Throws(bool isEntry, bool hasAction)
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        ChangeSet stored = await context.Set<ChangeSet>().SingleAsync(cancellationToken: Token);
        object row = isEntry
                ? new ChangeEntry(
                        changeSet: stored,
                        kind: ChangedItemKind.Job,
                        itemId: Guid.NewGuid(),
                        before: null,
                        after: "{}")
                : new ChangeSet(
                        accountId: accountId,
                        id: Guid.NewGuid(),
                        scope: ChangeScope.Library,
                        scopeId: accountId,
                        number: 7,
                        action: ChangeAction.JobEdited,
                        createdAt: _changedAt);
        context.Add(entity: row);
        if (hasAction)
        {
            await ChangeTheJobAsync(context: context);
        }

        await ShouldBeRefusedAsync(
                context: context,
                isAsync: true,
                kind: isEntry ? nameof(ChangeEntry) : nameof(ChangeSet));
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// A context whose save failed is not saved again: it still holds the record of the lost change, so a second save
    /// throws, also when the change is begun again. Nothing of it is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_AfterAFailedSave_Throws()
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        await ChangeTheJobAsync(context: context);
        _failingLog.IsFailing = true;
        _ = await Should.ThrowAsync<DbUpdateException>(
                actual: () => context.SaveChangesAsync(cancellationToken: Token));
        _failingLog.IsFailing = false;

        await ShouldBeRefusedAsync(context: context, isAsync: true, kind: nameof(ChangeSet));
        context.BeginChange(stamp: NewStamp());
        await ShouldBeRefusedAsync(context: context, isAsync: true, kind: nameof(ChangeSet));

        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// A library that is changed in a context that did not read its counter is not saved, because a save in between
    /// would stay unseen.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_WithoutTheCounter_Throws()
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        (await ReadJobAsync(context: context)).Edit(values: LibraryFiller.JobOf(company: "Typed Ltd")).ShouldBeTrue();
        context.BeginChange(stamp: NewStamp());

        await ShouldBeRefusedAsync(context: context, isAsync: true, kind: "counter");
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>
    /// A revision that somebody raises or lowers by hand, and a counter that somebody deletes, are not saved: the save
    /// throws, also under an action and beside a real change. So every revision has its change, and the order of the
    /// changes has no gap.
    /// </summary>
    /// <param name="revision">The revision to set, where 1 is stored, or nothing for a counter that is deleted.</param>
    /// <param name="hasAction">Whether the context has an action and a real change.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(2, true)]
    [InlineData(2, false)]
    [InlineData(0, true)]
    [InlineData(0, false)]
    [InlineData(null, true)]
    [InlineData(null, false)]
    public async Task SaveChanges_CounterChangedByHand_Throws(int? revision, bool hasAction)
    {
        Guid accountId = await AddAccountAsync();
        await AddJobAsync(accountId: accountId, company: "First Ltd");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        LibraryCounter counter = await context.Set<LibraryCounter>().SingleAsync(cancellationToken: Token);
        if (revision is int number)
        {
            context.Entry(entity: counter).Property(propertyExpression: row => row.Revision).CurrentValue = number;
        }
        else
        {
            context.Remove(entity: counter);
        }

        if (hasAction)
        {
            await ChangeTheJobAsync(context: context);
        }

        await ShouldBeRefusedAsync(context: context, isAsync: true, kind: nameof(LibraryCounter));
        await ShouldHoldAsync(accountId: accountId, companies: ["First Ltd"], changes: 1);
    }

    /// <summary>A new counter starts at zero: one that somebody raised before its first save is not stored.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_NewCounterRaisedByHand_Throws()
    {
        Guid accountId = await AddAccountAsync();
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        var counter = new LibraryCounter(accountId: accountId);
        counter.RaiseRevision();
        context.Add(entity: counter);

        await ShouldBeRefusedAsync(context: context, isAsync: true, kind: nameof(LibraryCounter));
        (await CountRowsOfEveryoneAsync()).ShouldBe(expected: 0);
    }

    /// <summary>An action counts for one save, and a second one before that save throws.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task BeginChange_BeforeTheSaveOfTheLast_Throws()
    {
        await using ResumeDbContext context = await OpenAsync(accountId: Guid.NewGuid());
        context.BeginChange(stamp: NewStamp());

        _ = Should.Throw<InvalidOperationException>(actual: () => context.BeginChange(stamp: NewStamp()));
        await context.SaveChangesAsync(cancellationToken: Token);
        Should.NotThrow(action: () => context.BeginChange(stamp: NewStamp()));
    }

    /// <summary>
    /// A deleted item that comes back is recorded as a new one, with no state before. While it stays deleted, no
    /// state could show another change of it, so such a save throws.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_DeletedItem_ComesBackWithARecordAndChangesOnlySo()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await AddJobAsync(accountId: accountId, company: "First Ltd");
        await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobDeleted,
                change: library => library.Delete<Job>(id: jobId, version: 1, deletedAt: _changedAt));
        await using ResumeDbContext changing = await OpenAsync(accountId: accountId);
        await ChangeTheJobAsync(context: changing);
        await using ResumeDbContext returning = await OpenAsync(accountId: accountId);
        await ChangeTheJobAsync(context: returning);
        Job job = await ReadJobAsync(context: returning);
        returning.Entry(entity: job).Property(propertyExpression: row => row.DeletedAt).CurrentValue = null;

        await ShouldBeRefusedAsync(context: changing, isAsync: true, kind: nameof(Job));
        await returning.SaveChangesAsync(cancellationToken: Token);

        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        ChangeSet last = await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: change => change.Entries)
                .SingleAsync(predicate: change => change.Number == 3, cancellationToken: Token);
        ChangeEntry entry = last.Entries.ShouldHaveSingleItem();
        entry.ItemId.ShouldBe(expected: jobId);
        entry.Before.ShouldBeNull();
        entry.After.ShouldNotBeNull().ShouldContain(expected: "Typed Ltd", caseSensitivity: Case.Sensitive);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        _logs.Dispose();
    }

    /// <summary>The number of tries of a change.</summary>
    private const int Tries = 5;

    private static readonly DateTimeOffset _changedAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private readonly WriteSeam _seam = new();
    private readonly FailingLogInterceptor _failingLog = new();
    private readonly SecondReadInterceptor _secondRead = new();
    private readonly EveryLogEntry _logs = new();
    private readonly ResumeApiFactory _host;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private ILibraryStore Store
    {
        get { return _host.Services.GetRequiredService<ILibraryStore>(); }
    }

    private static ChangeStamp NewStamp()
    {
        return new ChangeStamp(
                scope: ChangeScope.Library,
                action: ChangeAction.JobEdited,
                changedAt: _changedAt);
    }

    private static async Task<Job> ReadJobAsync(ResumeDbContext context)
    {
        return await context.Set<Job>()
                .IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])
                .SingleAsync(cancellationToken: Token);
    }

    /// <summary>Reads the counter and the only job, edits the job and names an action, as the store does.</summary>
    private static async Task ChangeTheJobAsync(ResumeDbContext context)
    {
        await context.Set<LibraryCounter>().LoadAsync(cancellationToken: Token);
        Job job = await ReadJobAsync(context: context);
        job.Edit(values: LibraryFiller.JobOf(company: "Typed Ltd")).ShouldBeTrue();
        context.BeginChange(stamp: NewStamp());
    }

    private static async Task<InvalidOperationException> ShouldBeRefusedAsync(
            ResumeDbContext context,
            bool isAsync,
            string kind)
    {
        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(actual: async () =>
        {
            if (isAsync)
            {
                await context.SaveChangesAsync(cancellationToken: Token);
            }
            else
            {
                context.SaveChanges();
            }
        });
        error.Message.ShouldContain(expected: kind, caseSensitivity: Case.Sensitive);
        return error;
    }

    private void DoBeforeTheNextWrite(Func<Task> act)
    {
        _seam.BeforeWrite = async () =>
        {
            _seam.BeforeWrite = null;
            await act();
        };
    }

    private void DoBeforeEveryWrite(Func<Task> act)
    {
        DoBeforeTheNextWrite(act: async () =>
        {
            await act();
            DoBeforeEveryWrite(act: act);
        });
    }

    private async Task<Guid> AddAccountAsync()
    {
        return await TestAccounts.AddStoredAsync(factory: _host, email: "ada.lovelace@example.test");
    }

    private async Task DeleteAccountAsync(Guid accountId)
    {
        await using AsyncServiceScope scope = _host.Services.CreateAsyncScope();
        ResumeDbContext context = scope.ServiceProvider.GetRequiredService<ResumeDbContext>();
        int accounts = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteDeleteAsync(cancellationToken: Token);
        accounts.ShouldBe(expected: 1);
    }

    private async Task<ResumeDbContext> OpenAsync(Guid accountId)
    {
        return await _host.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: Token);
    }

    private Task<Guid> AddJobAsync(Guid accountId, string company)
    {
        return LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: company);
    }

    /// <summary>Adds a job and tells how often the change was run.</summary>
    private async Task<int> AddJobAndCountRunsAsync(Guid accountId, string company)
    {
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 2);
        int runs = 0;
        LibraryChangeResult result = await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: library =>
                {
                    runs++;
                    return LibraryFiller.AddJob(library: library, job: seeds[0], role: seeds[1], company: company);
                });
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        return runs;
    }

    /// <summary>Edits a job for a user who saw its first version.</summary>
    private Task<LibraryChangeResult> EditJobAsync(Guid accountId, Guid jobId, string company)
    {
        return LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobEdited,
                change: library => library.EditJob(
                        id: jobId,
                        version: 1,
                        values: LibraryFiller.JobOf(company: company)));
    }

    /// <summary>
    /// Expects the whole state of a library: its jobs, each with one role, and its changes, numbered from 1 without a
    /// gap up to the revision, each with entries.
    /// </summary>
    private async Task ShouldHoldAsync(Guid accountId, string[] companies, int changes)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        Job[] jobs = await context.Set<Job>().ToArrayAsync(cancellationToken: Token);
        ChangeSet[] stored = await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: change => change.Entries)
                .OrderBy(keySelector: change => change.Number)
                .ToArrayAsync(cancellationToken: Token);
        LibraryCounter counter = await context.Set<LibraryCounter>().SingleAsync(cancellationToken: Token);

        jobs.Select(selector: job => job.Company).ShouldBe(expected: companies, ignoreOrder: true);
        (await context.Set<Role>().CountAsync(cancellationToken: Token)).ShouldBe(expected: companies.Length);
        (await context.Set<Profile>().CountAsync(cancellationToken: Token)).ShouldBe(expected: 0);
        stored.Select(selector: change => change.Number).ShouldBe(
                expected: Enumerable.Range(start: 1, count: changes));
        stored.ShouldAllBe(elementPredicate: change => change.Entries.Count > 0);
        counter.Revision.ShouldBe(expected: changes);
    }

    private async Task<int> CountRowsOfEveryoneAsync()
    {
        await using AsyncServiceScope scope = _host.Services.CreateAsyncScope();
        ResumeDbContext context = scope.ServiceProvider.GetRequiredService<ResumeDbContext>();
        return await CountAsync(rows: context.Set<LibraryCounter>())
                + await CountAsync(rows: context.Set<LibraryItem>())
                + await CountAsync(rows: context.Set<Profile>())
                + await CountAsync(rows: context.Set<ChangeSet>())
                + await CountAsync(rows: context.Set<ChangeEntry>());
    }

    private static async Task<int> CountAsync<TEntity>(IQueryable<TEntity> rows)
            where TEntity : class, IOwnedEntity
    {
        return await rows.IgnoreQueryFilters().CountAsync(cancellationToken: Token);
    }

    /// <summary>
    /// A gate for the first calls that reach it: they wait for each other, and every later call passes at once.
    /// </summary>
    private sealed class StartGate
    {
        internal StartGate(int calls)
        {
            _missing = calls;
        }

        internal async Task PassAsync()
        {
            if (Interlocked.Decrement(location: ref _missing) == 0)
            {
                _open.SetResult();
            }

            await _open.Task.WaitAsync(timeout: TimeSpan.FromSeconds(seconds: 10), cancellationToken: Token);
        }

        private readonly TaskCompletionSource _open = new(
                creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);

        private int _missing;
    }

    /// <summary>
    /// Runs what a test holds once, between the first and the second read of the counter and the items of a library,
    /// whichever of them comes first.
    /// </summary>
    private sealed class SecondReadInterceptor : DbCommandInterceptor
    {
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<DbDataReader> result,
                CancellationToken cancellationToken = default)
        {
            if (Act is Func<Task> act
                    && _tables.Any(predicate: table => command.CommandText.Contains(
                            value: $"FROM \"{table}\" ",
                            comparisonType: StringComparison.Ordinal))
                    && ++_reads == _tables.Length)
            {
                Act = null;
                await act();
            }

            return result;
        }

        internal Func<Task>? Act { get; set; }

        private static readonly string[] _tables = ["library", "library_item"];

        private int _reads;
    }
}
