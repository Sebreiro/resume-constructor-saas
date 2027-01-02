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
/// is refused before the store is asked. The library of the account has one job with a role and as many bullets under
/// it as one tick can name.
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

    /// <summary>An account that is gone ends every use case that can tell it so.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ListCreateAndChange_AccountWithoutARow_AreAccountGone()
    {
        JsonElement[] answers =
        [
            await AskAsync(useCase: "ListAsync", arguments: [_unknownId]),
            await AskAsync(useCase: "CreateAsync", arguments: [_unknownId, _unknownId, Name]),
            await ShowAsync(resumeId: _unknownId, isShown: true, itemIds: [_jobId], accountId: _unknownId),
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
    public async Task ReadAndChange_ResumeOfAnotherAccountOrOfNobody_AreNotFound()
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
    private static readonly Guid[] _bulletIds = NewIds(count: 500);

    private readonly InMemoryResumeStore _store = new(accountIds: [_accountId, _otherAccountId]);
    private readonly ResumeApiFactory _host;

    private static Guid[] NewIds(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: _ => Guid.NewGuid())];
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

    /// <summary>Asks every use case that names a resume, each with values that are in order.</summary>
    private async Task<JsonElement[]> AskEveryUseCaseAsync(Guid resumeId)
    {
        return
        [
            await AskAsync(useCase: "ReadAsync", arguments: [_accountId, resumeId]),
            await ShowAsync(resumeId: resumeId, isShown: true, itemIds: [_jobId]),
        ];
    }
}
