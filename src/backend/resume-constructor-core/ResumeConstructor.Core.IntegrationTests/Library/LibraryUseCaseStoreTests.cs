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
    /// the ids differ, so each is replaced by the place where it was first seen. The refused calls name
    /// ids of the other account, whose library is read before the changes and at the end and is the same.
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
        (await CountChangesAsync(host: storedHost, accountId: otherId)).ShouldBe(expected: ChangesOfTheOther);
    }

    /// <summary>
    /// How many calls of a run change the library of the first account: 22 of the profile, the contacts and the jobs
    /// with what stands under them, and two adds, an edit, an order and a deletion of each of the nine other kinds.
    /// </summary>
    private const int ChangesOfTheRun = 22 + (9 * 5);

    /// <summary>
    /// How many calls fill the library of the other account: a contact, and two adds of each of the nine other kinds.
    /// </summary>
    private const int ChangesOfTheOther = 1 + (9 * 2);

    private static readonly Guid _accountId = Guid.NewGuid();
    private static readonly Guid _otherAccountId = Guid.NewGuid();

    /// <summary>The kinds beside the contacts and the jobs, each with the kind it stands under, or nothing.</summary>
    private static readonly (string Kind, string? Parent)[] _sections =
    [
        ("Summary", null),
        ("SkillGroup", null),
        ("Skill", "SkillGroup"),
        ("Education", null),
        ("SpokenLanguage", null),
        ("Project", null),
        ("Certification", null),
        ("CustomSection", null),
        ("CustomItem", "CustomSection"),
    ];

    /// <summary>Calls the use cases in turn and gives what each answered, with its name in front.</summary>
    private static async Task<string[]> RunAsync(ResumeApiFactory host, Guid accountId, Guid otherId)
    {
        var run = new Run(host: host, accountId: accountId);
        var other = new Run(host: host, accountId: otherId);
        await run.ReadAsync();
        await FillAsync(run: run, other: other);
        await FillSectionsAsync(run: run);
        await FillSectionsAsync(run: other);
        string untouched = (await other.ReadAsync()).GetRawText();
        await run.ReadAsync();
        await ChangeAsync(run: run);
        await ChangeSectionsAsync(run: run);
        await run.ReadAsync();
        await RefuseAsync(run: run, otherId: otherId);
        await RefuseSectionsAsync(run: run, other: other);
        await run.ReadAsync();
        await DeleteAsync(run: run);
        await DeleteSectionsAsync(run: run);
        await run.ReadAsync();
        (await other.ReadAsync()).GetRawText().ShouldBe(expected: untouched);
        var gone = new Run(host: host, accountId: Guid.NewGuid());
        await gone.ReadAsync();
        await gone.AskAsync(useCase: "IContactService.ReorderAsync", arguments: [Array.Empty<Guid>()]);
        foreach ((string kind, _) in _sections)
        {
            await gone.AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [gone.AccountId, 1]);
        }

        return [.. run.Answers, .. gone.Answers, .. other.Answers];
    }

    private static async Task FillAsync(Run run, Run other)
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
        run.OtherContactId = await other.AddAsync(
                useCase: "IContactService.AddAsync",
                arguments: [other.AccountId, ContactOf(value: "+00 3")]);
    }

    /// <summary>Adds two items of each kind of the sections; two children stand under the first parent.</summary>
    private static async Task FillSectionsAsync(Run run)
    {
        foreach ((string kind, string? parent) in _sections)
        {
            foreach (string name in (string[])["First one", "Second one"])
            {
                run.Items[key: kind].Add(item: await run.AddAsync(
                        useCase: $"I{kind}Service.AddAsync",
                        arguments: [run.PlaceUnder(parent: parent), ValuesOf(kind: kind, name: name)]));
            }
        }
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

    /// <summary>Edits the first item of each kind, sends the same edit again, and turns the list.</summary>
    private static async Task ChangeSectionsAsync(Run run)
    {
        foreach ((string kind, string? parent) in _sections)
        {
            Guid id = run.Items[key: kind][0];
            object? values = ValuesOf(kind: kind, name: "Edited one");
            await run.AskAsync(useCase: $"I{kind}Service.EditAsync", arguments: [id, 1, values]);
            await run.AskAsync(useCase: $"I{kind}Service.EditAsync", arguments: [id, 2, values]);
            await run.OrderAsync(kind: kind, parent: parent, ids: Turned(ids: run.Items[key: kind]));
        }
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

    /// <summary>
    /// Sends for each kind a missing name, an old version and a part of an order. Then it sends the ids of the other
    /// account: as the place of a new item, as the item of an edit and of a deletion, and in an order.
    /// </summary>
    private static async Task RefuseSectionsAsync(Run run, Run other)
    {
        foreach ((string kind, string? parent) in _sections)
        {
            Guid id = run.Items[key: kind][0];
            Guid otherId = other.Items[key: kind][0];
            object? values = ValuesOf(kind: kind, name: "Late one");
            await run.AskAsync(
                    useCase: $"I{kind}Service.AddAsync",
                    arguments: [run.PlaceUnder(parent: parent), ValuesOf(kind: kind, name: null)]);
            await run.AskAsync(useCase: $"I{kind}Service.EditAsync", arguments: [id, 1, values]);
            await run.AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [id, 1]);
            await run.OrderAsync(kind: kind, parent: parent, ids: [id]);
            await run.AskAsync(
                    useCase: $"I{kind}Service.AddAsync",
                    arguments: [other.PlaceUnder(parent: parent), values]);
            await run.AskAsync(useCase: $"I{kind}Service.AddAsync", arguments: [run.Jobs[0], values]);
            await run.AskAsync(useCase: $"I{kind}Service.EditAsync", arguments: [otherId, 1, values]);
            await run.AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [otherId, 1]);
            await run.OrderAsync(kind: kind, parent: parent, ids: [otherId]);
        }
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

    /// <summary>
    /// Deletes the second item of each kind that holds no list, twice. Then deletes each parent with the child it still
    /// has, which is not found after it.
    /// </summary>
    private static async Task DeleteSectionsAsync(Run run)
    {
        string?[] parents = [.. _sections.Select(selector: section => section.Parent)];
        foreach ((string kind, _) in _sections.Where(predicate: section => !parents.Contains(value: section.Kind)))
        {
            Guid id = run.Items[key: kind][1];
            await run.AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [id, 1]);
            await run.AskAsync(useCase: $"I{kind}Service.DeleteAsync", arguments: [id, 1]);
        }

        foreach ((string kind, string? parent) in _sections)
        {
            if (parent is not null)
            {
                await run.AskAsync(
                        useCase: $"I{parent}Service.DeleteAsync",
                        arguments: [run.PlaceUnder(parent: parent), 2]);
                await run.AskAsync(
                        useCase: $"I{kind}Service.EditAsync",
                        arguments: [run.Items[key: kind][0], 2, ValuesOf(kind: kind, name: "Gone")]);
            }
        }
    }

    /// <summary>Gives what an add and an edit of a kind of the sections take, with a value at every path.</summary>
    private static object? ValuesOf(string kind, string? name)
    {
        object? runs = name is null ? null : RunsOf(text: name);
        object?[]? values = kind switch
        {
            "Summary" => [runs, "For a workshop"],
            "Education" => [name, "Example College", "Toledo", "2011-09", "2014", runs],
            "SpokenLanguage" => [name, "B2"],
            "Project" => [name, "https://example.test/shed", "2022-04", "2022", runs],
            "Certification" => [name, "Example Guild", "2020-05", "2025", "https://example.test/proof"],
            "CustomItem" => [name, "Example Neighbourhood", "2018", "2019-11", runs],
            _ => null,
        };
        return values is null ? name : InMemoryLibraryStore.Dto(name: $"{kind}ValuesDto", values: values);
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

        /// <summary>Gets the ids of the items of each kind of the sections, as they were added.</summary>
        internal Dictionary<string, List<Guid>> Items { get; } = _sections.ToDictionary(
                keySelector: section => section.Kind,
                elementSelector: _ => new List<Guid>(),
                comparer: StringComparer.Ordinal);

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

        /// <summary>Gives the place of an item: the first parent of its kind, or the library.</summary>
        internal Guid PlaceUnder(string? parent)
        {
            return parent is null ? AccountId : Items[key: parent][0];
        }

        internal Task<JsonElement> OrderAsync(string kind, string? parent, Guid[] ids)
        {
            return AskAsync(
                    useCase: $"I{kind}Service.ReorderAsync",
                    arguments: parent is null ? [ids] : [PlaceUnder(parent: parent), ids]);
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
