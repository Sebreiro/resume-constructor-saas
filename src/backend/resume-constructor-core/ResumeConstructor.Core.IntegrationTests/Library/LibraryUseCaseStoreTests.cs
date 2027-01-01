using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// The proof that the use cases of the library behave the same on the store of the product as on the store in memory,
/// on which the other tests of the use cases run.
/// </summary>
public sealed partial class LibraryUseCaseStoreTests
{
    /// <summary>
    /// The same calls of every use case, done and refused ones, get the same answers from both stores, one by one. Only
    /// the ids differ, so each is replaced by the place where it was first seen.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EveryUseCase_OnTheStoredLibrary_AnswersAsInMemory()
    {
        var memory = new InMemoryLibraryStore(accountIds: [_accountId, _otherAccountId]);
        await using ResumeApiFactory memoryHost = memory.CreateHost();
        var unused = new InMemoryLibraryStore();
        await using ResumeApiFactory storedHost = unused.CreateHost(testServices: services =>
                services.AddSingleton<ILibraryStore, LibraryStore>());
        Guid accountId = await TestAccounts.AddStoredAsync(factory: storedHost, email: "ada.lovelace@example.test");
        Guid otherId = await TestAccounts.AddStoredAsync(factory: storedHost, email: "grace.hopper@example.test");

        string[] expected = await RunAsync(host: memoryHost, accountId: _accountId, otherId: _otherAccountId);
        string[] answers = await RunAsync(host: storedHost, accountId: accountId, otherId: otherId);

        answers.ShouldBe(expected: expected);
        unused.Calls.ShouldBe(expected: 0);
        OutcomesOf(answers: answers).ShouldBe(
                expected:
                [
                    "AccountGone",
                    "Done",
                    "Invalid",
                    "ItemChanged",
                    "LastRole",
                    "NotFound",
                    "OrderChanged",
                ],
                ignoreOrder: true);
        (await CountChangesAsync(host: storedHost, accountId: accountId)).ShouldBe(expected: ChangesOfTheRun);
        (await CountChangesAsync(host: storedHost, accountId: otherId)).ShouldBe(expected: 1);
    }

    /// <summary>How many calls of a run change the library of the first account.</summary>
    private const int ChangesOfTheRun = 22;

    private static readonly Guid _accountId = Guid.NewGuid();
    private static readonly Guid _otherAccountId = Guid.NewGuid();

    /// <summary>Calls the use cases in turn and gives what each answered, with its name in front.</summary>
    private static async Task<string[]> RunAsync(ResumeApiFactory host, Guid accountId, Guid otherId)
    {
        var run = new Run(host: host, accountId: accountId);
        await run.ReadAsync();
        await FillAsync(run: run, otherId: otherId);
        await run.ReadAsync();
        await ChangeAsync(run: run);
        await run.ReadAsync();
        await RefuseAsync(run: run, otherId: otherId);
        await run.ReadAsync();
        await DeleteAsync(run: run);
        await run.ReadAsync();
        var gone = new Run(host: host, accountId: Guid.NewGuid());
        await gone.ReadAsync();
        await gone.AskAsync(useCase: "IContactService.ReorderAsync", arguments: [Array.Empty<Guid>()]);
        return [.. run.Answers, .. gone.Answers];
    }

    private static async Task FillAsync(Run run, Guid otherId)
    {
        await run.AskAsync(
                useCase: "ILibraryService.SaveProfileAsync",
                arguments: [run.AccountId, null, ProfileOf(name: "  Ada   Example ")]);
        run.Contacts.Add(item: await run.AddAsync(
                useCase: "IContactService.AddAsync",
                arguments: [run.AccountId, ContactOf(value: "+00 1")]));
        run.Contacts.Add(item: await run.AddAsync(
                useCase: "IContactService.AddAsync",
                arguments: [run.AccountId, ContactOf(value: "+00 2")]));
        foreach (string company in (string[])["First Ltd", "Second Ltd"])
        {
            run.Jobs.Add(item: await run.AddAsync(
                    useCase: "IJobService.AddAsync",
                    arguments: [run.AccountId, JobOf(company: company), RoleOf(title: "Engineer")]));
        }

        run.Roles.Add(item: await run.AddAsync(
                useCase: "IRoleService.AddAsync",
                arguments: [run.Jobs[0], RoleOf(title: "Lead")]));
        run.Roles.Add(item: await run.AddAsync(
                useCase: "IRoleService.AddAsync",
                arguments: [run.Jobs[0], RoleOf(title: "Head")]));
        run.Bullets.Add(item: await run.AddAsync(
                useCase: "IBulletService.AddAsync",
                arguments: [run.Roles[0], RunsOf(text: "Built \"it\"")]));
        run.Bullets.Add(item: await run.AddAsync(
                useCase: "IBulletService.AddAsync",
                arguments: [run.Roles[0], RunsOf(text: "<b>José</b> & co")]));
        var other = new Run(host: run.Host, accountId: otherId);
        run.OtherContactId = await other.AddAsync(
                useCase: "IContactService.AddAsync",
                arguments: [otherId, ContactOf(value: "+00 3")]);
    }

