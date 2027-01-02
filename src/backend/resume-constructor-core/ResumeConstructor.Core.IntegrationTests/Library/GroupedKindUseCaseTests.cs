using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the use cases of the two kinds that hold a list of their own and may be empty, and of the two kinds that
/// stand in those lists: what each one stores and answers, and every refusal. An item is made under a place: the
/// library for a parent, and a parent for a child. Items of one test have the same name, unless the test says another
/// one, so each list also proves that two items with the same name are two.
/// </summary>
public sealed class GroupedKindUseCaseTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="GroupedKindUseCaseTests"/> class.</summary>
    public GroupedKindUseCaseTests()
    {
        _host = _store.CreateHost(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: _clock));
    }

    /// <summary>
    /// The read of the library shows a parent with its child as both were answered, and an empty parent with an empty
    /// list.
    /// </summary>
    /// <param name="parent">The kind of the parents.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public async Task AddChild_UnderOneOfTwoParents_LeavesTheOtherEmpty(LibraryItemKind parent)
    {
        LibraryItemKind child = ChildOf(parent: parent);
        JsonElement first = InMemoryLibraryStore.DoneItemOf(
                answer: await AddAsync(kind: parent, place: _accountId, name: Name));
        JsonElement second = InMemoryLibraryStore.DoneItemOf(
                answer: await AddAsync(kind: parent, place: _accountId, name: Name));
        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{parent}Added"));

        JsonElement added = InMemoryLibraryStore.DoneItemOf(
                answer: await AddAsync(kind: child, place: IdOf(item: first), name: OtherName));

        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{child}Added"));
        NameOf(kind: child, item: added).ShouldBe(expected: OtherName);
        foreach (JsonElement item in new[] { first, second, added })
        {
            VersionOf(item: item).ShouldBe(expected: 1);
            IdOf(item: item).Version.ShouldBe(expected: 7);
            CreatedAtOf(item: item).ShouldBe(expected: InMemoryLibraryStore.Now);
        }

        JsonElement[] parents = await ListAsync(kind: parent, place: _accountId);
        parents.Select(selector: IdOf).ShouldBe(expected: [IdOf(item: first), IdOf(item: second)]);
        NameOf(kind: parent, item: parents[0]).ShouldBe(expected: Name);
        ChildrenOf(parent: parents[0]).ShouldHaveSingleItem().GetRawText().ShouldBe(expected: added.GetRawText());
        ChildrenOf(parent: parents[1]).ShouldBeEmpty();
        parents[1].GetRawText().ShouldBe(expected: second.GetRawText());
    }

    /// <summary>The last child can be deleted: its parent stays as it is, and takes a new child.</summary>
    /// <param name="child">The kind of the child.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task DeleteChild_TheLastOne_KeepsTheEmptyParent(LibraryItemKind child)
    {
        LibraryItemKind parent = ParentOf(child: child);
        Guid parentId = await AddedAsync(kind: parent, place: _accountId);
        Guid id = await AddedAsync(kind: child, place: parentId);

        JsonElement answer = await DeleteAsync(kind: child, id: id, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{child}Deleted"));
        JsonElement kept = (await ListAsync(kind: parent, place: _accountId)).ShouldHaveSingleItem();
        IdOf(item: kept).ShouldBe(expected: parentId);
        VersionOf(item: kept).ShouldBe(expected: 1);
        ChildrenOf(parent: kept).ShouldBeEmpty();
        Guid next = await AddedAsync(kind: child, place: parentId);
        (await IdsAsync(kind: child, place: parentId)).ShouldBe(expected: [next]);
    }

    /// <summary>
    /// A parent is deleted with its children by one change. Each of them, and the list they stood in, is not found
    /// afterwards, and the other parent keeps its child.
    /// </summary>
    /// <param name="parent">The kind of the parent.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public async Task DeleteParent_WithTwoChildren_TakesThemAlongInOneChange(LibraryItemKind parent)
    {
        LibraryItemKind child = ChildOf(parent: parent);
        Guid id = await AddedAsync(kind: parent, place: _accountId);
        Guid otherId = await AddedAsync(kind: parent, place: _accountId);
        Guid[] children = [await AddedAsync(kind: child, place: id), await AddedAsync(kind: child, place: id)];
        Guid keptChild = await AddedAsync(kind: child, place: otherId);
        int callsBefore = _store.Calls;

        JsonElement answer = await DeleteAsync(kind: parent, id: id, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.Calls.ShouldBe(expected: callsBefore + 1);
        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{parent}Deleted"));
        JsonElement[] answers =
        [
            await EditAsync(kind: parent, id: id, version: 1, name: OtherName),
            await EditAsync(kind: child, id: children[0], version: 1, name: OtherName),
            await EditAsync(kind: child, id: children[1], version: 1, name: OtherName),
            await DeleteAsync(kind: child, id: children[0], version: 1),
            await AddAsync(kind: child, place: id, name: OtherName),
            await ReorderAsync(kind: child, place: id, ids: children),
        ];
        foreach (JsonElement refused in answers)
        {
            InMemoryLibraryStore.ShouldEnd(answer: refused, outcome: "NotFound");
        }

        (await IdsAsync(kind: parent, place: _accountId)).ShouldBe(expected: [otherId]);
        (await IdsAsync(kind: child, place: otherId)).ShouldBe(expected: [keptChild]);
    }

    /// <summary>
    /// An add and an order name a parent of the right kind in the library of the account. An item of every other kind,
    /// a deleted parent, one of another account, the library itself and an id of nobody are not found, all alike.
    /// </summary>
    /// <param name="child">The kind of the child.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ChangeChildren_UnderWhatIsNoParentOfTheKind_AnswersNotFound(LibraryItemKind child)
    {
        Guid kept = await AddedAsync(kind: child, place: await NewPlaceAsync(kind: child));

        foreach (Guid place in await IdsOfNoItemAsync(kind: ParentOf(child: child)))
        {
            InMemoryLibraryStore.ShouldEnd(
                    answer: await AddAsync(kind: child, place: place, name: Name),
                    outcome: "NotFound");
            InMemoryLibraryStore.ShouldEnd(
                    answer: await ReorderAsync(kind: child, place: place, ids: [kept]),
                    outcome: "NotFound");
        }
    }

    /// <summary>
    /// An edit and a deletion name an item of their kind in the library of the account. An item of every other kind, a
    /// deleted one, one of another account and an id of nobody are not found, all alike.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ChangeItem_IdOfNoItemOfTheKind_AnswersNotFound(LibraryItemKind kind)
    {
        foreach (Guid id in await IdsOfNoItemAsync(kind: kind))
        {
            InMemoryLibraryStore.ShouldEnd(
                    answer: await EditAsync(kind: kind, id: id, version: 1, name: OtherName),
                    outcome: "NotFound");
            InMemoryLibraryStore.ShouldEnd(
                    answer: await DeleteAsync(kind: kind, id: id, version: 1),
                    outcome: "NotFound");
        }
    }

    /// <summary>
    /// A name that is missing or too long is told at its path, before the place, the item and its version are looked
    /// at: an id of nobody gets the same answer, and the store is not asked.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="path">The path of the name.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup, "name")]
    [InlineData(LibraryItemKind.Skill, "name")]
    [InlineData(LibraryItemKind.CustomSection, "title")]
    [InlineData(LibraryItemKind.CustomItem, "title")]
    public async Task ChangeItem_WrongName_IsToldAtItsPathForEveryId(LibraryItemKind kind, string path)
    {
        (string? Name, string Error)[] cases =
        [
            (null, $"{path} Required"),
            (" ", $"{path} Required"),
            (new string(c: 'a', count: 201), $"{path} TooLong 200"),
        ];

        foreach ((string? name, string error) in cases)
        {
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await AddAsync(kind: kind, place: _accountId, name: name),
                    errors: error);
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await AddAsync(kind: kind, place: _unknownId, name: name),
                    errors: error);
            InMemoryLibraryStore.ShouldRefuse(
                    answer: await EditAsync(kind: kind, id: _unknownId, version: 1, name: name),
                    errors: error);
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A form that was opened for the library of another account adds no parent, to neither library, and the store is
    /// not even asked.
    /// </summary>
    /// <param name="parent">The kind of the parent.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public async Task AddParent_LibraryOfAnotherAccount_AnswersNotFoundAndStoresNothing(LibraryItemKind parent)
    {
        JsonElement other = await AddAsync(kind: parent, place: _otherAccountId, name: Name);
        JsonElement unknown = await AddAsync(kind: parent, place: _unknownId, name: Name);

        InMemoryLibraryStore.ShouldEnd(answer: other, outcome: "NotFound");
        InMemoryLibraryStore.ShouldEnd(answer: unknown, outcome: "NotFound");
        _store.Calls.ShouldBe(expected: 0);
        (await IdsAsync(kind: parent, place: _accountId)).ShouldBeEmpty();
        (await IdsAsync(kind: parent, place: _otherAccountId, accountId: _otherAccountId)).ShouldBeEmpty();
    }

    /// <summary>
    /// An edit stores the other name and raises the version once; the id and the moment the item was made stay. The
    /// stored name again is a success that keeps the version, and the version before is an old one then.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task EditItem_OtherName_KeepsTheIdAndRaisesTheVersionOnce(LibraryItemKind kind)
    {
        Guid place = await NewPlaceAsync(kind: kind);
        Guid id = await AddedAsync(kind: kind, place: place);
        _clock.Advance(by: TimeSpan.FromDays(days: 1));

        JsonElement edited = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 1, name: $"  {OtherName} "));
        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{kind}Edited"));
        JsonElement same = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 2, name: OtherName));
        JsonElement lateEdit = await EditAsync(kind: kind, id: id, version: 1, name: Name);
        JsonElement lateDeletion = await DeleteAsync(kind: kind, id: id, version: 1);

        IdOf(item: edited).ShouldBe(expected: id);
        VersionOf(item: edited).ShouldBe(expected: 2);
        CreatedAtOf(item: edited).ShouldBe(expected: InMemoryLibraryStore.Now);
        NameOf(kind: kind, item: edited).ShouldBe(expected: OtherName);
        same.GetRawText().ShouldBe(expected: edited.GetRawText());
        InMemoryLibraryStore.ShouldEnd(answer: lateEdit, outcome: "ItemChanged");
        InMemoryLibraryStore.ShouldEnd(answer: lateDeletion, outcome: "ItemChanged");
        (await ListAsync(kind: kind, place: place))
                .ShouldHaveSingleItem()
                .GetRawText().ShouldBe(expected: edited.GetRawText());
    }

    /// <summary>An edited parent is answered with its children as they were.</summary>
    /// <param name="parent">The kind of the parent.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public async Task EditParent_OtherName_AnswersItWithItsChildren(LibraryItemKind parent)
    {
        LibraryItemKind child = ChildOf(parent: parent);
        Guid id = await AddedAsync(kind: parent, place: _accountId);
        Guid[] children = [await AddedAsync(kind: child, place: id), await AddedAsync(kind: child, place: id)];

        JsonElement edited = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: parent, id: id, version: 1, name: OtherName));

        ChildrenOf(parent: edited).Select(selector: IdOf).ShouldBe(expected: children);
        ChildrenOf(parent: edited).Select(selector: VersionOf).ShouldBe(expected: [1, 1]);
    }

    /// <summary>
    /// A list takes the order of the ids, and a new item stands after it without moving another one. An order that
    /// leaves one out changes nothing, and one that names an id twice or none at all is no order.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ReorderItems_ThenAddOne_KeepsTheOrderAndPutsItLast(LibraryItemKind kind)
    {
        Guid place = await NewPlaceAsync(kind: kind);
        Guid[] ids =
        [
            await AddedAsync(kind: kind, place: place),
            await AddedAsync(kind: kind, place: place),
            await AddedAsync(kind: kind, place: place),
        ];
        Guid[] order = [ids[2], ids[0], ids[1]];

        InMemoryLibraryStore.ShouldEnd(
                answer: await ReorderAsync(kind: kind, place: place, ids: order),
                outcome: "Done");
        _store.LastAction.ShouldBe(expected: ActionOf(name: $"{kind}sReordered"));
        InMemoryLibraryStore.ShouldEnd(
                answer: await ReorderAsync(kind: kind, place: place, ids: ids[..2]),
                outcome: "OrderChanged");
        InMemoryLibraryStore.ShouldRefuse(
                answer: await ReorderAsync(kind: kind, place: place, ids: [.. ids, ids[0]]),
                errors: "ids Invalid");
        InMemoryLibraryStore.ShouldRefuse(
                answer: await ReorderAsync(kind: kind, place: place, ids: []),
                errors: "ids Invalid");
        Guid added = await AddedAsync(kind: kind, place: place);

        (await IdsAsync(kind: kind, place: place)).ShouldBe(expected: [.. order, added]);
    }

    /// <summary>
    /// The children of one parent take an order and those of another parent keep theirs. A child of the other parent is
    /// not found in the list, so an order cannot move one from parent to parent.
    /// </summary>
    /// <param name="child">The kind of the children.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ReorderChildren_OfOneParent_LeavesThoseOfTheOther(LibraryItemKind child)
    {
        Guid first = await NewPlaceAsync(kind: child);
        Guid second = await NewPlaceAsync(kind: child);
        Guid[] ids = [await AddedAsync(kind: child, place: first), await AddedAsync(kind: child, place: first)];
        Guid[] others = [await AddedAsync(kind: child, place: second), await AddedAsync(kind: child, place: second)];

        InMemoryLibraryStore.ShouldEnd(
                answer: await ReorderAsync(kind: child, place: first, ids: [ids[1], ids[0]]),
                outcome: "Done");
        foreach (Guid[] order in new Guid[][] { [others[1], others[0]], [ids[0], ids[1], others[0]] })
        {
            InMemoryLibraryStore.ShouldEnd(
                    answer: await ReorderAsync(kind: child, place: first, ids: order),
                    outcome: "NotFound");
        }

        (await IdsAsync(kind: child, place: first)).ShouldBe(expected: [ids[1], ids[0]]);
        (await IdsAsync(kind: child, place: second)).ShouldBe(expected: others);
    }

    /// <summary>A list takes 200 items and no more.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task AddItem_FullList_AnswersListFull(LibraryItemKind kind)
    {
        Guid place = await NewPlaceAsync(kind: kind);
        for (int count = 0; count < LibraryLimits.MaxItemsInList; count++)
        {
            await AddedAsync(kind: kind, place: place);
        }

        JsonElement answer = await AddAsync(kind: kind, place: place, name: Name);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ListFull");
        (await IdsAsync(kind: kind, place: place)).Length.ShouldBe(expected: LibraryLimits.MaxItemsInList);
    }

    /// <summary>Every change for an account that is gone has the outcome by which the session ends.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ChangeItem_AccountIsGone_AnswersAccountGone(LibraryItemKind kind)
    {
        JsonElement[] answers =
        [
            await AddAsync(kind: kind, place: _goneAccountId, name: Name, accountId: _goneAccountId),
            await EditAsync(kind: kind, id: _unknownId, version: 1, name: Name, accountId: _goneAccountId),
            await DeleteAsync(kind: kind, id: _unknownId, version: 1, accountId: _goneAccountId),
            await ReorderAsync(kind: kind, place: _goneAccountId, ids: [_unknownId], accountId: _goneAccountId),
        ];

        foreach (JsonElement answer in answers)
        {
            InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "AccountGone");
        }
    }

    /// <summary>
    /// An item of an own section with nothing but a title is answered so, and the list of the library shows the same:
    /// no other value is put in place of a missing one. The same values again are no change.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddCustomItem_OnlyATitle_AnswersTheOthersAsNothing()
    {
        Guid place = await NewPlaceAsync(kind: LibraryItemKind.CustomItem);

        JsonElement added = InMemoryLibraryStore.DoneItemOf(
                answer: await AddItemAsync(place: place, title: "Repair evening"));
        JsonElement same = InMemoryLibraryStore.DoneItemOf(
                answer: await EditItemAsync(id: IdOf(item: added), version: 1, title: "Repair evening"));

        ValuesIn(item: added).ShouldBe(expected: "Repair evening||||");
        same.GetRawText().ShouldBe(expected: added.GetRawText());
        (await ListAsync(kind: LibraryItemKind.CustomItem, place: place))
                .ShouldHaveSingleItem()
                .GetRawText().ShouldBe(expected: added.GetRawText());
    }

    /// <summary>
    /// Every value of an item of an own section comes back at its own place, with the marks of its text, and an edit
    /// takes away each value it leaves out.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditCustomItem_ValuesLeftOut_RemovesThem()
    {
        Guid place = await NewPlaceAsync(kind: LibraryItemKind.CustomItem);
        object runs = InMemoryLibraryStore.Runs(runs:
        [
            Run(text: "Mended "),
            Run(text: "forty", isBold: true),
            Run(text: " radios", link: "https://radios.example.test"),
        ]);

        JsonElement added = InMemoryLibraryStore.DoneItemOf(answer: await AddItemAsync(
                place: place,
                title: "Repair evening",
                subtitle: "Brindlewick",
                start: "2018",
                end: "2019-11",
                runs: runs));
        JsonElement edited = InMemoryLibraryStore.DoneItemOf(
                answer: await EditItemAsync(id: IdOf(item: added), version: 1, title: "Repair evening"));

        ValuesIn(item: added).ShouldBe(
                expected: "Repair evening|Brindlewick|2018|2019-11|"
                        + "Mended  False ,forty True , radios False https://radios.example.test");
        ValuesIn(item: edited).ShouldBe(expected: "Repair evening||||");
        VersionOf(item: edited).ShouldBe(expected: 2);
    }

    /// <summary>Each wrong value of an item of an own section is told by its path, all of them together.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddCustomItem_WrongValues_NamesEachByItsPath()
    {
        const string Wrong = "\u0000";

        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddItemAsync(
                        place: _unknownId,
                        title: Wrong,
                        subtitle: Wrong,
                        start: Wrong,
                        end: Wrong,
                        runs: InMemoryLibraryStore.Runs(runs: Run(text: Wrong))),
                errors: ["title Invalid", "subtitle Invalid", "start Invalid", "end Invalid", "runs Invalid"]);
        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddItemAsync(
                        place: _unknownId,
                        title: Name,
                        start: "2021-03",
                        end: "2021-02",
                        runs: InMemoryLibraryStore.Runs(runs: Run(text: "site", link: "ftp://example.test"))),
                errors: ["end Invalid", "runs.link Invalid"]);
        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddItemAsync(
                        place: _unknownId,
                        title: Name,
                        runs: InMemoryLibraryStore.Runs(runs: [Run(text: "Mended"), null])),
                errors: "runs Invalid");

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>No name reaches a log at any level, neither a stored one nor a refused one.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public async Task ChangeItem_EveryLevelWritten_LogsNoName(LibraryItemKind kind)
    {
        const string Refused = "Keeper of\u0001 secrets";
        Guid place = await NewPlaceAsync(kind: kind);
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory host = _store.CreateHost(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            services.PostConfigure<LoggerFilterOptions>(configureOptions: options => options.Rules.Add(
                    item: new LoggerFilterRule(
                            providerName: typeof(EveryLogEntry).FullName,
                            categoryName: null,
                            logLevel: LogLevel.Trace,
                            filter: null)));
        });

        foreach (string name in new[] { Name, Refused })
        {
            await InMemoryLibraryStore.AskAsync(
                    host: host,
                    useCase: $"I{kind}Service.AddAsync",
                    arguments: [_accountId, place, ValuesOf(kind: kind, name: name)]);
        }

        logs.Entries.ShouldContain(elementPredicate: entry => entry.Level < LogLevel.Information);
        EveryLogEntry.ShouldHoldNone(
                entries: logs.Entries,
                secrets:
                [
                    new LoggedSecret(name: "the stored name", value: Name, ignoresCase: true),
                    new LoggedSecret(name: "the refused name", value: Refused, ignoresCase: true),
                ]);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private const string Name = "Brindlewick tidal looms";
    private const string OtherName = "Lantern keeping";

    private static readonly Guid _accountId = new(g: "0197a000-0000-7000-8000-000000000001");
    private static readonly Guid _otherAccountId = new(g: "0197a000-0000-7000-8000-000000000002");
    private static readonly Guid _unknownId = new(g: "0197a000-0000-7000-8000-000000000003");
    private static readonly Guid _goneAccountId = new(g: "0197a000-0000-7000-8000-000000000004");

    private readonly InMemoryLibraryStore _store = new(accountIds: [_accountId, _otherAccountId]);
    private readonly TestClock _clock = new(now: InMemoryLibraryStore.Now);
    private readonly ResumeApiFactory _host;

    private static LibraryItemKind ChildOf(LibraryItemKind parent)
    {
        return parent is LibraryItemKind.SkillGroup ? LibraryItemKind.Skill : LibraryItemKind.CustomItem;
    }

    private static LibraryItemKind ParentOf(LibraryItemKind child)
    {
        return child is LibraryItemKind.Skill ? LibraryItemKind.SkillGroup : LibraryItemKind.CustomSection;
    }

    private static bool IsParent(LibraryItemKind kind)
    {
        return kind is LibraryItemKind.SkillGroup or LibraryItemKind.CustomSection;
    }

    private static ChangeAction ActionOf(string name)
    {
        return Enum.Parse<ChangeAction>(value: name);
    }

    /// <summary>Gives what an add and an edit of a kind take: a name, or the values of a custom item.</summary>
    private static object? ValuesOf(LibraryItemKind kind, string? name)
    {
        return kind is LibraryItemKind.CustomItem
                ? ItemOf(title: name, subtitle: null, start: null, end: null, runs: null)
                : name;
    }

    private static object ItemOf(string? title, string? subtitle, string? start, string? end, object? runs)
    {
        return InMemoryLibraryStore.Dto(name: "CustomItemValuesDto", values: [title, subtitle, start, end, runs]);
    }

    private static object Run(string text, bool isBold = false, string? link = null)
    {
        return InMemoryLibraryStore.Dto(name: "TextRunDto", values: [text, isBold, link]);
    }

    /// <summary>
    /// Gives the values of an answered custom item in one line. A missing one is an empty part, and a text without runs
    /// is not taken for a missing one.
    /// </summary>
    private static string ValuesIn(JsonElement item)
    {
        string[] names = ["Title", "Subtitle", "Start", "End"];
        JsonElement runs = item.GetProperty(propertyName: "Runs");
        bool isMissing = runs.ValueKind is JsonValueKind.Null;
        string[] texts = isMissing
                ? []
                :
                [
                    .. runs.EnumerateArray().Select(selector: run => string.Join(
                            separator: ' ',
                            values: run.EnumerateObject().Select(selector: property => property.Value.ToString()))),
                ];
        isMissing.ShouldBe(expected: texts.Length == 0, customMessage: "A missing text is nothing, not an empty list.");
        return string.Join(
                separator: '|',
                values: names.Select(selector: name => item.GetProperty(propertyName: name).GetString())
                        .Append(element: string.Join(separator: ',', values: texts)));
    }

    private static string? NameOf(LibraryItemKind kind, JsonElement item)
    {
        bool isOfSkills = kind is LibraryItemKind.SkillGroup or LibraryItemKind.Skill;
        return item.GetProperty(propertyName: isOfSkills ? "Name" : "Title").GetString();
    }

    private static Guid IdOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Id").GetGuid();
    }

    private static int VersionOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Version").GetInt32();
    }

    private static DateTimeOffset CreatedAtOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "CreatedAt").GetDateTimeOffset();
    }

    private static JsonElement[] ChildrenOf(JsonElement parent)
    {
        string list = parent.TryGetProperty(propertyName: "Skills", value: out _) ? "Skills" : "Items";
        return [.. parent.GetProperty(propertyName: list).EnumerateArray()];
    }

    /// <summary>Gives a place for items of a kind: the library, or a new parent.</summary>
    private async Task<Guid> NewPlaceAsync(LibraryItemKind kind, Guid? accountId = null)
    {
        Guid library = accountId ?? _accountId;
        return IsParent(kind: kind)
                ? library
                : await AddedAsync(kind: ParentOf(child: kind), place: library, accountId: library);
    }

    /// <summary>
    /// Fills the library with every kind, and gives every id that is no item of one kind in it: the items of all other
    /// kinds, a deleted one of the kind, one of another account, the library itself and an id of nobody.
    /// </summary>
    private async Task<Guid[]> IdsOfNoItemAsync(LibraryItemKind kind)
    {
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: LibraryFiller.ItemsOfTheSections + 2);
        LibraryChangeResult? filled = await _store.ChangeAsync(
                accountId: _accountId,
                action: ChangeAction.JobAdded,
                change: (library, _) =>
                {
                    LibraryFiller.AddSections(library: library, seeds: seeds[2..]);
                    return LibraryFiller.AddJob(library: library, job: seeds[0], role: seeds[1], company: "First Ltd");
                },
                cancellationToken: TestContext.Current.CancellationToken);
        LibraryItem[] others =
        [
            .. filled.ShouldNotBeNull().Library.AddedItems.Where(predicate: item => item.Kind != kind),
        ];
        const int OtherKinds = 10;
        others.Select(selector: item => item.Kind).Distinct().Count().ShouldBe(expected: OtherKinds);
        Guid deleted = await AddedAsync(kind: kind, place: await NewPlaceAsync(kind: kind));
        InMemoryLibraryStore.ShouldEnd(
                answer: await DeleteAsync(kind: kind, id: deleted, version: 1),
                outcome: "Done");
        Guid ofAnotherAccount = await AddedAsync(
                kind: kind,
                place: await NewPlaceAsync(kind: kind, accountId: _otherAccountId),
                accountId: _otherAccountId);
        return [.. others.Select(selector: item => item.Id), deleted, ofAnotherAccount, _accountId, _unknownId];
    }

    /// <summary>Reads a list as the read of the library gives it.</summary>
    private async Task<JsonElement[]> ListAsync(LibraryItemKind kind, Guid place, Guid? accountId = null)
    {
        JsonElement library = InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: "ILibraryService.ReadAsync",
                arguments: [accountId ?? _accountId]));
        LibraryItemKind root = IsParent(kind: kind) ? kind : ParentOf(child: kind);
        JsonElement[] parents = [.. library.GetProperty(propertyName: $"{root}s").EnumerateArray()];
        return IsParent(kind: kind)
                ? parents
                : ChildrenOf(parent: parents.Single(predicate: parent => IdOf(item: parent) == place));
    }

    private async Task<Guid[]> IdsAsync(LibraryItemKind kind, Guid place, Guid? accountId = null)
    {
        return [.. (await ListAsync(kind: kind, place: place, accountId: accountId)).Select(selector: IdOf)];
    }

    private async Task<Guid> AddedAsync(LibraryItemKind kind, Guid place, Guid? accountId = null)
    {
        JsonElement answer = await AddAsync(kind: kind, place: place, name: Name, accountId: accountId);
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(answer: answer));
    }

    private Task<JsonElement> AddAsync(LibraryItemKind kind, Guid place, string? name, Guid? accountId = null)
    {
        return AskAsync(
                useCase: $"I{kind}Service.AddAsync",
                arguments: [accountId ?? _accountId, place, ValuesOf(kind: kind, name: name)]);
    }

    private Task<JsonElement> AddItemAsync(
            Guid place,
            string title,
            string? subtitle = null,
            string? start = null,
            string? end = null,
            object? runs = null)
    {
        object values = ItemOf(title: title, subtitle: subtitle, start: start, end: end, runs: runs);
        return AskAsync(useCase: "ICustomItemService.AddAsync", arguments: [_accountId, place, values]);
    }

    private Task<JsonElement> EditItemAsync(Guid id, int version, string title)
    {
        return EditAsync(kind: LibraryItemKind.CustomItem, id: id, version: version, name: title);
    }

    private Task<JsonElement> EditAsync(
            LibraryItemKind kind,
            Guid id,
            int version,
            string? name,
            Guid? accountId = null)
    {
        return AskAsync(
                useCase: $"I{kind}Service.EditAsync",
                arguments: [accountId ?? _accountId, id, version, ValuesOf(kind: kind, name: name)]);
    }

    private Task<JsonElement> DeleteAsync(LibraryItemKind kind, Guid id, int version, Guid? accountId = null)
    {
        return AskAsync(
                useCase: $"I{kind}Service.DeleteAsync",
                arguments: [accountId ?? _accountId, id, version]);
    }

    private Task<JsonElement> ReorderAsync(LibraryItemKind kind, Guid place, Guid[] ids, Guid? accountId = null)
    {
        Guid account = accountId ?? _accountId;
        return AskAsync(
                useCase: $"I{kind}Service.ReorderAsync",
                arguments: IsParent(kind: kind) ? [account, ids] : [account, place, ids]);
    }

    private Task<JsonElement> AskAsync(string useCase, object?[] arguments)
    {
        return InMemoryLibraryStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }
}
