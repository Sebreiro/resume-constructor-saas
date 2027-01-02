using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Library;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the use cases of the resumes on the store of the product: what is stored is read again by another host,
/// each change is one record in the scope of its resume, no row of another account is read or changed, and the library
/// stays as it is.
/// </summary>
public sealed class ResumeStoreTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ResumeStoreTests"/> class.</summary>
    public ResumeStoreTests()
    {
        _host = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: _clock);
            services.ConfigureDbContext<ResumeDbContext>(
                    optionsAction: options => options.AddInterceptors(_heldItems),
                    optionsLifetime: ServiceLifetime.Singleton);
        });
    }

    /// <summary>
    /// A resume is created, a job, a role and a bullet are ticked, a list and the sections are ordered. Another host
    /// on the same database reads the same rows, and the log holds the four changes of this resume with the numbers 1
    /// to 4, each with its action and a record of its rows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryUseCase_OnTheStoredResume_IsOneChangeThatAnotherHostReads()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        Guid accountId = library.LibraryId;
        Guid resumeId = await CreatedAsync(accountId: accountId);
        Guid[] ticked = [library.JobIds[0], library.RoleIds[0], library.BulletIds[0]];
        Guid[] roles = [library.RoleIds[1], library.RoleIds[0]];
        await ShownAsync(accountId: accountId, resumeId: resumeId, itemIds: ticked);
        InMemoryLibraryStore.DoneItemOf(
                answer: await OrderRolesAsync(accountId: accountId, resumeId: resumeId, library: library));
        JsonElement last = InMemoryLibraryStore.DoneItemOf(
                answer: await OrderSectionsAsync(accountId: accountId, resumeId: resumeId, library: library));

        await using var second = new ResumeApiFactory(
                databasePath: _host.Services.GetRequiredService<DatabaseFile>().FullPath);
        JsonElement read = InMemoryLibraryStore.DoneItemOf(answer: await InMemoryResumeStore.AskAsync(
                host: second,
                useCase: "ReadAsync",
                arguments: [accountId, resumeId]));

        LinesOf(resume: read).ShouldBe(expected: LinesOf(resume: last), ignoreOrder: true);
        LinesOf(resume: read).ShouldBe(
                expected:
                [
                    $"{ticked[0]} True -",
                    $"{ticked[1]} True 2",
                    $"{ticked[2]} True -",
                    $"{roles[0]} - 1",
                    $"{library.CustomSectionIds[0]} - 1",
                    $"{library.CustomSectionIds[1]} - 2",
                    .. _fixedSections.Select(selector: (section, index) => $"{section} {index + 3}"),
                ],
                ignoreOrder: true);
        NumberOf(resume: read, name: "Version").ShouldBe(expected: 1);
        NumberOf(resume: read, name: "Revision").ShouldBe(expected: 4);
        NumberOf(resume: last, name: "Revision").ShouldBe(expected: 4);

        ChangeSet[] changes = await ReadChangesAsync(accountId: accountId, resumeId: resumeId);
        changes.Select(selector: change => (change.Number, change.Action, change.Entries.Count)).ShouldBe(
                expected:
                [
                    (1, ChangeAction.ResumeCreated, 1),
                    (2, ChangeAction.ResumeItemsTicked, ticked.Length),
                    (3, ChangeAction.ResumeItemsOrdered, roles.Length),
                    (4, ChangeAction.ResumeSectionsOrdered, _fixedSections.Length + library.CustomSectionIds.Count),
                ]);
        changes.ShouldAllBe(elementPredicate: change => change.CreatedAt == _clock.GetUtcNow());
    }

    /// <summary>
    /// The record of a tick and of an order says which resume, which item, the word and the place, and it holds no
    /// text of the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Record_TickAndOrder_NamesTheItemsWithoutTheirTexts()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        Guid resumeId = await CreatedAsync(accountId: library.LibraryId);
        await ShownAsync(accountId: library.LibraryId, resumeId: resumeId, itemIds: [library.RoleIds[0]]);
        InMemoryLibraryStore.DoneItemOf(
                answer: await OrderRolesAsync(accountId: library.LibraryId, resumeId: resumeId, library: library));

        ChangeSet[] changes = await ReadChangesAsync(accountId: library.LibraryId, resumeId: resumeId);
        string[] states =
        [
            .. changes.Skip(count: 1)
                    .SelectMany(selector: change => change.Entries)
                    .Select(selector: entry => entry.After.ShouldNotBeNull()),
        ];

        states.Select(selector: DescribeState).ShouldBe(
                expected:
                [
                    $"{resumeId} {library.RoleIds[0]} True -",
                    $"{resumeId} {library.RoleIds[0]} True 2",
                    $"{resumeId} {library.RoleIds[1]} - 1",
                ],
                ignoreOrder: true);
        foreach (string text in _textsOfTheRoles)
        {
            states.ShouldAllBe(elementPredicate: state => !state.Contains(
                    value: text,
                    comparisonType: StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// A tick that is there already is done and stores nothing: no row, no change and no higher revision.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_TickThatIsThereAlready_AddsNoChange()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        Guid resumeId = await CreatedAsync(accountId: library.LibraryId);
        await ShownAsync(accountId: library.LibraryId, resumeId: resumeId, itemIds: [library.JobIds[0]]);
        IReadOnlyList<string> before = await ReadRowsAsync(accountId: library.LibraryId);

        JsonElement again = await ShownAsync(
                accountId: library.LibraryId,
                resumeId: resumeId,
                itemIds: [library.JobIds[0]]);

        NumberOf(resume: again, name: "Revision").ShouldBe(expected: 2);
        (await ReadRowsAsync(accountId: library.LibraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// The list has the newest resume first, and two that were made at one moment by their ids downwards. It has
    /// neither a deleted resume nor one of another account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task List_ResumesOfOneMomentAndAnOlderOne_GivesTheNewestFirstAndThenTheHigherId()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        LibraryFiller.Filled other = await AddLibraryAsync(email: OtherEmail);
        DateTimeOffset moment = _clock.GetUtcNow();
        Guid[] ids = [.. LibraryFiller.NewSeeds(count: 3).Select(selector: seed => seed.Id).Order()];
        await AddAsync(accountId: library.LibraryId, id: ids[0], createdAt: moment);
        await AddAsync(accountId: library.LibraryId, id: ids[1], createdAt: moment);
        await AddAsync(accountId: library.LibraryId, id: ids[2], createdAt: moment - TimeSpan.FromDays(days: 1));
        await CreatedAsync(accountId: other.LibraryId);
        Guid deleted = await CreatedAsync(accountId: library.LibraryId);
        await DeletedAsync(accountId: library.LibraryId, resumeId: deleted);

        JsonElement list = InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ListAsync", arguments: [library.LibraryId]));

        list.GetProperty(propertyName: "Resumes")
                .EnumerateArray()
                .Select(selector: IdOf)
                .ShouldBe(expected: [ids[1], ids[0], ids[2]]);
    }

    /// <summary>
    /// A resume of another account, a deleted one and one that never was end every use case in the same way: nothing
    /// is found. Nothing of either account changes, and the function of a change is not run.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryUseCase_ForeignDeletedOrUnknownResume_IsNotFoundAndChangesNothing()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        LibraryFiller.Filled other = await AddLibraryAsync(email: OtherEmail);
        Guid foreign = (await ResumeFiller.FillAsync(factory: _host, library: other)).ResumeId;
        Guid deleted = (await ResumeFiller.FillAsync(factory: _host, library: library)).ResumeId;
        await DeletedAsync(accountId: library.LibraryId, resumeId: deleted);
        IReadOnlyList<string> own = await ReadRowsAsync(accountId: library.LibraryId);
        IReadOnlyList<string> others = await ReadRowsAsync(accountId: other.LibraryId);

        foreach (Guid resumeId in new[] { foreign, deleted, Guid.NewGuid() })
        {
            JsonElement[] answers = await AskEveryUseCaseAsync(
                    accountId: library.LibraryId,
                    resumeId: resumeId,
                    library: library);
            foreach (JsonElement answer in answers)
            {
                InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
            }

            await ShouldNotRunAsync(accountId: library.LibraryId, resumeId: resumeId);
        }

        (await ReadRowsAsync(accountId: library.LibraryId)).ShouldBe(expected: own);
        (await ReadRowsAsync(accountId: other.LibraryId)).ShouldBe(expected: others);
    }

    /// <summary>
    /// A tick that names an item of another account beside an own one is refused like one that names no item, and the
    /// own item is not ticked either.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_ItemOfAnotherAccount_IsNotFoundAndStoresNothing()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        LibraryFiller.Filled other = await AddLibraryAsync(email: OtherEmail);
        Guid resumeId = await CreatedAsync(accountId: library.LibraryId);
        IReadOnlyList<string> own = await ReadRowsAsync(accountId: library.LibraryId);
        IReadOnlyList<string> others = await ReadRowsAsync(accountId: other.LibraryId);

        InMemoryLibraryStore.ShouldEnd(
                answer: await ShowAsync(
                        accountId: library.LibraryId,
                        resumeId: resumeId,
                        itemIds: [library.JobIds[0], other.JobIds[0]]),
                outcome: "NotFound");

        (await ReadRowsAsync(accountId: library.LibraryId)).ShouldBe(expected: own);
        (await ReadRowsAsync(accountId: other.LibraryId)).ShouldBe(expected: others);
    }

    /// <summary>
    /// Every change of a resume leaves the library as it is: the counter of the library, the profile and every item
    /// with its version and its place. No context that saves a resume holds an item of the library at all.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryUseCase_OfAResume_HoldsNoItemAndLeavesTheLibraryAsItIs()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        Guid accountId = library.LibraryId;
        string[] before = LibraryRowsOf(rows: await ReadRowsAsync(accountId: accountId));
        _heldItems.Clear();

        Guid resumeId = await CreatedAsync(accountId: accountId);
        JsonElement[] answers = await AskEveryUseCaseAsync(
                accountId: accountId,
                resumeId: resumeId,
                library: library);

        foreach (JsonElement answer in answers)
        {
            answer.GetProperty(propertyName: "Outcome").GetString().ShouldBe(expected: "Done");
        }

        _heldItems.Counts.ShouldBe(expected: Enumerable.Repeat(element: 0, count: answers.Length));
        before.Length.ShouldBeGreaterThan(expected: library.JobIds.Count);
        LibraryRowsOf(rows: await ReadRowsAsync(accountId: accountId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A deletion marks the resume and nothing else: its rows and its counter stay stored, and its record is the last
    /// change of its scope.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Delete_ResumeWithRows_KeepsItsRowsAndItsCounter()
    {
        LibraryFiller.Filled library = await AddLibraryAsync(email: Email);
        ResumeFiller.Filled filled = await ResumeFiller.FillAsync(factory: _host, library: library);

        await DeletedAsync(accountId: library.LibraryId, resumeId: filled.ResumeId);

        await using ResumeDbContext context = await OpenAsync(accountId: library.LibraryId);
        (await context.Set<Resume>().CountAsync(cancellationToken: Token)).ShouldBe(expected: 0);
        (await context.Set<ResumeItem>().CountAsync(cancellationToken: Token)).ShouldBe(
                expected: ResumeFiller.ItemRows);
        (await context.Set<ResumeSection>().CountAsync(cancellationToken: Token)).ShouldBe(
                expected: ResumeFiller.SectionRows);
        ChangeSet[] changes = await ReadChangesAsync(accountId: library.LibraryId, resumeId: filled.ResumeId);
        changes.Select(selector: change => (change.Number, change.Action)).ShouldBe(
                expected: [(1, ChangeAction.ResumeCreated), (2, ChangeAction.ResumeDeleted)]);
        changes[1].Entries.ShouldHaveSingleItem().After.ShouldBeNull();
    }

    /// <summary>An account that is not stored has no list, no resume and no change, and no function is run.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryMember_AccountWithoutARow_AnswersNothing()
    {
        var accountId = Guid.NewGuid();
        var resumeId = Guid.NewGuid();

        (await Store.ListAsync(accountId: accountId, cancellationToken: Token)).ShouldBeNull();
        (await Store.ReadAsync(accountId: accountId, resumeId: resumeId, cancellationToken: Token)).ShouldBeNull();
        (await Store.CreateAsync(
                accountId: accountId,
                create: (_, _) => throw new InvalidOperationException(message: NotToBeRun),
                cancellationToken: Token)).ShouldBeNull();
        (await ChangeWithoutARunAsync(accountId: accountId, resumeId: resumeId)).ShouldBeNull();
    }

    /// <summary>Stops the host of the test.</summary>
    /// <returns>A task that completes when the host is stopped.</returns>
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string NotToBeRun = "The function of this call is not to be run.";

    private static readonly string[] _fixedSections =
    [
        "Certifications",
        "Projects",
        "Languages",
        "Skills",
        "Education",
        "WorkExperience",
        "Summaries",
    ];

    /// <summary>The texts that the two roles of the first job hold.</summary>
    private static readonly string[] _textsOfTheRoles = ["Engineer", "Lead", "Example City"];

    private readonly TestClock _clock = new(now: InMemoryResumeStore.Now, timersRun: false);
    private readonly HeldItemsInterceptor _heldItems = new();
    private readonly ResumeApiFactory _host;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private IResumeStore Store
    {
        get { return _host.Services.GetRequiredService<IResumeStore>(); }
    }

    private static Guid IdOf(JsonElement resume)
    {
        return resume.GetProperty(propertyName: "Id").GetGuid();
    }

    private static int NumberOf(JsonElement resume, string name)
    {
        return resume.GetProperty(propertyName: name).GetInt32();
    }

    /// <summary>Gives each row of a resume in one line: what it is about, the word on its tick and its place.</summary>
    private static string[] LinesOf(JsonElement resume)
    {
        return
        [
            .. resume.GetProperty(propertyName: "Items")
                    .EnumerateArray()
                    .Select(selector: row => Describe(row: row, "ItemId", "IsShown", "Position")),
            .. resume.GetProperty(propertyName: "Sections")
                    .EnumerateArray()
                    .Select(selector: row => Describe(row: row, "Section", "Position")),
        ];
    }

    private static string DescribeState(string state)
    {
        using var document = JsonDocument.Parse(json: state);
        return Describe(row: document.RootElement, "resume_id", "item_id", "is_shown", "position");
    }

    private static string Describe(JsonElement row, params string[] names)
    {
        return string.Join(
                separator: ' ',
                values: names.Select(selector: name => row.GetProperty(propertyName: name))
                        .Select(selector: value => value.ValueKind is JsonValueKind.Null ? "-" : value.ToString()));
    }

    /// <summary>Gives the rows of the library: its counter, the profile and the items.</summary>
    private static string[] LibraryRowsOf(IReadOnlyList<string> rows)
    {
        string[] tables = ["library:", "profile:", "library_item:"];
        return
        [
            .. rows.Where(predicate: row => tables.Any(predicate: table => row.StartsWith(
                    value: table,
                    comparisonType: StringComparison.Ordinal))),
        ];
    }

    private async Task<LibraryFiller.Filled> AddLibraryAsync(string email)
    {
        return await LibraryFiller.FillAsync(
                factory: _host,
                accountId: await TestAccounts.AddStoredAsync(factory: _host, email: email));
    }

    /// <summary>Stores an empty resume with an id and a moment that the test names.</summary>
    private async Task AddAsync(Guid accountId, Guid id, DateTimeOffset createdAt)
    {
        await ResumeFiller.AddAsync(
                factory: _host,
                resume: new Resume(
                        seed: new ItemSeed(id: id, createdAt: createdAt),
                        accountId: accountId,
                        values: ResumeNameValues.Check(name: ResumeFiller.Name).Values.ShouldNotBeNull()));
    }

    private async Task<ResumeDbContext> OpenAsync(Guid accountId)
    {
        return await _host.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: Token);
    }

    private Task<IReadOnlyList<string>> ReadRowsAsync(Guid accountId)
    {
        return StoredLibraryRows.ReadAsync(factory: _host, accountId: accountId);
    }

    /// <summary>Reads the changes in the scope of one resume, oldest first, with their entries.</summary>
    private async Task<ChangeSet[]> ReadChangesAsync(Guid accountId, Guid resumeId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        return await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: change => change.Entries)
                .Where(predicate: change => change.Scope == ChangeScope.Resume && change.ScopeId == resumeId)
                .OrderBy(keySelector: change => change.Number)
                .ToArrayAsync(cancellationToken: Token);
    }

    private Task<ResumeStoreResult?> ChangeWithoutARunAsync(Guid accountId, Guid resumeId)
    {
        return Store.ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: ChangeAction.ResumeRenamed,
                change: (_, _) => throw new InvalidOperationException(message: NotToBeRun),
                cancellationToken: Token);
    }

    /// <summary>Expects that the store finds no such resume and does not run the function of a change.</summary>
    private async Task ShouldNotRunAsync(Guid accountId, Guid resumeId)
    {
        ResumeStoreResult answer = (await ChangeWithoutARunAsync(accountId: accountId, resumeId: resumeId))
                .ShouldNotBeNull();
        answer.Outcome.ShouldBe(expected: ResumeChangeOutcome.NotFound);
        answer.Stored.ShouldBeNull();
    }

    private Task<JsonElement> AskAsync(string useCase, params object?[] arguments)
    {
        return InMemoryResumeStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }

    private async Task<Guid> CreatedAsync(Guid accountId)
    {
        return IdOf(resume: InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "CreateAsync", arguments: [accountId, accountId, ResumeFiller.Name])));
    }

    private async Task DeletedAsync(Guid accountId, Guid resumeId)
    {
        JsonElement answer = await AskAsync(useCase: "DeleteAsync", arguments: [accountId, resumeId, 1]);
        answer.GetProperty(propertyName: "Outcome").GetString().ShouldBe(expected: "Done");
    }

    private Task<JsonElement> ShowAsync(Guid accountId, Guid resumeId, Guid[] itemIds)
    {
        return AskAsync(useCase: "ShowItemsAsync", arguments: [accountId, resumeId, true, itemIds]);
    }

    private async Task<JsonElement> ShownAsync(Guid accountId, Guid resumeId, Guid[] itemIds)
    {
        return InMemoryLibraryStore.DoneItemOf(
                answer: await ShowAsync(accountId: accountId, resumeId: resumeId, itemIds: itemIds));
    }

    /// <summary>Puts the two roles of the first job into the other order.</summary>
    private Task<JsonElement> OrderRolesAsync(Guid accountId, Guid resumeId, LibraryFiller.Filled library)
    {
        Guid[] roles = [library.RoleIds[1], library.RoleIds[0]];
        return AskAsync(useCase: "OrderItemsAsync", arguments: [accountId, resumeId, roles]);
    }

    /// <summary>Puts the own sections first and the fixed ones after them, from the last to the first.</summary>
    private Task<JsonElement> OrderSectionsAsync(Guid accountId, Guid resumeId, LibraryFiller.Filled library)
    {
        object places = InMemoryResumeStore.Places(
                places:
                [
                    (null, library.CustomSectionIds[0]),
                    (null, library.CustomSectionIds[1]),
                    .. _fixedSections.Select(selector: section => ((string?, Guid?)?)(section, null)),
                ]);
        return AskAsync(useCase: "OrderSectionsAsync", arguments: [accountId, resumeId, places]);
    }

    /// <summary>
    /// Asks every use case that names a resume, the read first and the deletion last, each with values that are in
    /// order for a new resume.
    /// </summary>
    private async Task<JsonElement[]> AskEveryUseCaseAsync(
            Guid accountId,
            Guid resumeId,
            LibraryFiller.Filled library)
    {
        return
        [
            await AskAsync(useCase: "ReadAsync", arguments: [accountId, resumeId]),
            await ShowAsync(accountId: accountId, resumeId: resumeId, itemIds: [library.JobIds[0]]),
            await OrderRolesAsync(accountId: accountId, resumeId: resumeId, library: library),
            await OrderSectionsAsync(accountId: accountId, resumeId: resumeId, library: library),
            await AskAsync(useCase: "RenameAsync", arguments: [accountId, resumeId, 1, "Another name"]),
            await AskAsync(useCase: "DeleteAsync", arguments: [accountId, resumeId, 2]),
        ];
    }

    /// <summary>Counts at each save how many items of the library the context holds.</summary>
    private sealed class HeldItemsInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
                DbContextEventData eventData,
                InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
        {
            _counts.Add(item: eventData.Context.ShouldNotBeNull().ChangeTracker.Entries<LibraryItem>().Count());
            return ValueTask.FromResult(result: result);
        }

        internal IReadOnlyList<int> Counts => _counts;

        internal void Clear()
        {
            _counts.Clear();
        }

        private readonly List<int> _counts = [];
    }
}