    private static async Task ChangeAsync(Run run)
    {
        await run.AskAsync(
                useCase: "ILibraryService.SaveProfileAsync",
                arguments: [run.AccountId, 1, ProfileOf(name: "Ada Other")]);
        await run.AskAsync(
                useCase: "IContactService.EditAsync",
                arguments: [run.Contacts[0], 1, ContactOf(value: "+00 11")]);
        await run.AskAsync(useCase: "IJobService.EditAsync", arguments: [run.Jobs[0], 1, JobOf(company: "Edited Ltd")]);
        await run.AskAsync(useCase: "IRoleService.EditAsync", arguments: [run.Roles[0], 1, RoleOf(title: "Edited")]);
        await run.AskAsync(useCase: "IBulletService.EditAsync", arguments: [run.Bullets[0], 1, RunsOf(text: "Edited")]);
        await run.AskAsync(useCase: "IBulletService.EditAsync", arguments: [run.Bullets[0], 2, RunsOf(text: "Edited")]);
        await run.AskAsync(useCase: "IContactService.ReorderAsync", arguments: [Turned(ids: run.Contacts)]);
        await run.AskAsync(useCase: "IJobService.ReorderAsync", arguments: [Turned(ids: run.Jobs)]);
        await run.AskAsync(useCase: "IJobService.ReorderAsync", arguments: [Turned(ids: run.Jobs)]);
        await run.AskAsync(useCase: "IBulletService.ReorderAsync", arguments: [run.Roles[0], Turned(ids: run.Bullets)]);
    }

    private static async Task RefuseAsync(Run run, Guid otherId)
    {
        await run.AskAsync(
                useCase: "IJobService.AddAsync",
                arguments: [run.AccountId, JobOf(company: null), RoleOf(title: " ")]);
        await run.AskAsync(useCase: "IContactService.AddAsync", arguments: [otherId, ContactOf(value: "+00 4")]);
        await run.AskAsync(
                useCase: "IContactService.EditAsync",
                arguments: [run.OtherContactId, 1, ContactOf(value: "+00 5")]);
        await run.AskAsync(useCase: "IContactService.DeleteAsync", arguments: [run.OtherContactId, 1]);
        await run.AskAsync(
                useCase: "IContactService.EditAsync",
                arguments: [run.Jobs[0], 2, ContactOf(value: "+00 6")]);
        await run.AskAsync(
                useCase: "ILibraryService.SaveProfileAsync",
                arguments: [run.AccountId, 1, ProfileOf(name: "Ada Late")]);
        await run.AskAsync(useCase: "IJobService.EditAsync", arguments: [run.Jobs[0], 1, JobOf(company: "Late Ltd")]);
        await run.AskAsync(useCase: "IBulletService.DeleteAsync", arguments: [run.Bullets[0], 1]);
        await run.AskAsync(useCase: "IContactService.ReorderAsync", arguments: [new[] { run.Contacts[0] }]);
        await run.AskAsync(useCase: "IRoleService.ReorderAsync", arguments: [run.Jobs[1], run.Roles.ToArray()]);
    }

    private static async Task DeleteAsync(Run run)
    {
        await run.AskAsync(useCase: "IBulletService.DeleteAsync", arguments: [run.Bullets[1], 1]);
        await run.AskAsync(useCase: "IRoleService.DeleteAsync", arguments: [run.Roles[0], 2]);
        await run.AskAsync(useCase: "IBulletService.EditAsync", arguments: [run.Bullets[0], 2, RunsOf(text: "Gone")]);
        await run.AskAsync(useCase: "IRoleService.DeleteAsync", arguments: [run.Roles[1], 1]);
        JsonElement jobs = (await run.ReadAsync()).GetProperty(propertyName: "Jobs");
        Guid lastRoleId = jobs[0].GetProperty(propertyName: "Roles")[0].GetProperty(propertyName: "Id").GetGuid();
        await run.AskAsync(useCase: "IRoleService.DeleteAsync", arguments: [lastRoleId, 1]);
        await run.AskAsync(useCase: "IJobService.DeleteAsync", arguments: [run.Jobs[0], 2]);
        await run.AskAsync(useCase: "IContactService.DeleteAsync", arguments: [run.Contacts[1], 1]);
    }

