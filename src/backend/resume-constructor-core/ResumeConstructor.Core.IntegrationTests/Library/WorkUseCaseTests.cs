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
/// Proofs of the use cases of the jobs, the roles and the bullets: what each one stores and answers, and every
/// refusal. How a job is added is proved by <see cref="LibraryUseCaseTests"/>.
/// </summary>
public sealed class WorkUseCaseTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="WorkUseCaseTests"/> class.</summary>
    public WorkUseCaseTests()
    {
        _host = _store.CreateHost();
    }

    /// <summary>A text is plain signs: what looks like markup or code comes back as it was typed.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData("<script>alert('x')</script> & <b>bold</b>")]
    [InlineData("&lt;b&gt; \\u003cb\\u003e {{ x }} ${y} %00")]
    [InlineData("'; DROP TABLE jobs; -- \\n")]
    public async Task AddBullet_TextThatLooksLikeCode_IsAnsweredAsTyped(string text)
    {
        Guid roleId = await AddJobAsync(company: Company);

        JsonElement bullet = InMemoryLibraryStore.DoneItemOf(
                answer: await AddBulletAsync(roleId: roleId, runs: InMemoryLibraryStore.Runs(runs: Run(text: text))));

        _store.LastAction.ShouldBe(expected: ChangeAction.BulletAdded);
        bullet.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 1);
        bullet.GetProperty(propertyName: "Id").GetGuid().Version.ShouldBe(expected: 7);
        TextOf(bullet: bullet).ShouldBe(expected: text);
        JsonElement role = (await JobsAsync())[0].GetProperty(propertyName: "Roles")[0];
        role.GetProperty(propertyName: "Bullets")[0].GetRawText().ShouldBe(expected: bullet.GetRawText());
    }

    /// <summary>The marks of a text are stored with it.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_BoldRunAndLink_KeepsTheMarks()
    {
        Guid roleId = await AddJobAsync(company: Company);

        JsonElement bullet = InMemoryLibraryStore.DoneItemOf(answer: await AddBulletAsync(
                roleId: roleId,
                runs: InMemoryLibraryStore.Runs(runs:
                [
                    Run(text: "Led", isBold: true),
                    Run(text: " the team", link: "https://example.test/team"),
                ])));

        JsonElement runs = bullet.GetProperty(propertyName: "Runs");
        runs[0].GetProperty(propertyName: "IsBold").GetBoolean().ShouldBeTrue();
        runs[1].GetProperty(propertyName: "Link").GetString().ShouldBe(expected: "https://example.test/team");
    }

    /// <summary>A run that is nothing is a wrong text and no error of the server.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_NullRun_AnswersAFieldError()
    {
        JsonElement answer = await AddBulletAsync(
                roleId: _unknownId,
                runs: InMemoryLibraryStore.Runs(runs: [Run(text: "Led"), null]));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A bullet needs a text: no list, no run and only white space are all none.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_NoRuns_AnswersRequired()
    {
        object?[] missing =
        [
            null,
            InMemoryLibraryStore.Runs(runs: []),
            InMemoryLibraryStore.Runs(runs: [Run(text: ""), Run(text: "  ")]),
        ];
        foreach (object? runs in missing)
        {
            JsonElement answer = await AddBulletAsync(roleId: _unknownId, runs: runs);

            InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs Required"]);
        }

        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A link that a text may not have is named as the link, apart from the text.</summary>
    /// <param name="link">The link.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,x")]
    [InlineData("/relative")]
    [InlineData("")]
    public async Task AddBullet_WrongLink_NamesTheLink(string link)
    {
        JsonElement answer = await AddBulletAsync(
                roleId: _unknownId,
                runs: InMemoryLibraryStore.Runs(runs: Run(text: "Led", link: link)));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs.link Invalid"]);
    }

    /// <summary>Half of a pair of signs is no text, and it could not be stored.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_LoneSurrogate_AnswersInvalid()
    {
        JsonElement answer = await AddBulletAsync(
                roleId: _unknownId,
                runs: InMemoryLibraryStore.Runs(runs: Run(text: "Led \ud83d")));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs Invalid"]);
    }

    /// <summary>A text that is too long is told with its limit.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_TextOverTheLimit_AnswersTooLong()
    {
        JsonElement answer = await AddBulletAsync(
                roleId: _unknownId,
                runs: InMemoryLibraryStore.Runs(runs: Run(text: new string(c: 'a', count: 2001))));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs TooLong 2000"]);
    }

    /// <summary>A deleted role takes no bullet.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddBullet_UnderADeletedRole_AnswersNotFound()
    {
        await AddJobAsync(company: Company);
        Guid jobId = IdOf(item: (await JobsAsync())[0]);
        Guid roleId = await AddRoleAsync(jobId: jobId, title: "Lead");
        InMemoryLibraryStore.ShouldEnd(
                answer: await DeleteAsync(port: "IRoleService", id: roleId, version: 1),
                outcome: "Done");

        JsonElement answer = await AddBulletAsync(
                roleId: roleId,
                runs: InMemoryLibraryStore.Runs(runs: Run(text: "Led")));

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
    }

    /// <summary>An edit of a bullet stores the other text, and the same text again stores nothing.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditBullet_AnotherText_RaisesTheVersionOnce()
    {
        Guid id = await AddFirstBulletAsync();

        JsonElement other = await EditBulletAsync(id: id, version: 1, text: "Built");
        JsonElement same = await EditBulletAsync(id: id, version: 2, text: " Built ");
        JsonElement late = await EditBulletAsync(id: id, version: 1, text: "Broke");

        _store.LastAction.ShouldBe(expected: ChangeAction.BulletEdited);
        TextOf(bullet: InMemoryLibraryStore.DoneItemOf(answer: other)).ShouldBe(expected: "Built");
        VersionOf(item: InMemoryLibraryStore.DoneItemOf(answer: other)).ShouldBe(expected: 2);
        VersionOf(item: InMemoryLibraryStore.DoneItemOf(answer: same)).ShouldBe(expected: 2);
        InMemoryLibraryStore.ShouldEnd(answer: late, outcome: "ItemChanged");
    }

    /// <summary>A wrong text is refused before the id is looked up.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditBullet_WrongTextAndUnknownId_AnswersTheFieldErrors()
    {
        JsonElement answer = await EditBulletAsync(id: _unknownId, version: 1, text: " ");

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["runs Required"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A deletion of a bullet takes that bullet alone.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task DeleteBullet_VersionTheUserSaw_TakesTheBulletAlone()
    {
        Guid roleId = await AddJobAsync(company: Company);
        Guid[] ids = [await AddBulletAsync(roleId: roleId), await AddBulletAsync(roleId: roleId)];

        JsonElement answer = await DeleteAsync(port: "IBulletService", id: ids[0], version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: ChangeAction.BulletDeleted);
        (await ListAsync(kind: Bullets)).ShouldBe(expected: [ids[1]]);
    }

    /// <summary>A role is added at the end of the roles of its job.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddRole_UnderAJob_AnswersTheRoleAndTheJobHoldsItLast()
    {
        Guid first = await AddJobAsync(company: Company);
        Guid jobId = IdOf(item: (await JobsAsync())[0]);

        JsonElement role = InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: "IRoleService.AddAsync",
                arguments: [_accountId, jobId, RoleOf(title: " Lead ", end: null)]));

        _store.LastAction.ShouldBe(expected: ChangeAction.RoleAdded);
        role.GetProperty(propertyName: "Title").GetString().ShouldBe(expected: "Lead");
        role.GetProperty(propertyName: "Start").GetString().ShouldBe(expected: "2020-05");
        role.GetProperty(propertyName: "End").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        role.GetProperty(propertyName: "Bullets").GetArrayLength().ShouldBe(expected: 0);
        VersionOf(item: role).ShouldBe(expected: 1);
        (await ListAsync(kind: Roles)).ShouldBe(expected: [first, IdOf(item: role)]);
    }

    /// <summary>A role needs a job, and the id of a role is none.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddRole_UnderAnUnknownJob_AnswersNotFound()
    {
        Guid roleId = await AddJobAsync(company: Company);
        foreach (Guid jobId in (Guid[])[_unknownId, roleId])
        {
            JsonElement answer = await AskAsync(
                    useCase: "IRoleService.AddAsync",
                    arguments: [_accountId, jobId, RoleOf(title: "Lead", end: null)]);

            InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        }
    }

    /// <summary>The wrong values of a role are named as they stand in the request, without a parent.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddRole_WrongValuesAndUnknownJob_AnswersTheFieldErrors()
    {
        JsonElement answer = await AskAsync(
                useCase: "IRoleService.AddAsync",
                arguments: [_accountId, _unknownId, RoleOf(title: null, end: "May 2021")]);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["title Required", "end Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>The values a role already has are a success that raises no version and keeps its bullets.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditRole_TheSameValues_KeepsTheVersion()
    {
        Guid bulletId = await AddFirstBulletAsync();
        Guid roleId = (await ListAsync(kind: Roles))[0];

        JsonElement role = InMemoryLibraryStore.DoneItemOf(
                answer: await EditRoleAsync(id: roleId, version: 1, title: " Engineer ", end: "2021"));

        VersionOf(item: role).ShouldBe(expected: 1);
        IdOf(item: role.GetProperty(propertyName: "Bullets")[0]).ShouldBe(expected: bulletId);
    }

    /// <summary>Other values of a role raise its version, and the one before is an old one then.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditRole_OtherValues_RaisesTheVersion()
    {
        Guid roleId = await AddJobAsync(company: Company);

        JsonElement first = await EditRoleAsync(id: roleId, version: 1, title: "Lead", end: null);
        JsonElement late = await EditRoleAsync(id: roleId, version: 1, title: "Head", end: null);

        _store.LastAction.ShouldBe(expected: ChangeAction.RoleEdited);
        JsonElement role = InMemoryLibraryStore.DoneItemOf(answer: first);
        role.GetProperty(propertyName: "Title").GetString().ShouldBe(expected: "Lead");
        role.GetProperty(propertyName: "End").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        VersionOf(item: role).ShouldBe(expected: 2);
        InMemoryLibraryStore.ShouldEnd(answer: late, outcome: "ItemChanged");
    }

    /// <summary>An end before the start is a broken rule of the end.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditRole_EndBeforeItsStart_NamesTheEnd()
    {
        JsonElement answer = await EditRoleAsync(id: _unknownId, version: 1, title: "Engineer", end: "2020-04");

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["end Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>The only role of a job stays, also after the other one was deleted.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task DeleteRole_TheLastOne_AnswersLastRole()
    {
        Guid first = await AddJobAsync(company: Company);
        Guid second = await AddRoleAsync(jobId: IdOf(item: (await JobsAsync())[0]), title: "Lead");

        JsonElement done = await DeleteAsync(port: "IRoleService", id: first, version: 1);
        JsonElement last = await DeleteAsync(port: "IRoleService", id: second, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: done, outcome: "Done");
        InMemoryLibraryStore.ShouldEnd(answer: last, outcome: "LastRole");
        _store.LastAction.ShouldBe(expected: ChangeAction.RoleDeleted);
        (await ListAsync(kind: Roles)).ShouldBe(expected: [second]);
    }

    /// <summary>A job is edited by itself: the answer holds its roles as they were.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditJob_OtherValues_KeepsItsRoles()
    {
        Guid roleId = await AddJobAsync(company: Company);
        Guid jobId = IdOf(item: (await JobsAsync())[0]);

        JsonElement job = InMemoryLibraryStore.DoneItemOf(
                answer: await EditJobAsync(id: jobId, version: 1, company: "Sample Ltd"));
        JsonElement late = await EditJobAsync(id: jobId, version: 1, company: "Late Ltd");

        _store.LastAction.ShouldBe(expected: ChangeAction.JobEdited);
        job.GetProperty(propertyName: "Company").GetString().ShouldBe(expected: "Sample Ltd");
        VersionOf(item: job).ShouldBe(expected: 2);
        IdOf(item: job.GetProperty(propertyName: "Roles")[0]).ShouldBe(expected: roleId);
        InMemoryLibraryStore.ShouldEnd(answer: late, outcome: "ItemChanged");
    }

    /// <summary>A wrong value of a job is refused before the id is looked up.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditJob_WrongValueAndUnknownId_AnswersTheFieldErrors()
    {
        JsonElement answer = await EditJobAsync(id: _unknownId, version: 1, company: null);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["company Required"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A job goes with all that is under it, and its only role is no reason to keep it.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task DeleteJob_WithRolesAndBullets_IsDone()
    {
        Guid bulletId = await AddFirstBulletAsync();
        Guid jobId = IdOf(item: (await JobsAsync())[0]);

        JsonElement answer = await DeleteAsync(port: "IJobService", id: jobId, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: ChangeAction.JobDeleted);
        (await JobsAsync()).GetArrayLength().ShouldBe(expected: 0);
        InMemoryLibraryStore.ShouldEnd(
                answer: await EditBulletAsync(id: bulletId, version: 1, text: "Built"),
                outcome: "NotFound");
    }

    /// <summary>
    /// The list of each kind takes the order of its ids. The orders of the other kinds are proved for the contacts by
    /// <see cref="ProfileAndContactUseCaseTests"/>, for the kinds without a list of their own by
    /// <see cref="FlatKindUseCaseTests"/>, and for the skill groups, the custom sections and what stands under them by
    /// <see cref="GroupedKindUseCaseTests"/>.
    /// </summary>
    /// <param name="kind">The kind of the items.</param>
    /// <param name="action">The action the store is told.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(Jobs, ChangeAction.JobsReordered)]
    [InlineData(Roles, ChangeAction.RolesReordered)]
    [InlineData(Bullets, ChangeAction.BulletsReordered)]
    public async Task Reorder_EachKind_MovesTheItems(string kind, ChangeAction action)
    {
        await AddTwoOfEachAsync();
        Guid[] ids = await ListAsync(kind: kind);
        Guid[] order = [ids[1], ids[0]];

        JsonElement answer = await ReorderAsync(kind: kind, parentId: await ParentOfAsync(kind: kind), ids: order);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: action);
        (await ListAsync(kind: kind)).ShouldBe(expected: order);
    }

    /// <summary>The checks of the ids hold for every kind.</summary>
    /// <param name="kind">The kind of the items.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task Reorder_TheSameIdTwice_AnswersAFieldError(string kind)
    {
        JsonElement answer = await ReorderAsync(kind: kind, parentId: _unknownId, ids: [_unknownId, _unknownId]);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["ids Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>The bullets of one role are not found under another one.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderBullets_OfAnotherRole_AnswersNotFound()
    {
        await AddTwoOfEachAsync();
        Guid[] ids = await ListAsync(kind: Bullets);
        Guid otherRoleId = (await ListAsync(kind: Roles))[1];

        JsonElement answer = await ReorderAsync(kind: Bullets, parentId: otherRoleId, ids: [ids[1], ids[0]]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        (await ListAsync(kind: Bullets)).ShouldBe(expected: ids);
    }

    /// <summary>
    /// No name, no contact and no text reaches a log, whether it is stored or refused, when every level is kept. Only
    /// the capture of the test gets every level; the other logs of the host keep their settings.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ChangeLibrary_EveryLevelWritten_LogsNoContent()
    {
        const string FullName = "Zelda Quillfeather";
        const string Address = "zelda.quillfeather@example.test";
        const string Text = "Tamed the wandering backlog";
        const string WrongTitle = "Keeper of\u0001 secrets";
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
        object profile = InMemoryLibraryStore.Dto(name: "ProfileValuesDto", values: [FullName, null]);
        object contact = InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: ["Email", Address, null]);
        object job = InMemoryLibraryStore.Dto(name: "JobValuesDto", values: [Company, null]);
        JsonElement stored = InMemoryLibraryStore.DoneItemOf(answer: await InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: "IJobService.AddAsync",
                arguments: [_accountId, _accountId, job, RoleOf(title: "Engineer", end: null)]));
        (string UseCase, object?[] Arguments)[] calls =
        [
            ("ILibraryService.SaveProfileAsync", [_accountId, _accountId, null, profile]),
            ("IContactService.AddAsync", [_accountId, _accountId, contact]),
            (
                    "IBulletService.AddAsync",
                    [
                        _accountId,
                        IdOf(item: stored.GetProperty(propertyName: "Roles")[0]),
                        InMemoryLibraryStore.Runs(runs: Run(text: Text)),
                    ]),
            ("IRoleService.AddAsync", [_accountId, IdOf(item: stored), RoleOf(title: WrongTitle, end: null)]),
            ("ILibraryService.ReadAsync", [_accountId]),
        ];
        string?[] outcomes = new string?[calls.Length];
        for (int index = 0; index < calls.Length; index++)
        {
            outcomes[index] = (await InMemoryLibraryStore.AskAsync(
                    host: host,
                    useCase: calls[index].UseCase,
                    arguments: calls[index].Arguments)).GetProperty(propertyName: "Outcome").GetString();
        }

        outcomes.ShouldBe(expected: ["Done", "Done", "Done", "Invalid", "Done"]);
        logs.Entries.ShouldContain(elementPredicate: entry => entry.Level < LogLevel.Information);
        EveryLogEntry.ShouldHoldNone(
                entries: logs.Entries,
                secrets:
                [
                    new LoggedSecret(name: "the full name", value: FullName, ignoresCase: true),
                    new LoggedSecret(name: "the address", value: Address, ignoresCase: true),
                    new LoggedSecret(name: "the company", value: Company, ignoresCase: true),
                    new LoggedSecret(name: "the text", value: Text, ignoresCase: true),
                    new LoggedSecret(name: "the refused title", value: WrongTitle, ignoresCase: true),
                ]);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private const string Company = "Brindlewick Example Ltd";
    private const string Jobs = "Jobs";
    private const string Roles = "Roles";
    private const string Bullets = "Bullets";

    private static readonly Guid _accountId = new(g: "0197a000-0000-7000-8000-000000000001");
    private static readonly Guid _unknownId = new(g: "0197a000-0000-7000-8000-000000000003");

    private readonly InMemoryLibraryStore _store = new(accountIds: _accountId);
    private readonly ResumeApiFactory _host;

    private static object Run(string text, bool isBold = false, string? link = null)
    {
        return InMemoryLibraryStore.Dto(name: "TextRunDto", values: [text, isBold, link]);
    }

    private static object RoleOf(string? title, string? end)
    {
        return InMemoryLibraryStore.Dto(name: "RoleValuesDto", values: [title, "2020-05", end, "Madrid"]);
    }

    private static Guid IdOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Id").GetGuid();
    }

    private static int VersionOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Version").GetInt32();
    }

    private static string? TextOf(JsonElement bullet)
    {
        return bullet.GetProperty(propertyName: "Runs")
                .EnumerateArray()
                .ShouldHaveSingleItem()
                .GetProperty(propertyName: "Text")
                .GetString();
    }

    private static Guid[] IdsOf(JsonElement items)
    {
        return [.. items.EnumerateArray().Select(selector: IdOf)];
    }

    /// <summary>Adds a job whose first role is "Engineer", and gives the id of that role.</summary>
    private async Task<Guid> AddJobAsync(string company)
    {
        object job = InMemoryLibraryStore.Dto(name: "JobValuesDto", values: [company, null]);
        JsonElement stored = InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: "IJobService.AddAsync",
                arguments: [_accountId, _accountId, job, RoleOf(title: "Engineer", end: "2021")]));
        return IdOf(item: stored.GetProperty(propertyName: "Roles")[0]);
    }

    private async Task<Guid> AddRoleAsync(Guid jobId, string title)
    {
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(answer: await AskAsync(
                useCase: "IRoleService.AddAsync",
                arguments: [_accountId, jobId, RoleOf(title: title, end: null)])));
    }

    private async Task<Guid> AddBulletAsync(Guid roleId)
    {
        return IdOf(item: InMemoryLibraryStore.DoneItemOf(answer: await AddBulletAsync(
                roleId: roleId,
                runs: InMemoryLibraryStore.Runs(runs: Run(text: "Led")))));
    }

    private Task<JsonElement> AddBulletAsync(Guid roleId, object? runs)
    {
        return AskAsync(useCase: "IBulletService.AddAsync", arguments: [_accountId, roleId, runs]);
    }

    private async Task<Guid> AddFirstBulletAsync()
    {
        return await AddBulletAsync(roleId: await AddJobAsync(company: Company));
    }

    /// <summary>Adds two jobs, a second role to the first job and two bullets to its first role.</summary>
    private async Task AddTwoOfEachAsync()
    {
        Guid roleId = await AddJobAsync(company: Company);
        await AddJobAsync(company: "Sample Ltd");
        await AddRoleAsync(jobId: (await ListAsync(kind: Jobs))[0], title: "Lead");
        await AddBulletAsync(roleId: roleId);
        await AddBulletAsync(roleId: roleId);
    }

    private Task<JsonElement> EditJobAsync(Guid id, int version, string? company)
    {
        object values = InMemoryLibraryStore.Dto(name: "JobValuesDto", values: [company, null]);
        return AskAsync(useCase: "IJobService.EditAsync", arguments: [_accountId, id, version, values]);
    }

    private Task<JsonElement> EditRoleAsync(Guid id, int version, string title, string? end)
    {
        return AskAsync(
                useCase: "IRoleService.EditAsync",
                arguments: [_accountId, id, version, RoleOf(title: title, end: end)]);
    }

    private Task<JsonElement> EditBulletAsync(Guid id, int version, string text)
    {
        return AskAsync(
                useCase: "IBulletService.EditAsync",
                arguments: [_accountId, id, version, InMemoryLibraryStore.Runs(runs: Run(text: text))]);
    }

    private Task<JsonElement> DeleteAsync(string port, Guid id, int version)
    {
        return AskAsync(useCase: $"{port}.DeleteAsync", arguments: [_accountId, id, version]);
    }

    private Task<JsonElement> ReorderAsync(string kind, Guid parentId, Guid[] ids)
    {
        return kind switch
        {
            Jobs => AskAsync(useCase: "IJobService.ReorderAsync", arguments: [_accountId, ids]),
            Roles => AskAsync(useCase: "IRoleService.ReorderAsync", arguments: [_accountId, parentId, ids]),
            _ => AskAsync(useCase: "IBulletService.ReorderAsync", arguments: [_accountId, parentId, ids]),
        };
    }

    /// <summary>Gives the id of what the first list of a kind stands under, which the jobs do not need.</summary>
    private async Task<Guid> ParentOfAsync(string kind)
    {
        return kind is Bullets
                ? (await ListAsync(kind: Roles))[0]
                : (await ListAsync(kind: Jobs))[0];
    }

    private async Task<JsonElement> JobsAsync()
    {
        JsonElement library = InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ILibraryService.ReadAsync", arguments: [_accountId]));
        return library.GetProperty(propertyName: Jobs);
    }

    /// <summary>Gives the ids of a list as it is stored: the jobs, or the first list of another kind.</summary>
    private async Task<Guid[]> ListAsync(string kind)
    {
        JsonElement jobs = await JobsAsync();
        return kind switch
        {
            Jobs => IdsOf(items: jobs),
            Roles => IdsOf(items: jobs[0].GetProperty(propertyName: Roles)),
            _ => IdsOf(items: jobs[0].GetProperty(propertyName: Roles)[0].GetProperty(propertyName: Bullets)),
        };
    }

    private Task<JsonElement> AskAsync(string useCase, object?[] arguments)
    {
        return InMemoryLibraryStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }
}
