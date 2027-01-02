using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Library;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the saves of a resume that meet another one, or that go wrong. SQLite lets one writer in at a time, so a
/// save that comes in between is made by the test just before the transaction of the first one starts, and saves at one
/// moment wait for each other there, after all of them have read.
/// </summary>
public sealed class ResumeSaveTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ResumeSaveTests"/> class.</summary>
    public ResumeSaveTests()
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
    /// Two ticks of two items at one moment both hold: the one that is beaten is made again on the fresh rows. One
    /// line of the log tells of the beaten try and of nothing else.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_TwoItemsAtOnce_KeepsBoth()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid[] itemIds = [filled.Library.ProjectIds[0], filled.Library.ProjectIds[1]];
        LetMeetBeforeTheirWrites(calls: itemIds.Length);

        await ShouldBeDoneAsync(calls: itemIds.Select(selector: id => ShowAsync(filled: filled, itemId: id)));

        await ShouldHoldAsync(filled: filled, changes: 1 + itemIds.Length, shown: itemIds);
        LoggedEntry line = BeatenLines().ShouldHaveSingleItem();
        line.Level.ShouldBe(expected: LogLevel.Information);
        line.Text.ShouldContain(expected: "The try 1 to save a resume", caseSensitivity: Case.Sensitive);
        line.Text.ShouldNotContain(expected: filled.ResumeId.ToString(), caseSensitivity: Case.Insensitive);
        line.Text.ShouldNotContain(expected: filled.Library.LibraryId.ToString(), caseSensitivity: Case.Insensitive);
        line.Text.ShouldNotContain(expected: "Exception", caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// Two changes of one item that has no row yet make one row between them, and the later one holds: the item is in
    /// for one and left out for the other, and the last change of the log says what the row says.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_OneItemWithoutARowTwiceAtOnce_MakesOneRowAndTheLaterHolds()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid itemId = filled.Library.ProjectIds[0];
        LetMeetBeforeTheirWrites(calls: 2);

        await ShouldBeDoneAsync(calls:
        [
            ShowAsync(filled: filled, itemId: itemId),
            ShowAsync(filled: filled, itemId: itemId, isShown: false),
        ]);

        BeatenLines().Length.ShouldBe(expected: 1);
        ChangeSet[] changes = await ShouldBeNumberedAsync(filled: filled, changes: 3);
        ResumeItem row = (await ReadItemsAsync(filled: filled)).Single(predicate: item => item.ItemId == itemId);
        row.IsShown.ShouldBe(expected: changes[^1].Action is ChangeAction.ResumeItemsTicked);
        changes[1..].Select(selector: change => change.Action).ShouldBe(
                expected: [ChangeAction.ResumeItemsTicked, ChangeAction.ResumeItemsLeftOut],
                ignoreOrder: true);
    }

    /// <summary>Five ticks at one moment all hold, and the numbers of their changes have no gap.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_FiveAtOnce_AllHoldWithoutAGap()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        LibraryFiller.Filled library = filled.Library;
        Guid[] itemIds =
        [
            library.ProjectIds[0],
            library.ProjectIds[1],
            library.SkillIds[0],
            library.SummaryIds[0],
            library.EducationIds[0],
        ];
        LetMeetBeforeTheirWrites(calls: itemIds.Length);

        await ShouldBeDoneAsync(calls: itemIds.Select(selector: id => ShowAsync(filled: filled, itemId: id)));

        await ShouldHoldAsync(filled: filled, changes: 1 + itemIds.Length, shown: itemIds);
        BeatenLines().Length.ShouldBeGreaterThanOrEqualTo(expected: itemIds.Length - 1);
    }

    /// <summary>
    /// A tick that another save beats at every try ends with an error after five tries, and nothing of it is stored.
    /// Each try that is made again has its line in the log, and the five other saves hold.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_BeatenFiveTimes_Throws()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        int others = 0;
        DoBeforeEveryWrite(act: () => RenameAsync(filled: filled, version: ++others));

        _ = await Should.ThrowAsync<DbUpdateException>(
                actual: () => ShowAsync(filled: filled, itemId: filled.Library.ProjectIds[0]));

        others.ShouldBe(expected: Tries);
        await ShouldHoldAsync(filled: filled, changes: 1 + Tries, shown: []);
        BeatenLines().Length.ShouldBe(expected: Tries - 1);
    }

    /// <summary>
    /// A tick and a new name at one moment both hold. The tick raises no version, so the rename is not refused,
    /// whichever of them is stored first.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Rename_TickAtTheSameMoment_KeepsBoth()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid itemId = filled.Library.ProjectIds[0];
        LetMeetBeforeTheirWrites(calls: 2);

        await ShouldBeDoneAsync(calls:
        [
            ShowAsync(filled: filled, itemId: itemId),
            RenameAsync(filled: filled, version: 1),
        ]);

        BeatenLines().Length.ShouldBe(expected: 1);
        await ShouldHoldAsync(filled: filled, changes: 3, shown: [itemId]);
        JsonElement resume = await ReadAsync(filled: filled);
        resume.GetProperty(propertyName: "Name").GetString().ShouldBe(expected: NameOf(version: 1));
        resume.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 2);
    }

    /// <summary>
    /// A save that comes in between the first two reads of a tick is noticed, because the counter is read before the
    /// rows: the tick is made again. Read the other way round, both would add a row about the one item.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_AnotherSaveBetweenTheReads_IsMadeAgain()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid itemId = filled.Library.ProjectIds[0];
        _secondRead.Act = () => ShowAsync(filled: filled, itemId: itemId, isShown: false);

        await ShouldBeDoneAsync(calls: [ShowAsync(filled: filled, itemId: itemId)]);

        _secondRead.Act.ShouldBeNull();
        BeatenLines().Length.ShouldBe(expected: 1);
        await ShouldHoldAsync(filled: filled, changes: 3, shown: [itemId]);
    }

    /// <summary>A resume that is deleted while a tick is under way is not found, and the tick is not stored.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_ResumeDeletedMeanwhile_IsNotFound()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        DoBeforeTheNextWrite(act: () => AskAsync(
                useCase: "DeleteAsync",
                arguments: [filled.Library.LibraryId, filled.ResumeId, 1]));

        JsonElement answer = await ShowAsync(filled: filled, itemId: filled.Library.ProjectIds[0]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        ChangeSet[] changes = await ShouldBeNumberedAsync(filled: filled, changes: 2);
        changes[^1].Action.ShouldBe(expected: ChangeAction.ResumeDeleted);
    }

    /// <summary>
    /// A library item that is deleted while it is being ticked does not stop the tick, because a resume and the
    /// library have counters of their own: the row is stored, and the next read gives it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_ItemDeletedInTheLibraryMeanwhile_StoresTheTick()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid itemId = filled.Library.ProjectIds[0];
        LibraryChangeOutcome? deletion = null;
        DoBeforeTheNextWrite(act: async () => deletion = (await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: filled.Library.LibraryId,
                action: ChangeAction.ProjectDeleted,
                change: library => library.Delete<Project>(
                        id: itemId,
                        version: 1,
                        deletedAt: InMemoryResumeStore.Now))).Outcome);

        await ShouldBeDoneAsync(calls: [ShowAsync(filled: filled, itemId: itemId)]);

        deletion.ShouldBe(expected: LibraryChangeOutcome.Done);
        BeatenLines().ShouldBeEmpty();
        await ShouldHoldAsync(filled: filled, changes: 2, shown: [itemId]);
        (await ReadAsync(filled: filled)).GetProperty(propertyName: "Items")
                .EnumerateArray()
                .Select(selector: row => row.GetProperty(propertyName: "ItemId").GetGuid())
                .ShouldContain(expected: itemId);
    }

    /// <summary>
    /// When the record of a change cannot be written, nothing of a tick and nothing of a creation is stored. No other
    /// save came in between, so each is tried once and its error reaches the caller.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryChange_LogCannotBeWritten_StoresNothingAtAll()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        IReadOnlyList<string> before = await ReadRowsAsync(filled: filled);
        _failingLog.IsFailing = true;

        _ = await Should.ThrowAsync<DbUpdateException>(
                actual: () => ShowAsync(filled: filled, itemId: filled.Library.ProjectIds[0]));
        _ = await Should.ThrowAsync<DbUpdateException>(
                actual: () => CreateAsync(accountId: filled.Library.LibraryId));

        _failingLog.Failures.ShouldBe(expected: 2);
        BeatenLines().ShouldBeEmpty();
        (await ReadRowsAsync(filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An account that is deleted while a resume of it is changed or made ends the call as a gone account, and nothing
    /// of the call is stored.
    /// </summary>
    /// <param name="isCreation">Whether a resume is made, not ticked.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EveryChange_AccountDeletedMeanwhile_IsAccountGone(bool isCreation)
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        DoBeforeTheNextWrite(act: () => DeleteAccountAsync(accountId: filled.Library.LibraryId));

        JsonElement answer = isCreation
                ? await CreateAsync(accountId: filled.Library.LibraryId)
                : await ShowAsync(filled: filled, itemId: filled.Library.ProjectIds[0]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "AccountGone");
        _seam.BeforeWrite.ShouldBeNull();
        (await ReadRowsAsync(filled: filled)).ShouldBeEmpty();
    }

    /// <summary>
    /// Each resume has a counter of its own, so two creations at one moment do not beat each other: with one place
    /// left both are stored, and the account has one resume more than the limit. The next creation is refused.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Create_TwoAtOnceWithOnePlaceLeft_StoresBothAndRefusesTheNext()
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: _host, email: Email);
        for (int index = 1; index < ResumeLimits.MaxResumes; index++)
        {
            await ResumeFiller.AddAsync(factory: _host, resume: ResumeFiller.NewResume(accountId: accountId));
        }

        LetMeetBeforeTheirWrites(calls: 2);
        await ShouldBeDoneAsync(calls: [CreateAsync(accountId: accountId), CreateAsync(accountId: accountId)]);

        BeatenLines().ShouldBeEmpty();
        InMemoryLibraryStore.ShouldEnd(answer: await CreateAsync(accountId: accountId), outcome: "ListFull");
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        (await context.Set<Resume>().CountAsync(cancellationToken: Token)).ShouldBe(
                expected: ResumeLimits.MaxResumes + 1);
    }

    /// <summary>
    /// A context that holds the counters of two resumes and of the library raises only the one that the change names,
    /// whichever of the three that is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_CountersOfTwoResumesAndTheLibrary_RaisesOnlyTheNamedOne()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Guid accountId = filled.Library.LibraryId;
        Guid otherId = (await ResumeFiller.FillAsync(factory: _host, library: filled.Library)).ResumeId;
        int library = (await ReadRevisionsAsync(accountId: accountId, filled.ResumeId, otherId))[^1];

        await RenameBesideEveryCounterAsync(accountId: accountId, resumeId: filled.ResumeId);
        (await ReadRevisionsAsync(accountId: accountId, filled.ResumeId, otherId)).ShouldBe(
                expected: [2, 1, library]);

        await RenameBesideEveryCounterAsync(accountId: accountId, resumeId: otherId);
        (await ReadRevisionsAsync(accountId: accountId, filled.ResumeId, otherId)).ShouldBe(
                expected: [2, 2, library]);

        await EditAJobBesideEveryCounterAsync(accountId: accountId);
        (await ReadRevisionsAsync(accountId: accountId, filled.ResumeId, otherId)).ShouldBe(
                expected: [2, 2, library + 1]);
    }

    /// <summary>
    /// A row cannot move from one resume to another: neither a change of the resume it leaves nor one of the resume it
    /// comes to may take it along, and nothing is stored.
    /// </summary>
    /// <param name="isNamedByItsOwn">Whether the change names the resume the row leaves, not the other one.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_RowThatMovesToAnotherResume_Throws(bool isNamedByItsOwn)
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        Resume other = ResumeFiller.NewResume(accountId: filled.Library.LibraryId);
        await ResumeFiller.AddAsync(factory: _host, resume: other);
        IReadOnlyList<string> before = await ReadRowsAsync(filled: filled);
        await using ResumeDbContext context = await OpenAsync(accountId: filled.Library.LibraryId);
        await context.Set<ResumeRevision>().LoadAsync(cancellationToken: Token);
        ResumeItem row = await context.Set<ResumeItem>().SingleAsync(
                predicate: item => item.ItemId == filled.ShownItemId,
                cancellationToken: Token);
        context.Entry(entity: row).Property(propertyExpression: item => item.ResumeId).CurrentValue = other.Id;

        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => ResumeFiller.SaveAsync(
                        context: context,
                        resumeId: isNamedByItsOwn ? filled.ResumeId : other.Id,
                        action: ChangeAction.ResumeItemsTicked));

        error.Message.ShouldContain(
                expected: "A ResumeItem is not part of what its change names",
                caseSensitivity: Case.Sensitive);
        (await ReadRowsAsync(filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// Only a creation makes the counter of a resume. A resume without one is a fault: its read and its change end
    /// with an error that names nothing of it, and no counter is made on the way.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryUseCase_ResumeWithoutItsCounter_ThrowsAndMakesNone()
    {
        ResumeFiller.Filled filled = await AddResumeAsync();
        await using (ResumeDbContext context = await OpenAsync(accountId: filled.Library.LibraryId))
        {
            (await context.Set<ResumeRevision>().ExecuteDeleteAsync(cancellationToken: Token)).ShouldBe(expected: 1);
        }

        IReadOnlyList<string> before = await ReadRowsAsync(filled: filled);

        InvalidOperationException[] errors =
        [
            await Should.ThrowAsync<InvalidOperationException>(actual: () => ReadAsync(filled: filled)),
            await Should.ThrowAsync<InvalidOperationException>(
                    actual: () => ShowAsync(filled: filled, itemId: filled.Library.ProjectIds[0])),
        ];

        errors.ShouldAllBe(elementPredicate: error => error.Message == "A resume is stored without its counter.");
        (await ReadRowsAsync(filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>Stops the host of the test.</summary>
    /// <returns>A task that completes when the host is stopped.</returns>
    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        _logs.Dispose();
    }

    /// <summary>The number of tries of a change.</summary>
    private const int Tries = 5;

    private const string Email = "ada.lovelace@example.test";

    private readonly WriteSeam _seam = new();
    private readonly FailingLogInterceptor _failingLog = new();
    private readonly SecondReadInterceptor _secondRead = new();
    private readonly EveryLogEntry _logs = new();
    private readonly ResumeApiFactory _host;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>Gives the name that a rename of a version sets.</summary>
    private static string NameOf(int version)
    {
        return $"Name after version {version}";
    }

    /// <summary>Waits for calls that were started together and expects that each of them is done.</summary>
    private static async Task ShouldBeDoneAsync(IEnumerable<Task<JsonElement>> calls)
    {
        foreach (JsonElement answer in await Task.WhenAll(tasks: calls))
        {
            answer.GetProperty(propertyName: "Outcome").GetString().ShouldBe(expected: "Done");
        }
    }

    /// <summary>Gives the lines that say that a save of a resume was beaten and is made again.</summary>
    private LoggedEntry[] BeatenLines()
    {
        return
        [
            .. _logs.Entries.Where(predicate: entry => entry.EventId == DalLog.ResumeSaveBeatenEventId),
        ];
    }

    /// <summary>
    /// Lets the next saves wait for each other before their transactions start, so all of them have read by then.
    /// </summary>
    private void LetMeetBeforeTheirWrites(int calls)
    {
        var gate = new StartGate(calls: calls);
        _seam.BeforeWrite = gate.PassAsync;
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

    /// <summary>Makes an account with a full library and a filled resume, which has one change.</summary>
    private async Task<ResumeFiller.Filled> AddResumeAsync()
    {
        return await ResumeFiller.FillAsync(
                factory: _host,
                library: await LibraryFiller.FillAsync(
                        factory: _host,
                        accountId: await TestAccounts.AddStoredAsync(factory: _host, email: Email)));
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

    private Task<JsonElement> AskAsync(string useCase, params object?[] arguments)
    {
        return InMemoryResumeStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }

    private Task<JsonElement> CreateAsync(Guid accountId)
    {
        return AskAsync(useCase: "CreateAsync", arguments: [accountId, accountId, ResumeFiller.Name]);
    }

    private async Task<JsonElement> ReadAsync(ResumeFiller.Filled filled)
    {
        return InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: "ReadAsync",
                arguments: [filled.Library.LibraryId, filled.ResumeId]));
    }

    private Task<JsonElement> ShowAsync(ResumeFiller.Filled filled, Guid itemId, bool isShown = true)
    {
        Guid[] itemIds = [itemId];
        return AskAsync(
                useCase: "ShowItemsAsync",
                arguments: [filled.Library.LibraryId, filled.ResumeId, isShown, itemIds]);
    }

    private Task<JsonElement> RenameAsync(ResumeFiller.Filled filled, int version)
    {
        return AskAsync(
                useCase: "RenameAsync",
                arguments: [filled.Library.LibraryId, filled.ResumeId, version, NameOf(version: version)]);
    }

    private Task<IReadOnlyList<string>> ReadRowsAsync(ResumeFiller.Filled filled)
    {
        return StoredLibraryRows.ReadAsync(factory: _host, accountId: filled.Library.LibraryId);
    }

    private async Task<ResumeItem[]> ReadItemsAsync(ResumeFiller.Filled filled)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: filled.Library.LibraryId);
        return await context.Set<ResumeItem>()
                .Where(predicate: row => row.ResumeId == filled.ResumeId)
                .ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>
    /// Expects the whole state of a filled resume after some ticks: its changes, numbered from 1 without a gap up to
    /// the revision, the rows it was filled with, and one row that is in for each ticked item.
    /// </summary>
    private async Task ShouldHoldAsync(ResumeFiller.Filled filled, int changes, Guid[] shown)
    {
        await ShouldBeNumberedAsync(filled: filled, changes: changes);
        ResumeItem[] rows = await ReadItemsAsync(filled: filled);
        rows.Length.ShouldBe(expected: ResumeFiller.ItemRows + shown.Length);
        rows.Where(predicate: row => row.IsShown is true)
                .Select(selector: row => row.ItemId)
                .ShouldBe(expected: [filled.ShownItemId, .. shown], ignoreOrder: true);
    }

    /// <summary>Expects that the changes of a resume have the numbers from 1 to its revision, without a gap.</summary>
    private async Task<ChangeSet[]> ShouldBeNumberedAsync(ResumeFiller.Filled filled, int changes)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: filled.Library.LibraryId);
        ChangeSet[] stored = await context.Set<ChangeSet>()
                .Where(predicate: change => change.ScopeId == filled.ResumeId)
                .OrderBy(keySelector: change => change.Number)
                .ToArrayAsync(cancellationToken: Token);
        ResumeRevision counter = await context.Set<ResumeRevision>().SingleAsync(
                predicate: row => row.ResumeId == filled.ResumeId,
                cancellationToken: Token);
        stored.Select(selector: change => change.Number).ShouldBe(
                expected: Enumerable.Range(start: 1, count: changes));
        counter.Revision.ShouldBe(expected: changes);
        return stored;
    }

    /// <summary>Opens a context that holds every counter of an account, as no class of the product does.</summary>
    private async Task<ResumeDbContext> OpenWithEveryCounterAsync(Guid accountId)
    {
        ResumeDbContext context = await OpenAsync(accountId: accountId);
        await context.Set<ResumeRevision>().LoadAsync(cancellationToken: Token);
        await context.Set<LibraryCounter>().LoadAsync(cancellationToken: Token);
        context.ChangeTracker.Entries<IChangeCounter>().Count().ShouldBe(expected: 3);
        return context;
    }

    private async Task RenameBesideEveryCounterAsync(Guid accountId, Guid resumeId)
    {
        await using ResumeDbContext context = await OpenWithEveryCounterAsync(accountId: accountId);
        Resume resume = await context.Set<Resume>().SingleAsync(
                predicate: row => row.Id == resumeId,
                cancellationToken: Token);
        resume.Rename(values: ResumeNameValues.Check(name: NameOf(version: 1)).Values.ShouldNotBeNull())
                .ShouldBeTrue();
        await ResumeFiller.SaveAsync(context: context, resumeId: resumeId, action: ChangeAction.ResumeRenamed);
    }

    private async Task EditAJobBesideEveryCounterAsync(Guid accountId)
    {
        await using ResumeDbContext context = await OpenWithEveryCounterAsync(accountId: accountId);
        Job job = await context.Set<Job>().FirstAsync(cancellationToken: Token);
        job.Edit(values: LibraryFiller.JobOf(company: "Third Ltd")).ShouldBeTrue();
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Library,
                scopeId: accountId,
                action: ChangeAction.JobEdited,
                changedAt: InMemoryResumeStore.Now));
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    /// <summary>Reads the revisions of two resumes and, as the last one, of the library.</summary>
    private async Task<int[]> ReadRevisionsAsync(Guid accountId, params Guid[] resumeIds)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        Dictionary<Guid, int> revisions = await context.Set<ResumeRevision>().ToDictionaryAsync(
                keySelector: counter => counter.ResumeId,
                elementSelector: counter => counter.Revision,
                cancellationToken: Token);
        LibraryCounter library = await context.Set<LibraryCounter>().SingleAsync(cancellationToken: Token);
        return [.. resumeIds.Select(selector: id => revisions[id]), library.Revision];
    }

    /// <summary>
    /// A gate for the first calls that reach it: they wait for each other, and every later call passes at once. A call
    /// that stays alone fails, so a test that passes proves that its calls really met.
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
    /// Runs what a test holds once, between the first and the second read of the counter and the rows of a resume,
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

        private static readonly string[] _tables = ["resume_revision", "resume_item"];

        private int _reads;
    }
}
