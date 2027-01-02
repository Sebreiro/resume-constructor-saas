using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using Form = System.Collections.Generic.OrderedDictionary<string, string?>;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the use cases of the kinds that stand directly in the library and have nothing under them: what each one
/// stores and answers, and every refusal. Most tests run once for each kind, on a form: the path of each value in the
/// order of the kind, each with a text. The text of a level is its name, and a formatted text is one plain run.
/// </summary>
public sealed class FlatKindUseCaseTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="FlatKindUseCaseTests"/> class.</summary>
    public FlatKindUseCaseTests()
    {
        _host = _store.CreateHost(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: _clock));
    }

    /// <summary>Gets every kind these proofs run for.</summary>
    public static TheoryData<LibraryItemKind> Kinds
    {
        get
        {
            return [.. _cases.Keys];
        }
    }

    /// <summary>
    /// A new item is answered with every value it was given and with the moment it was made, and the library holds it
    /// at the end of its list. The same values once more make a second item.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task AddItem_TheSameValuesTwice_AnswersTwoStoredItems(LibraryItemKind kind)
    {
        Form form = _cases[key: kind].Form;

        JsonElement first = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(kind: kind, form: form));
        JsonElement second = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(kind: kind, form: form));

        _store.LastAction.ShouldBe(expected: Enum.Parse<ChangeAction>(value: $"{kind}Added"));
        foreach (JsonElement item in new[] { first, second })
        {
            FormOf(item: item).ShouldBe(expected: form);
            VersionOf(item: item).ShouldBe(expected: 1);
            IdOf(item: item).Version.ShouldBe(expected: 7);
            CreatedAtOf(item: item).ShouldBe(expected: InMemoryLibraryStore.Now);
        }

        (await StoredIdsAsync(kind: kind)).ShouldBe(expected: [IdOf(item: first), IdOf(item: second)]);
    }

    /// <summary>
    /// A value that may be left out is answered as nothing, and nothing is put in its place. The item is stored so:
    /// the same values again are no change.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task AddItem_OnlyTheNeededValues_AnswersTheOthersAsNothing(LibraryItemKind kind)
    {
        Form form = SmallFormOf(kind: kind);

        JsonElement added = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(kind: kind, form: form));
        JsonElement same = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: IdOf(item: added), version: 1, form: form));

        FormOf(item: added).ShouldBe(expected: form);
        same.GetRawText().ShouldBe(expected: added.GetRawText());
    }

    /// <summary>
    /// An edit stores every other value and raises the version once; the id and the moment the item was made stay. The
    /// stored values again are a success that keeps the version.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task EditItem_OtherValues_KeepsTheIdAndRaisesTheVersionOnce(LibraryItemKind kind)
    {
        Form other = _cases[key: kind].Other;
        Guid id = await AddedAsync(kind: kind);
        _clock.Advance(by: TimeSpan.FromDays(days: 1));

        JsonElement edited = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 1, form: other));
        JsonElement same = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 2, form: other));

        _store.LastAction.ShouldBe(expected: Enum.Parse<ChangeAction>(value: $"{kind}Edited"));
        IdOf(item: edited).ShouldBe(expected: id);
        VersionOf(item: edited).ShouldBe(expected: 2);
        CreatedAtOf(item: edited).ShouldBe(expected: InMemoryLibraryStore.Now);
        FormOf(item: edited).ShouldBe(expected: other);
        same.GetRawText().ShouldBe(expected: edited.GetRawText());
    }

    /// <summary>An edit that leaves out a value takes it away from the item and raises the version.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="path">The path of the value.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Summary, "label")]
    [InlineData(LibraryItemKind.Education, "location")]
    [InlineData(LibraryItemKind.Education, "start")]
    [InlineData(LibraryItemKind.Education, "end")]
    [InlineData(LibraryItemKind.Education, Runs)]
    [InlineData(LibraryItemKind.Project, "link")]
    [InlineData(LibraryItemKind.Project, "start")]
    [InlineData(LibraryItemKind.Project, "end")]
    [InlineData(LibraryItemKind.Project, Runs)]
    [InlineData(LibraryItemKind.Certification, "issuer")]
    [InlineData(LibraryItemKind.Certification, "issued")]
    [InlineData(LibraryItemKind.Certification, "expires")]
    [InlineData(LibraryItemKind.Certification, "link")]
    public async Task EditItem_ValueLeftOut_RemovesItAndRaisesTheVersion(LibraryItemKind kind, string path)
    {
        Form form = FormWith(kind: kind, path: path, value: null);
        Guid id = await AddedAsync(kind: kind);

        JsonElement edited = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 1, form: form));

        FormOf(item: edited).ShouldBe(expected: form);
        VersionOf(item: edited).ShouldBe(expected: 2);
    }

    /// <summary>
    /// The marks of a text come back as they were sent. A wrong address in a text is told at the link of its runs, and
    /// a run that is missing at the runs.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.Project)]
    public async Task AddItem_TextWithMarks_KeepsThemAndNamesAWrongOne(LibraryItemKind kind)
    {
        JsonElement added = InMemoryLibraryStore.DoneItemOf(answer: await AddWithRunsAsync(
                kind: kind,
                runs:
                [
                    Run(text: "Led "),
                    Run(text: "nine", isBold: true),
                    Run(text: " looms", link: "https://looms.example.test"),
                ]));
        JsonElement wrongLink = await AddWithRunsAsync(
                kind: kind,
                runs: [Run(text: "site", link: "ftp://example.test")]);
        JsonElement missingRun = await AddWithRunsAsync(kind: kind, runs: [Run(text: "Led"), null]);

        added.GetProperty(propertyName: "Runs").GetRawText().ShouldBe(
                expected: """
                [{"Text":"Led ","IsBold":false,"Link":null},{"Text":"nine","IsBold":true,"Link":null},
                {"Text":" looms","IsBold":false,"Link":"https://looms.example.test"}]
                """.ReplaceLineEndings(replacementText: string.Empty));
        InMemoryLibraryStore.ShouldRefuse(answer: wrongLink, errors: "runs.link Invalid");
        InMemoryLibraryStore.ShouldRefuse(answer: missingRun, errors: "runs Invalid");
    }

    /// <summary>
    /// A second date before the first one is told at the second. The second date can stand alone: a certification that
    /// expires need not say when it was issued.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="first">The path of the first date.</param>
    /// <param name="second">The path of the second date.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Education, "start", "end")]
    [InlineData(LibraryItemKind.Project, "start", "end")]
    [InlineData(LibraryItemKind.Certification, "issued", "expires")]
    public async Task AddItem_SecondDateBeforeTheFirst_NamesTheSecond(
            LibraryItemKind kind,
            string first,
            string second)
    {
        Form form = FormWith(kind: kind, path: first, value: "2021-03");
        form[key: second] = "2021-02";

        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddAsync(kind: kind, form: form),
                errors: $"{second} Invalid");
        form[key: first] = null;
        JsonElement added = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(kind: kind, form: form));

        FormOf(item: added).ShouldBe(expected: form);
    }

    /// <summary>A request without any value is told every value the kind needs, and no other one.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="errors">The field errors in their order.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Summary, new[] { "runs Required" })]
    [InlineData(LibraryItemKind.Education, new[] { "qualification Required", "institution Required" })]
    [InlineData(LibraryItemKind.SpokenLanguage, new[] { "name Required", "level Invalid" })]
    [InlineData(LibraryItemKind.Project, new[] { "name Required" })]
    [InlineData(LibraryItemKind.Certification, new[] { "name Required" })]
    public async Task AddItem_NoValueAtAll_NamesTheNeededOnes(LibraryItemKind kind, string[] errors)
    {
        Form form = FormWith(kind: kind, value: null);

        InMemoryLibraryStore.ShouldRefuse(answer: await AddAsync(kind: kind, form: form), errors: errors);
    }

    /// <summary>
    /// Each wrong value is told by its path in the request, all of them together. They are told before the library,
    /// the item and its version are looked at, so another library and an unknown item get the same answer and the store
    /// is not asked.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="errors">The field errors in their order.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(LibraryItemKind.Summary, new[] { "runs Invalid", "label Invalid" })]
    [InlineData(
            LibraryItemKind.Education,
            new[]
            {
                "qualification Invalid", "institution Invalid", "location Invalid", "start Invalid", "end Invalid",
                "runs Invalid",
            })]
    [InlineData(LibraryItemKind.SpokenLanguage, new[] { "name Invalid", "level Invalid" })]
    [InlineData(
            LibraryItemKind.Project,
            new[] { "name Invalid", "link Invalid", "start Invalid", "end Invalid", "runs Invalid" })]
    [InlineData(
            LibraryItemKind.Certification,
            new[] { "name Invalid", "issuer Invalid", "issued Invalid", "expires Invalid", "link Invalid" })]
    public async Task ChangeItem_EveryValueWrong_NamesEachByItsPathForEveryId(LibraryItemKind kind, string[] errors)
    {
        Form form = FormWith(kind: kind, value: "\u0000");

        JsonElement[] answers =
        [
            await AddAsync(kind: kind, form: form),
            await AddAsync(kind: kind, form: form, libraryId: _otherAccountId),
            await EditAsync(kind: kind, id: _unknownId, version: 1, form: form),
        ];

        foreach (JsonElement answer in answers)
        {
            InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: errors);
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A form that was opened for the library of another account adds nothing, to neither library, and the store is not
    /// even asked. The answer is the one for a library that nobody has.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task AddItem_LibraryOfAnotherAccount_AnswersNotFoundAndStoresNothing(LibraryItemKind kind)
    {
        Form form = _cases[key: kind].Form;

        JsonElement other = await AddAsync(kind: kind, form: form, libraryId: _otherAccountId);
        JsonElement unknown = await AddAsync(kind: kind, form: form, libraryId: _unknownId);

        InMemoryLibraryStore.ShouldEnd(answer: other, outcome: "NotFound");
        unknown.GetRawText().ShouldBe(expected: other.GetRawText());
        _store.Calls.ShouldBe(expected: 0);
        (await StoredIdsAsync(kind: kind)).ShouldBeEmpty();
        (await StoredIdsAsync(kind: kind, accountId: _otherAccountId)).ShouldBeEmpty();
    }

    /// <summary>
    /// An id that no item has, one of another account, one of another kind and one of a deleted item are not found, by
    /// an edit, a deletion and an order alike.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ChangeItem_IdOfNoItemOfTheKind_AnswersNotFound(LibraryItemKind kind)
    {
        Form form = _cases[key: kind].Form;
        Guid kept = await AddedAsync(kind: kind);
        Guid deleted = await AddedAsync(kind: kind);
        InMemoryLibraryStore.ShouldEnd(
                answer: await DeleteAsync(kind: kind, id: deleted, version: 1),
                outcome: "Done");
        JsonElement ofAnotherAccount = InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: $"I{kind}Service.AddAsync",
                arguments: [_otherAccountId, _otherAccountId, ValuesOf(kind: kind, form: form)]));

        foreach (Guid id in new[] { _unknownId, deleted, IdOf(item: ofAnotherAccount), await AddedContactAsync() })
        {
            JsonElement[] answers =
            [
                await EditAsync(kind: kind, id: id, version: 1, form: form),
                await DeleteAsync(kind: kind, id: id, version: 1),
                await ReorderAsync(kind: kind, ids: [id, kept]),
            ];
            foreach (JsonElement answer in answers)
            {
                InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
            }
        }

        (await StoredIdsAsync(kind: kind)).ShouldBe(expected: [kept]);
        (await StoredIdsAsync(kind: kind, accountId: _otherAccountId))
                .ShouldBe(expected: [IdOf(item: ofAnotherAccount)]);
    }

    /// <summary>An edit and a deletion for another version than the stored one change nothing.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ChangeItem_AnotherVersion_AnswersItemChanged(LibraryItemKind kind)
    {
        Form form = _cases[key: kind].Form;
        Form other = _cases[key: kind].Other;
        Guid id = await AddedAsync(kind: kind);

        foreach (int version in new[] { 0, 2 })
        {
            InMemoryLibraryStore.ShouldEnd(
                    answer: await EditAsync(kind: kind, id: id, version: version, form: other),
                    outcome: "ItemChanged");
            InMemoryLibraryStore.ShouldEnd(
                    answer: await DeleteAsync(kind: kind, id: id, version: version),
                    outcome: "ItemChanged");
        }

        JsonElement kept = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(kind: kind, id: id, version: 1, form: form));
        VersionOf(item: kept).ShouldBe(expected: 1);
    }

    /// <summary>An item is deleted once, and another one with the same values stays.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task DeleteItem_OneOfTwo_LeavesTheOther(LibraryItemKind kind)
    {
        Guid first = await AddedAsync(kind: kind);
        Guid second = await AddedAsync(kind: kind);

        JsonElement answer = await DeleteAsync(kind: kind, id: first, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: Enum.Parse<ChangeAction>(value: $"{kind}Deleted"));
        (await StoredIdsAsync(kind: kind)).ShouldBe(expected: [second]);
    }

    /// <summary>
    /// A list takes the order of the ids. An order that leaves one out changes nothing, and one that names an id twice
    /// or none at all is no order.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ReorderItems_WholeListOrPart_TakesOnlyTheWholeOne(LibraryItemKind kind)
    {
        Guid[] ids = [await AddedAsync(kind: kind), await AddedAsync(kind: kind), await AddedAsync(kind: kind)];
        Guid[] order = [ids[2], ids[0], ids[1]];

        InMemoryLibraryStore.ShouldEnd(answer: await ReorderAsync(kind: kind, ids: order), outcome: "Done");
        _store.LastAction.ShouldBe(expected: _cases[key: kind].Reordered);
        InMemoryLibraryStore.ShouldEnd(
                answer: await ReorderAsync(kind: kind, ids: [ids[0], ids[1]]),
                outcome: "OrderChanged");
        InMemoryLibraryStore.ShouldRefuse(
                answer: await ReorderAsync(kind: kind, ids: [ids[0], ids[1], ids[2], ids[0]]),
                errors: "ids Invalid");
        InMemoryLibraryStore.ShouldRefuse(answer: await ReorderAsync(kind: kind, ids: []), errors: "ids Invalid");

        (await StoredIdsAsync(kind: kind)).ShouldBe(expected: order);
    }

    /// <summary>A list takes 200 items and no more.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task AddItem_FullList_AnswersListFull(LibraryItemKind kind)
    {
        for (int count = 0; count < LibraryLimits.MaxItemsInList; count++)
        {
            await AddedAsync(kind: kind);
        }

        JsonElement answer = await AddAsync(kind: kind, form: _cases[key: kind].Form);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ListFull");
        (await StoredIdsAsync(kind: kind)).Length.ShouldBe(expected: LibraryLimits.MaxItemsInList);
    }

    /// <summary>Every change for an account that is gone has the outcome by which the session ends.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ChangeItem_AccountIsGone_AnswersAccountGone(LibraryItemKind kind)
    {
        object values = ValuesOf(kind: kind, form: _cases[key: kind].Form);
        (string Method, object?[] Arguments)[] calls =
        [
            ("AddAsync", [_goneAccountId, _goneAccountId, values]),
            ("EditAsync", [_goneAccountId, _unknownId, 1, values]),
            ("DeleteAsync", [_goneAccountId, _unknownId, 1]),
            ("ReorderAsync", [_goneAccountId, new[] { _unknownId }]),
        ];

        foreach ((string method, object?[] arguments) in calls)
        {
            InMemoryLibraryStore.ShouldEnd(
                    answer: await AskAsync(useCase: $"I{kind}Service.{method}", arguments: arguments),
                    outcome: "AccountGone");
        }
    }

    /// <summary>A level goes in and comes out by the same name.</summary>
    /// <param name="level">The level.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData("A1")]
    [InlineData("A2")]
    [InlineData("B1")]
    [InlineData("B2")]
    [InlineData("C1")]
    [InlineData("C2")]
    [InlineData("Native")]
    public async Task AddSpokenLanguage_EachLevel_IsStoredAndAnsweredByItsName(string level)
    {
        JsonElement language = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(
                kind: LibraryItemKind.SpokenLanguage,
                form: FormWith(kind: LibraryItemKind.SpokenLanguage, path: Level, value: level)));

        FormOf(item: language)[key: Level].ShouldBe(expected: level);
        UserLibrary library = await StoredLibraryAsync(accountId: _accountId);
        library.ListOf<SpokenLanguage>(parentId: null)
                .ShouldHaveSingleItem()
                .Level.ShouldBe(expected: Enum.Parse<LanguageLevel>(value: level));
    }

    /// <summary>
    /// A missing level, the unknown one and a number of no level are refused on the level, and nothing is stored. No
    /// other level is put in its place.
    /// </summary>
    /// <param name="level">The level, or nothing.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("Unknown")]
    [InlineData("8")]
    [InlineData("-1")]
    public async Task AddSpokenLanguage_NoLevel_IsInvalidAtLevel(string? level)
    {
        Form form = FormWith(kind: LibraryItemKind.SpokenLanguage, path: Level, value: level);

        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddAsync(kind: LibraryItemKind.SpokenLanguage, form: form),
                errors: "level Invalid");
        form[key: "name"] = " ";
        InMemoryLibraryStore.ShouldRefuse(
                answer: await AddAsync(kind: LibraryItemKind.SpokenLanguage, form: form),
                errors: ["name Required", "level Invalid"]);

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A stored level that has no name stops the answer: no other level is shown for it.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddSpokenLanguage_StoredLevelWithoutAName_StopsTheAnswer()
    {
        var damaged = new DamagedLevelStore(store: _store);
        await using ResumeApiFactory host = _store.CreateHost(
                testServices: services => services.AddSingleton<ILibraryStore>(implementationInstance: damaged));
        object values = ValuesOf(
                kind: LibraryItemKind.SpokenLanguage,
                form: _cases[key: LibraryItemKind.SpokenLanguage].Form);

        await Should.ThrowAsync<ArgumentOutOfRangeException>(task: InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: "ISpokenLanguageService.AddAsync",
                arguments: [_accountId, _accountId, values]));
    }

    /// <summary>
    /// No value of an item reaches a log at any level, neither a stored one nor a refused one. The values that are too
    /// short to be told from other text, such as a date and a level, are not looked for.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ChangeItem_EveryLevelWritten_LogsNoValue(LibraryItemKind kind)
    {
        const int ShortestSecret = 11;
        Form form = _cases[key: kind].Form;
        Form refused = FormWith(kind: kind, value: "Keeper of\u0001 secrets");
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

        foreach (Form values in new[] { form, refused })
        {
            await InMemoryLibraryStore.AskAsync(
                    host: host,
                    useCase: $"I{kind}Service.AddAsync",
                    arguments: [_accountId, _accountId, ValuesOf(kind: kind, form: values)]);
        }

        logs.Entries.ShouldContain(elementPredicate: entry => entry.Level < LogLevel.Information);
        EveryLogEntry.ShouldHoldNone(
                entries: logs.Entries,
                secrets:
                [
                    .. form.Concat(second: refused)
                            .Where(predicate: pair => pair.Value?.Length >= ShortestSecret)
                            .Select(selector: pair => new LoggedSecret(
                                    name: pair.Key,
                                    value: pair.Value ?? string.Empty,
                                    ignoresCase: true)),
                ]);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private const string PortAssembly = "ResumeConstructor.Core.Application.Abstractions";
    private const string Level = "level";
    private const string Runs = "runs";

    private static readonly Guid _accountId = new(g: "0197a000-0000-7000-8000-000000000001");
    private static readonly Guid _otherAccountId = new(g: "0197a000-0000-7000-8000-000000000002");
    private static readonly Guid _unknownId = new(g: "0197a000-0000-7000-8000-000000000003");
    private static readonly Guid _goneAccountId = new(g: "0197a000-0000-7000-8000-000000000004");

    private static readonly OrderedDictionary<LibraryItemKind, KindCase> _cases = new()
    {
        {
            LibraryItemKind.Summary,
            new KindCase(
                    form: FormOf(values: [(Runs, "Weaves tidal looms by hand"), ("label", "For the lamp makers")]),
                    other: FormOf(values: [(Runs, "Builds products"), ("label", "General")]),
                    needed: [Runs],
                    reordered: ChangeAction.SummariesReordered,
                    listOf: library => library.ListOf<Summary>(parentId: null))
        },
        {
            LibraryItemKind.Education,
            new KindCase(
                    form: FormOf(values:
                    [
                        ("qualification", "Quillfeather Studies"),
                        ("institution", "Brindlewick Example College"),
                        ("location", "Upper Brindlewick"),
                        ("start", "2016-09"),
                        ("end", "2020"),
                        (Runs, "Wrote about wandering looms"),
                    ]),
                    other: FormOf(values:
                    [
                        ("qualification", "Physics"),
                        ("institution", "Example University"),
                        ("location", "Madrid"),
                        ("start", "2017"),
                        ("end", "2021-06"),
                        (Runs, "Grade 9"),
                    ]),
                    needed: ["qualification", "institution"],
                    reordered: ChangeAction.EducationReordered,
                    listOf: library => library.ListOf<Education>(parentId: null))
        },
        {
            LibraryItemKind.SpokenLanguage,
            new KindCase(
                    form: FormOf(values: [("name", "Brindlewick Sign Language"), (Level, "C1")]),
                    other: FormOf(values: [("name", "Spanish"), (Level, "Native")]),
                    needed: ["name", Level],
                    reordered: ChangeAction.SpokenLanguagesReordered,
                    listOf: library => library.ListOf<SpokenLanguage>(parentId: null))
        },
        {
            LibraryItemKind.Project,
            new KindCase(
                    form: FormOf(values:
                    [
                        ("name", "Brindlewick Lantern Map"),
                        ("link", "https://lantern.example.test/map"),
                        ("start", "2019"),
                        ("end", "2021-05"),
                        (Runs, "Charts every lantern"),
                    ]),
                    other: FormOf(values:
                    [
                        ("name", "Example app"),
                        ("link", "https://example.test/app"),
                        ("start", "2020-01"),
                        ("end", "2022"),
                        (Runs, "Open source"),
                    ]),
                    needed: ["name"],
                    reordered: ChangeAction.ProjectsReordered,
                    listOf: library => library.ListOf<Project>(parentId: null))
        },
        {
            LibraryItemKind.Certification,
            new KindCase(
                    form: FormOf(values:
                    [
                        ("name", "Certified Lantern Keeper"),
                        ("issuer", "Guild of Brindlewick"),
                        ("issued", "2024-05"),
                        ("expires", "2027"),
                        ("link", "https://guild.example.test/proof"),
                    ]),
                    other: FormOf(values:
                    [
                        ("name", "Cloud"),
                        ("issuer", "Example Institute"),
                        ("issued", "2025"),
                        ("expires", "2028-05"),
                        ("link", "https://example.test/proof"),
                    ]),
                    needed: ["name"],
                    reordered: ChangeAction.CertificationsReordered,
                    listOf: library => library.ListOf<Certification>(parentId: null))
        },
    };

    private readonly InMemoryLibraryStore _store = new(accountIds: [_accountId, _otherAccountId]);
    private readonly TestClock _clock = new(now: InMemoryLibraryStore.Now);
    private readonly ResumeApiFactory _host;

    private static Form FormOf(params IEnumerable<(string Path, string? Value)> values)
    {
        var form = new Form(comparer: StringComparer.Ordinal);
        foreach ((string path, string? value) in values)
        {
            form.Add(key: path, value: value);
        }

        return form;
    }

    /// <summary>Gives the form of a kind with one other value.</summary>
    private static Form FormWith(LibraryItemKind kind, string path, string? value)
    {
        Form form = FormOf(values: _cases[key: kind].Form.Select(selector: pair => (pair.Key, pair.Value)));
        form[key: path] = value;
        return form;
    }

    /// <summary>Gives the form of a kind with the same text, or nothing, at every path, and without a level.</summary>
    private static Form FormWith(LibraryItemKind kind, string? value)
    {
        return FormOf(values: _cases[key: kind].Form.Keys.Select(
                selector: path => (path, path is Level ? null : value)));
    }

    /// <summary>Gives the form of a kind without the values that may be left out.</summary>
    private static Form SmallFormOf(LibraryItemKind kind)
    {
        KindCase kindCase = _cases[key: kind];
        return FormOf(values: kindCase.Form.Select(
                selector: pair => (pair.Key, kindCase.Needed.Contains(value: pair.Key) ? pair.Value : null)));
    }

    /// <summary>Makes the values of a request from a form.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="form">The form.</param>
    /// <param name="runs">The runs that stand in place of the text of the form, or nothing to take that text.</param>
    private static object ValuesOf(LibraryItemKind kind, Form form, object? runs = null)
    {
        return InMemoryLibraryStore.Dto(
                name: $"{kind}ValuesDto",
                values:
                [
                    .. form.Select(selector: pair => pair.Key is Runs && runs is not null
                            ? runs
                            : ArgumentOf(path: pair.Key, value: pair.Value)),
                ]);
    }

    private static object? ArgumentOf(string path, string? value)
    {
        return path switch
        {
            Level when value is not null => Enum.Parse(enumType: LevelType(), value: value),
            Runs when value is not null => InMemoryLibraryStore.Runs(runs: Run(text: value)),
            _ => value,
        };
    }

    private static object Run(string text, bool isBold = false, string? link = null)
    {
        return InMemoryLibraryStore.Dto(name: "TextRunDto", values: [text, isBold, link]);
    }

    private static Type LevelType()
    {
        return Assembly.Load(assemblyString: PortAssembly)
                .GetType(name: $"{PortAssembly}.Library.LanguageLevel", throwOnError: false)
                .ShouldNotBeNull();
    }

    /// <summary>Reads every value of an answered item into a form, in the order in which it is answered.</summary>
    private static Form FormOf(JsonElement item)
    {
        string[] common = ["Id", "Version", "CreatedAt"];
        item.EnumerateObject()
                .Take(count: common.Length)
                .Select(selector: property => property.Name)
                .ShouldBe(expected: common);
        return FormOf(values: item.EnumerateObject()
                .Skip(count: common.Length)
                .Select(selector: property => (
                        JsonNamingPolicy.CamelCase.ConvertName(name: property.Name),
                        TextOf(value: property.Value))));
    }

    private static string? TextOf(JsonElement value)
    {
        if (value.ValueKind is not JsonValueKind.Array)
        {
            return value.GetString();
        }

        JsonElement run = value.EnumerateArray().ShouldHaveSingleItem();
        run.GetProperty(propertyName: "IsBold").GetBoolean().ShouldBeFalse();
        run.GetProperty(propertyName: "Link").GetString().ShouldBeNull();
        return run.GetProperty(propertyName: "Text").GetString();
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

    private async Task<UserLibrary> StoredLibraryAsync(Guid accountId)
    {
        UserLibrary? library = await _store.ReadAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        return library.ShouldNotBeNull();
    }

    private async Task<Guid[]> StoredIdsAsync(LibraryItemKind kind, Guid? accountId = null)
    {
        UserLibrary library = await StoredLibraryAsync(accountId: accountId ?? _accountId);
        return [.. _cases[key: kind].ListOf(arg: library).Select(selector: item => item.Id)];
    }

    private async Task<Guid> AddedAsync(LibraryItemKind kind)
    {
        JsonElement answer = await AddAsync(kind: kind, form: _cases[key: kind].Form);
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(answer: answer));
    }

    private async Task<Guid> AddedContactAsync()
    {
        object values = InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: ["Phone", "1", null]);
        JsonElement answer = await AskAsync(
                useCase: "IContactService.AddAsync",
                arguments: [_accountId, _accountId, values]);
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(answer: answer));
    }

    private Task<JsonElement> AddAsync(LibraryItemKind kind, Form form, Guid? libraryId = null)
    {
        return AskAsync(
                useCase: $"I{kind}Service.AddAsync",
                arguments: [_accountId, libraryId ?? _accountId, ValuesOf(kind: kind, form: form)]);
    }

    private Task<JsonElement> AddWithRunsAsync(LibraryItemKind kind, params object?[] runs)
    {
        object values = ValuesOf(
                kind: kind,
                form: _cases[key: kind].Form,
                runs: InMemoryLibraryStore.Runs(runs: runs));
        return AskAsync(useCase: $"I{kind}Service.AddAsync", arguments: [_accountId, _accountId, values]);
    }

    private Task<JsonElement> EditAsync(LibraryItemKind kind, Guid id, int version, Form form)
    {
        return AskAsync(
                useCase: $"I{kind}Service.EditAsync",
                arguments: [_accountId, id, version, ValuesOf(kind: kind, form: form)]);
    }

    private Task<JsonElement> DeleteAsync(LibraryItemKind kind, Guid id, int version)
    {
        return AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [_accountId, id, version]);
    }

    private Task<JsonElement> ReorderAsync(LibraryItemKind kind, Guid[] ids)
    {
        return AskAsync(useCase: $"I{kind}Service.ReorderAsync", arguments: [_accountId, ids]);
    }

    private Task<JsonElement> AskAsync(string useCase, object?[] arguments)
    {
        return InMemoryLibraryStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }

    /// <summary>What the proofs need to know of one kind.</summary>
    private sealed class KindCase
    {
        internal KindCase(
                Form form,
                Form other,
                string[] needed,
                ChangeAction reordered,
                Func<UserLibrary, IReadOnlyList<LibraryItem>> listOf)
        {
            Form = form;
            Other = other;
            Needed = needed;
            Reordered = reordered;
            ListOf = listOf;
        }

        /// <summary>Gets a form with a value at every path.</summary>
        internal Form Form { get; }

        /// <summary>Gets a form with another value at every path.</summary>
        internal Form Other { get; }

        /// <summary>Gets the paths of the values the kind needs.</summary>
        internal string[] Needed { get; }

        /// <summary>Gets the action of an order.</summary>
        internal ChangeAction Reordered { get; }

        /// <summary>Gets the list of the kind in a library.</summary>
        internal Func<UserLibrary, IReadOnlyList<LibraryItem>> ListOf { get; }
    }

    /// <summary>A store whose stored spoken languages have a level that is none, as a damaged row would.</summary>
    private sealed class DamagedLevelStore : ILibraryStore
    {
        /// <inheritdoc />
        public Task<UserLibrary?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _store.ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<LibraryChangeResult?> ChangeAsync(
                Guid accountId,
                ChangeAction action,
                Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
                CancellationToken cancellationToken)
        {
            LibraryChangeResult? result = await _store.ChangeAsync(
                    accountId: accountId,
                    action: action,
                    change: change,
                    cancellationToken: cancellationToken);
            typeof(SpokenLanguage).GetProperty(name: nameof(SpokenLanguage.Level))
                    .ShouldNotBeNull()
                    .SetValue(obj: result.ShouldNotBeNull().Item, value: (LanguageLevel)99);
            return result;
        }

        internal DamagedLevelStore(ILibraryStore store)
        {
            _store = store;
        }

        private readonly ILibraryStore _store;
    }
}
