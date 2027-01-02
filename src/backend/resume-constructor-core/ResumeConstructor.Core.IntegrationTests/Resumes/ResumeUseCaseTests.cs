using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Library;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the use cases of a resume on a store in memory: what each one stores and answers, every refusal, and what
/// is refused before the store is asked. The library of the account has a job with two roles and as many bullets under
/// the first one as one tick can name, and as many projects and own sections as a list can hold.
/// </summary>
public sealed class ResumeUseCaseTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ResumeUseCaseTests"/> class.</summary>
    public ResumeUseCaseTests()
    {
        _store.GiveLibrary(
                accountId: _accountId,
                items:
                [
                    new OutlineItem(id: _jobId, kind: LibraryItemKind.Job, parentId: null),
                    new OutlineItem(id: _roleId, kind: LibraryItemKind.Role, parentId: _jobId),
                    new OutlineItem(id: _otherRoleId, kind: LibraryItemKind.Role, parentId: _jobId),
                    .. _projectIds.Select(selector: id =>
                            new OutlineItem(id: id, kind: LibraryItemKind.Project, parentId: null)),
                    .. _ownSectionIds.Select(selector: id =>
                            new OutlineItem(id: id, kind: LibraryItemKind.CustomSection, parentId: null)),
                    .. _bulletIds.Select(selector: id =>
                            new OutlineItem(id: id, kind: LibraryItemKind.Bullet, parentId: _roleId)),
                ]);
        _host = _store.CreateHost();
    }

    /// <summary>
    /// A resume is made with a clean name and nothing else. The creation runs twice, and both runs make the one id, at
    /// the moment the store gives to the run that is kept.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Create_ChangeThatRunsTwice_MakesOneEmptyResume()
    {
        _store.IsBeatenOnce = true;

        JsonElement resume = InMemoryLibraryStore.DoneItemOf(answer: await CreateAsync(name: "  Backend roles "));

        Guid id = IdOf(item: resume);
        id.Version.ShouldBe(expected: 7);
        _store.LastRuns.Count.ShouldBe(expected: 2);
        _store.LastRuns.ShouldAllBe(elementPredicate: run => run.Single() == id);
        TextOf(item: resume, name: "Name").ShouldBe(expected: "Backend roles");
        NumberOf(item: resume, name: "Version").ShouldBe(expected: 1);
        NumberOf(item: resume, name: "Revision").ShouldBe(expected: 1);
        resume.GetProperty(propertyName: "CreatedAt")
                .GetDateTimeOffset()
                .ShouldBe(expected: InMemoryResumeStore.Now + InMemoryResumeStore.BeatenFor);
        resume.GetProperty(propertyName: "Items").GetArrayLength().ShouldBe(expected: 0);
        resume.GetProperty(propertyName: "Sections").GetArrayLength().ShouldBe(expected: 0);
        (await ReadAsync(resumeId: id)).GetRawText().ShouldBe(expected: resume.GetRawText());
        IdOf(item: (await ListAsync()).ShouldHaveSingleItem()).ShouldBe(expected: id);
    }

    /// <summary>
    /// A name that breaks a rule is refused under its path before the store is asked, also for another library.
    /// </summary>
    /// <param name="length">The length of the name, or nothing for a missing one.</param>
    /// <param name="sign">The sign the name is made of.</param>
    /// <param name="error">The error.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(null, ' ', "name Required")]
    [InlineData(0, ' ', "name Required")]
    [InlineData(3, ' ', "name Required")]
    [InlineData(201, 'n', "name TooLong 200")]
    public async Task Create_NameThatBreaksARule_IsRefusedBeforeTheStore(int? length, char sign, string error)
    {
        string? name = length is int count ? new string(c: sign, count: count) : null;

        InMemoryLibraryStore.ShouldRefuse(answer: await CreateAsync(name: name), errors: error);
        InMemoryLibraryStore.ShouldRefuse(
                answer: await AskAsync(useCase: "CreateAsync", arguments: [_accountId, _otherAccountId, name]),
                errors: error);

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A form that was opened for the library of another account makes no resume in either of them.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Create_LibraryOfAnotherAccount_IsNotFoundBeforeTheStore()
    {
        JsonElement answer = await AskAsync(
                useCase: "CreateAsync",
                arguments: [_accountId, _otherAccountId, Name]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>An account takes 200 resumes and no more, and the resumes of another account do not count.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Create_After200Resumes_IsListFull()
    {
        const int Bound = 200;
        for (int index = 0; index < Bound; index++)
        {
            await CreatedAsync();
        }

        InMemoryLibraryStore.ShouldEnd(answer: await CreateAsync(name: Name), outcome: "ListFull");

        (await ListAsync()).Length.ShouldBe(expected: Bound);
        await CreatedAsync(accountId: _otherAccountId);
    }

    /// <summary>
    /// An account that is gone ends every use case so, but the read of one resume, which finds none of it.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EveryUseCase_AccountWithoutARow_IsAccountGone()
    {
        JsonElement[] answers =
        [
            await AskAsync(useCase: "ListAsync", arguments: [_unknownId]),
            await AskAsync(useCase: "CreateAsync", arguments: [_unknownId, _unknownId, Name]),
            .. (await AskEveryUseCaseAsync(resumeId: _unknownId, accountId: _unknownId)).Skip(count: 1),
        ];

        foreach (JsonElement answer in answers)
        {
            InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "AccountGone");
        }
    }

    /// <summary>
    /// The list has the newest resume first, names the library, and holds only the resumes of the account.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task List_ThreeResumes_HasTheNewestFirst()
    {
        List<Guid> ids = [];
        for (int index = 0; index < 3; index++)
        {
            ids.Insert(index: 0, item: await CreatedAsync());
            _store.Clock.Advance(by: TimeSpan.FromMinutes(minutes: 1));
        }

        JsonElement list = InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ListAsync", arguments: [_accountId]));

        list.GetProperty(propertyName: "LibraryId").GetGuid().ShouldBe(expected: _accountId);
        JsonElement[] resumes = [.. list.GetProperty(propertyName: "Resumes").EnumerateArray()];
        resumes.Select(selector: IdOf).ShouldBe(expected: ids);
        TextOf(item: resumes[0], name: "Name").ShouldBe(expected: Name);
        NumberOf(item: resumes[0], name: "Version").ShouldBe(expected: 1);
        resumes[^1].GetProperty(propertyName: "CreatedAt")
                .GetDateTimeOffset()
                .ShouldBe(expected: InMemoryResumeStore.Now);
        (await ListAsync(accountId: _otherAccountId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A tick answers the whole resume with one row, the same tick again changes nothing, and an item that is left out
    /// keeps its one row. No tick raises the version. Each change runs twice and makes the one row id.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ShowItems_OneItem_AnswersTheWholeResume()
    {
        _store.IsBeatenOnce = true;
        Guid id = await CreatedAsync();

        JsonElement ticked = await ShownAsync(resumeId: id, isShown: true, itemIds: _jobId);

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeItemsTicked);
        _store.LastRuns.Count.ShouldBe(expected: 2);
        _store.LastRuns[0].Length.ShouldBe(expected: 2);
        _store.LastRuns[1].ShouldBe(expected: _store.LastRuns[0]);
        RowsOf(resume: ticked).ShouldBe(expected: [$"{_jobId} True -"]);
        NumberOf(item: ticked, name: "Revision").ShouldBe(expected: 2);
        NumberOf(item: ticked, name: "Version").ShouldBe(expected: 1);
        (await ReadAsync(resumeId: id)).GetRawText().ShouldBe(expected: ticked.GetRawText());

        JsonElement again = await ShownAsync(resumeId: id, isShown: true, itemIds: _jobId);

        again.GetRawText().ShouldBe(expected: ticked.GetRawText());

        JsonElement leftOut = await ShownAsync(resumeId: id, isShown: false, itemIds: _jobId);

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeItemsLeftOut);
        RowsOf(resume: leftOut).ShouldBe(expected: [$"{_jobId} False -"]);
        NumberOf(item: leftOut, name: "Revision").ShouldBe(expected: 3);
    }

    /// <summary>A ticked item under one that is not ticked is stored as it was sent: no parent gets a row.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ShowItems_ChildOfAnItemThatIsNotIn_IsStoredAsItWasSent()
    {
        Guid id = await CreatedAsync();
        await ShownAsync(resumeId: id, isShown: false, itemIds: _roleId);

        JsonElement resume = await ShownAsync(resumeId: id, isShown: true, itemIds: _bulletIds[0]);

        RowsOf(resume: resume).ShouldBe(
                expected: [$"{_roleId} False -", $"{_bulletIds[0]} True -"],
                ignoreOrder: true);
    }

    /// <summary>One tick names 500 items at most. One more is refused with the bound, before the store.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ShowItems_500And501Items_AreAcceptedAndRefused()
    {
        Guid id = await CreatedAsync();
        _bulletIds.Length.ShouldBe(expected: 500);

        JsonElement resume = await ShownAsync(resumeId: id, isShown: true, itemIds: _bulletIds);

        RowsOf(resume: resume).ShouldBe(
                expected: _bulletIds.Select(selector: bulletId => $"{bulletId} True -"),
                ignoreOrder: true);
        int calls = _store.Calls;
        InMemoryLibraryStore.ShouldRefuse(
                answer: await ShowAsync(resumeId: id, isShown: true, itemIds: [.. _bulletIds, _jobId]),
                errors: "itemIds TooLong 500");
        _store.Calls.ShouldBe(expected: calls);
    }

    /// <summary>A tick of no item and one that names an item twice are refused before the store.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ShowItems_NoItemOrOneTwice_IsRefusedBeforeTheStore()
    {
        Guid[][] lists = [[], [_jobId, _roleId, _jobId]];
        foreach (Guid[] itemIds in lists)
        {
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await ShowAsync(resumeId: _unknownId, isShown: true, itemIds: itemIds),
                    errors: "itemIds Invalid");
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>One item that is not in the library ends the whole tick, and nothing of it is stored.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ShowItems_OneItemThatIsNotInTheLibrary_IsNotFound()
    {
        Guid id = await CreatedAsync();

        JsonElement answer = await ShowAsync(resumeId: id, isShown: true, itemIds: [_jobId, _unknownId]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        RowsOf(resume: await ReadAsync(resumeId: id)).ShouldBeEmpty();
    }

    /// <summary>A resume of another account and one that never was end alike, for a read and for a change.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EveryUseCase_ResumeOfAnotherAccountOrOfNobody_IsNotFound()
    {
        Guid foreignId = await CreatedAsync(accountId: _otherAccountId);

        foreach (Guid id in new[] { foreignId, _unknownId })
        {
            foreach (JsonElement answer in await AskEveryUseCaseAsync(resumeId: id))
            {
                InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
            }
        }

        JsonElement kept = (await ListAsync(accountId: _otherAccountId)).ShouldHaveSingleItem();
        TextOf(item: kept, name: "Name").ShouldBe(expected: Name);
    }

    /// <summary>
    /// A rename with the version the user saw raises it, one with an older version is refused, and the name the resume
    /// has changes nothing.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Rename_SeenVersionAndAnOlderOne_RaisesAndIsItemChanged()
    {
        const string OtherName = "Lead roles";
        _store.IsBeatenOnce = true;
        Guid id = await CreatedAsync();

        JsonElement renamed = InMemoryLibraryStore.DoneItemOf(
                answer: await RenameAsync(resumeId: id, version: 1, name: $" {OtherName} "));

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeRenamed);
        TextOf(item: renamed, name: "Name").ShouldBe(expected: OtherName);
        NumberOf(item: renamed, name: "Version").ShouldBe(expected: 2);
        NumberOf(item: renamed, name: "Revision").ShouldBe(expected: 2);

        InMemoryLibraryStore.ShouldEnd(
                answer: await RenameAsync(resumeId: id, version: 1, name: Name),
                outcome: "ItemChanged");
        JsonElement again = InMemoryLibraryStore.DoneItemOf(
                answer: await RenameAsync(resumeId: id, version: 2, name: OtherName));

        again.GetRawText().ShouldBe(expected: renamed.GetRawText());
        (await ReadAsync(resumeId: id)).GetRawText().ShouldBe(expected: renamed.GetRawText());
    }

    /// <summary>A blank name and one that is too long are refused before the store is asked.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Rename_NameThatBreaksARule_IsRefusedBeforeTheStore()
    {
        InMemoryLibraryStore.ShouldRefuse(
                answer: await RenameAsync(resumeId: _unknownId, version: 1, name: " "),
                errors: "name Required");
        InMemoryLibraryStore.ShouldRefuse(
                answer: await RenameAsync(resumeId: _unknownId, version: 1, name: new string(c: 'n', count: 201)),
                errors: "name TooLong 200");

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A deletion names the version and answers no resume. After it every use case ends as for a resume that never
    /// was, a second deletion too.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Delete_SeenVersion_EndsTheResumeForEveryUseCase()
    {
        Guid keptId = await CreatedAsync();
        Guid id = await CreatedAsync();
        InMemoryLibraryStore.ShouldEnd(answer: await DeleteAsync(resumeId: id, version: 2), outcome: "ItemChanged");

        InMemoryLibraryStore.ShouldEnd(answer: await DeleteAsync(resumeId: id, version: 1), outcome: "Done");

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeDeleted);
        foreach (JsonElement answer in await AskEveryUseCaseAsync(resumeId: id))
        {
            InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        }

        IdOf(item: (await ListAsync()).ShouldHaveSingleItem()).ShouldBe(expected: keptId);
    }

    /// <summary>
    /// A whole list of 200 items gets places from 1 on in the order that was sent, and no word on a tick. One id more
    /// is refused with the bound, before the store.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderItems_200And201Items_AreAcceptedAndRefused()
    {
        _store.IsBeatenOnce = true;
        Guid id = await CreatedAsync();
        _projectIds.Length.ShouldBe(expected: 200);
        Guid[] order = [.. _projectIds.Reverse()];

        JsonElement resume = InMemoryLibraryStore.DoneItemOf(
                answer: await OrderItemsAsync(resumeId: id, itemIds: order));

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeItemsOrdered);
        _store.LastRuns.Count.ShouldBe(expected: 2);
        _store.LastRuns[1].ShouldBe(expected: _store.LastRuns[0]);
        RowsOf(resume: resume).ShouldBe(
                expected: order.Select(selector: (itemId, index) => $"{itemId} - {index + 1}"),
                ignoreOrder: true);
        NumberOf(item: resume, name: "Revision").ShouldBe(expected: 2);
        NumberOf(item: resume, name: "Version").ShouldBe(expected: 1);
        int calls = _store.Calls;
        InMemoryLibraryStore.ShouldRefuse(
                answer: await OrderItemsAsync(resumeId: id, itemIds: [.. order, _unknownId]),
                errors: "itemIds TooLong 200");
        _store.Calls.ShouldBe(expected: calls);
    }

    /// <summary>An order of no item and one that names an item twice are refused before the store.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderItems_NoItemOrOneTwice_IsRefusedBeforeTheStore()
    {
        Guid[][] lists = [[], [_roleId, _otherRoleId, _roleId]];
        foreach (Guid[] itemIds in lists)
        {
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await OrderItemsAsync(resumeId: _unknownId, itemIds: itemIds),
                    errors: "itemIds Invalid");
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// An order that leaves an item of its list out is refused, and so is one that names an item the library has not.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderItems_PartOfAListOrAnUnknownItem_IsOrderChangedOrNotFound()
    {
        Guid id = await CreatedAsync();

        InMemoryLibraryStore.ShouldEnd(
                answer: await OrderItemsAsync(resumeId: id, itemIds: [_otherRoleId]),
                outcome: "OrderChanged");
        InMemoryLibraryStore.ShouldEnd(
                answer: await OrderItemsAsync(resumeId: id, itemIds: [_otherRoleId, _unknownId]),
                outcome: "NotFound");

        RowsOf(resume: await ReadAsync(resumeId: id)).ShouldBeEmpty();
    }

    /// <summary>
    /// An order of the sections takes the seven fixed ones and 200 own ones, which count in one sequence. One place
    /// more is refused with the bound, before the store.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderSections_207And208Places_AreAcceptedAndRefused()
    {
        _store.IsBeatenOnce = true;
        Guid id = await CreatedAsync();
        (string? Section, Guid? ItemId)?[] order = [.. OwnPlaces(), .. _fixedPlaces.Reverse()];
        order.Length.ShouldBe(expected: 207);

        JsonElement resume = InMemoryLibraryStore.DoneItemOf(
                answer: await OrderSectionsAsync(resumeId: id, places: order));

        _store.LastAction.ShouldBe(expected: ChangeAction.ResumeSectionsOrdered);
        _store.LastRuns.Count.ShouldBe(expected: 2);
        _store.LastRuns[1].ShouldBe(expected: _store.LastRuns[0]);
        RowsOf(resume: resume).ShouldBe(
                expected: _ownSectionIds.Select(selector: (itemId, index) => $"{itemId} - {index + 1}"),
                ignoreOrder: true);
        resume.GetProperty(propertyName: "Sections")
                .EnumerateArray()
                .Select(selector: row => $"{WordOf(row: row, name: "Section")} {WordOf(row: row, name: "Position")}")
                .ShouldBe(
                        expected:
                        [
                            "Certifications 201",
                            "Projects 202",
                            "Languages 203",
                            "Skills 204",
                            "Education 205",
                            "WorkExperience 206",
                            "Summaries 207",
                        ],
                        ignoreOrder: true);
        NumberOf(item: resume, name: "Revision").ShouldBe(expected: 2);
        int calls = _store.Calls;
        InMemoryLibraryStore.ShouldRefuse(
                answer: await OrderSectionsAsync(resumeId: id, places: [.. order, (null, _unknownId)]),
                errors: "sections TooLong 207");
        _store.Calls.ShouldBe(expected: calls);
    }

    /// <summary>
    /// A place that names no section or two, one whose section is none, and a section that is named twice are refused
    /// under the path of the list, and so is an order without a place. The store is not asked for any of them.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderSections_PlaceThatNamesNotOneSection_IsRefusedBeforeTheStore()
    {
        Guid ownId = _ownSectionIds[0];
        (string? Section, Guid? ItemId)?[][] orders =
        [
            [],
            [.. _fixedPlaces, null],
            [.. _fixedPlaces, (null, null)],
            [.. _fixedPlaces, ("Skills", ownId)],
            [.. _fixedPlaces, ("Unknown", null)],
            [.. _fixedPlaces, ("99", null)],
            [.. _fixedPlaces, ("Education", null)],
            [.. _fixedPlaces, (null, ownId), (null, ownId)],
        ];

        foreach ((string? Section, Guid? ItemId)?[] order in orders)
        {
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await OrderSectionsAsync(resumeId: _unknownId, places: order),
                    errors: "sections Invalid");
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// An order that leaves a section out is refused, and so is one that names an item that is no section.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task OrderSections_PartOrAnItemThatIsNoSection_IsOrderChangedOrNotFound()
    {
        Guid id = await CreatedAsync();

        InMemoryLibraryStore.ShouldEnd(
                answer: await OrderSectionsAsync(resumeId: id, places: _fixedPlaces),
                outcome: "OrderChanged");
        InMemoryLibraryStore.ShouldEnd(
                answer: await OrderSectionsAsync(resumeId: id, places: [.. _fixedPlaces, (null, _jobId)]),
                outcome: "NotFound");

        (await ReadAsync(resumeId: id)).GetProperty(propertyName: "Sections").GetArrayLength().ShouldBe(expected: 0);
    }

    /// <summary>Stops the host of the test.</summary>
    /// <returns>A task that completes when the host is stopped.</returns>
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private const string Name = "Backend roles";

    private static readonly Guid _accountId = Guid.NewGuid();
    private static readonly Guid _otherAccountId = Guid.NewGuid();
    private static readonly Guid _unknownId = Guid.NewGuid();
    private static readonly Guid _jobId = Guid.NewGuid();
    private static readonly Guid _roleId = Guid.NewGuid();
    private static readonly Guid _otherRoleId = Guid.NewGuid();
    private static readonly Guid[] _bulletIds = NewIds(count: 500);
    private static readonly Guid[] _projectIds = NewIds(count: 200);
    private static readonly Guid[] _ownSectionIds = NewIds(count: 200);

    private static readonly (string? Section, Guid? ItemId)?[] _fixedPlaces =
    [
        ("Summaries", null),
        ("WorkExperience", null),
        ("Education", null),
        ("Skills", null),
        ("Languages", null),
        ("Projects", null),
        ("Certifications", null),
    ];

    private readonly InMemoryResumeStore _store = new(accountIds: [_accountId, _otherAccountId]);
    private readonly ResumeApiFactory _host;

    private static Guid[] NewIds(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: _ => Guid.NewGuid())];
    }

    private static (string? Section, Guid? ItemId)?[] OwnPlaces()
    {
        return [.. _ownSectionIds.Select(selector: id => ((string?)null, (Guid?)id))];
    }

    private static Guid IdOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Id").GetGuid();
    }

    private static int NumberOf(JsonElement item, string name)
    {
        return item.GetProperty(propertyName: name).GetInt32();
    }

    private static string? TextOf(JsonElement item, string name)
    {
        return item.GetProperty(propertyName: name).GetString();
    }

    /// <summary>Gives each row about an item in one line: the item, the word on its tick and its place.</summary>
    private static string[] RowsOf(JsonElement resume)
    {
        return
        [
            .. resume.GetProperty(propertyName: "Items").EnumerateArray().Select(selector: row => string.Join(
                    separator: ' ',
                    values:
                    [
                        WordOf(row: row, name: "ItemId"),
                        WordOf(row: row, name: "IsShown"),
                        WordOf(row: row, name: "Position"),
                    ])),
        ];
    }

    private static string WordOf(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind is JsonValueKind.Null ? "-" : value.ToString();
    }

    private Task<JsonElement> AskAsync(string useCase, params object?[] arguments)
    {
        return InMemoryResumeStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }

    private Task<JsonElement> CreateAsync(string? name, Guid? accountId = null)
    {
        Guid owner = accountId ?? _accountId;
        return AskAsync(useCase: "CreateAsync", arguments: [owner, owner, name]);
    }

    private async Task<Guid> CreatedAsync(Guid? accountId = null)
    {
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(
                answer: await CreateAsync(name: Name, accountId: accountId)));
    }

    private async Task<JsonElement> ReadAsync(Guid resumeId)
    {
        return InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ReadAsync", arguments: [_accountId, resumeId]));
    }

    private async Task<JsonElement[]> ListAsync(Guid? accountId = null)
    {
        JsonElement list = InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ListAsync", arguments: [accountId ?? _accountId]));
        return [.. list.GetProperty(propertyName: "Resumes").EnumerateArray()];
    }

    private Task<JsonElement> ShowAsync(Guid resumeId, bool isShown, Guid[] itemIds, Guid? accountId = null)
    {
        return AskAsync(useCase: "ShowItemsAsync", arguments: [accountId ?? _accountId, resumeId, isShown, itemIds]);
    }

    private async Task<JsonElement> ShownAsync(Guid resumeId, bool isShown, params Guid[] itemIds)
    {
        return InMemoryLibraryStore.DoneItemOf(
                answer: await ShowAsync(resumeId: resumeId, isShown: isShown, itemIds: itemIds));
    }

    private Task<JsonElement> RenameAsync(Guid resumeId, int version, string? name, Guid? accountId = null)
    {
        return AskAsync(useCase: "RenameAsync", arguments: [accountId ?? _accountId, resumeId, version, name]);
    }

    private Task<JsonElement> DeleteAsync(Guid resumeId, int version, Guid? accountId = null)
    {
        return AskAsync(useCase: "DeleteAsync", arguments: [accountId ?? _accountId, resumeId, version]);
    }

    private Task<JsonElement> OrderItemsAsync(Guid resumeId, Guid[] itemIds, Guid? accountId = null)
    {
        return AskAsync(useCase: "OrderItemsAsync", arguments: [accountId ?? _accountId, resumeId, itemIds]);
    }

    private Task<JsonElement> OrderSectionsAsync(
            Guid resumeId,
            (string? Section, Guid? ItemId)?[] places,
            Guid? accountId = null)
    {
        return AskAsync(
                useCase: "OrderSectionsAsync",
                arguments: [accountId ?? _accountId, resumeId, InMemoryResumeStore.Places(places: places)]);
    }

    /// <summary>
    /// Asks every use case that names a resume, the read first, each with values that are in order.
    /// </summary>
    private async Task<JsonElement[]> AskEveryUseCaseAsync(Guid resumeId, Guid? accountId = null)
    {
        Guid owner = accountId ?? _accountId;
        return
        [
            await AskAsync(useCase: "ReadAsync", arguments: [owner, resumeId]),
            await ShowAsync(resumeId: resumeId, isShown: true, itemIds: [_jobId], accountId: owner),
            await RenameAsync(resumeId: resumeId, version: 1, name: Name, accountId: owner),
            await DeleteAsync(resumeId: resumeId, version: 1, accountId: owner),
            await OrderItemsAsync(resumeId: resumeId, itemIds: [_roleId, _otherRoleId], accountId: owner),
            await OrderSectionsAsync(resumeId: resumeId, places: _fixedPlaces, accountId: owner),
        ];
    }
}