    private static object ProfileOf(string name)
    {
        return InMemoryLibraryStore.Dto(name: "ProfileValuesDto", values: [name, "Madrid"]);
    }

    private static object ContactOf(string value)
    {
        return InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: ["Phone", value, null]);
    }

    private static object JobOf(string? company)
    {
        return InMemoryLibraryStore.Dto(name: "JobValuesDto", values: [company, "Makes examples"]);
    }

    private static object RoleOf(string title)
    {
        return InMemoryLibraryStore.Dto(name: "RoleValuesDto", values: [title, "2020-01", "2021", null]);
    }

    private static object RunsOf(string text)
    {
        return InMemoryLibraryStore.Runs(runs:
        [
            InMemoryLibraryStore.Dto(name: "TextRunDto", values: [text, false, null]),
            InMemoryLibraryStore.Dto(name: "TextRunDto", values: [" here", true, "https://example.test/it"]),
        ]);
    }

    private static Guid[] Turned(IEnumerable<Guid> ids)
    {
        return [.. ids.Reverse()];
    }

    private static string[] OutcomesOf(string[] answers)
    {
        return
        [
            .. answers.Select(selector: answer => OutcomePattern().Match(input: answer).Groups["name"].Value)
                    .Distinct(comparer: StringComparer.Ordinal),
        ];
    }

    private static async Task<int> CountChangesAsync(ResumeApiFactory host, Guid accountId)
    {
        await using ResumeDbContext context = await host.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<ChangeSet>().CountAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    [GeneratedRegex(
            pattern: "\"Outcome\":\"(?<name>[A-Za-z]+)\"",
            options: RegexOptions.ExplicitCapture,
            matchTimeoutMilliseconds: 5000)]
    private static partial Regex OutcomePattern();

    [GeneratedRegex(
            pattern: "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}",
            options: RegexOptions.ExplicitCapture,
            matchTimeoutMilliseconds: 5000)]
    private static partial Regex IdPattern();

    /// <summary>The calls of one account, the ids they made and what they answered.</summary>
    private sealed class Run
    {
        internal Run(ResumeApiFactory host, Guid accountId)
        {
            Host = host;
            AccountId = accountId;
        }

        internal ResumeApiFactory Host { get; }

        internal Guid AccountId { get; }

        internal List<Guid> Contacts { get; } = [];

        internal List<Guid> Jobs { get; } = [];

        internal List<Guid> Roles { get; } = [];

        internal List<Guid> Bullets { get; } = [];

        internal List<string> Answers { get; } = [];

        internal Guid OtherContactId { get; set; }

        /// <summary>Calls a use case for the account and keeps its answer.</summary>
        internal async Task<JsonElement> AskAsync(string useCase, params object?[] arguments)
        {
            JsonElement answer = await InMemoryLibraryStore.AskAsync(
                    host: Host,
                    useCase: useCase,
                    arguments: [AccountId, .. arguments]);
            string text = IdPattern().Replace(input: answer.GetRawText(), evaluator: PlaceOf);
            Answers.Add(item: $"{Answers.Count} {useCase} {text}");
            return answer;
        }

        internal async Task<JsonElement> ReadAsync()
        {
            JsonElement answer = await AskAsync(useCase: "ILibraryService.ReadAsync");
            return answer.GetProperty(propertyName: "Item");
        }

        /// <summary>Calls a use case that adds an item, and gives its id.</summary>
        internal async Task<Guid> AddAsync(string useCase, params object?[] arguments)
        {
            JsonElement answer = await AskAsync(useCase: useCase, arguments: arguments);
            return InMemoryLibraryStore.DoneItemOf(answer: answer).GetProperty(propertyName: "Id").GetGuid();
        }

        private readonly List<string> _seenIds = [];

        private string PlaceOf(Match id)
        {
            if (!_seenIds.Contains(value: id.Value, comparer: StringComparer.Ordinal))
            {
                _seenIds.Add(item: id.Value);
            }

            return "id" + _seenIds.IndexOf(item: id.Value).ToString(provider: CultureInfo.InvariantCulture);
        }
    }
}
