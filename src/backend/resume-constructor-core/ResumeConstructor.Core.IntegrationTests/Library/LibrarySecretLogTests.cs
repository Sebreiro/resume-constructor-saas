using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs that nothing a user wrote into a library reaches a log, on a host that writes every level of every category.
/// A flow calls every route that changes the library, with refused requests and a stored one. Every text of every body,
/// and every text of the library as it is read, is then looked for in every entry. Two things are not looked for: a
/// type of a contact and a level of a language that the contract names, which are words of the contract, and the dates
/// of an item, whose few digits stand in ids and times by chance, as the two signs of a level do. A new kind of item
/// gets its steps in the flow; without them a test fails.
/// </summary>
public sealed class LibrarySecretLogTests
{
    /// <summary>
    /// Every changing route, called with values that are refused and with values that are stored, leaves no text of a
    /// library in any entry of any level, and no entry at <c>Error</c>. The line of a request names an item by its id.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LibraryFlow_EveryLevel_LogsNoContent()
    {
        using var logs = new EveryLogEntry();
        await using var shared = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        await using WebApplicationFactory<Program> factory = WritingEveryLevel(shared: shared);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Step[] steps = StepsOf(filled: filled);
        ShouldCoverEveryChangingRoute(factory: factory, steps: steps);
        JsonObject before = (await LibraryCalls.GetLibraryAsync(client: client)).Body;

        foreach (Step step in steps)
        {
            foreach (Call refused in step.Refused)
            {
                LibraryAnswer no = await SendAsync(client: client, step: step, call: refused);
                ((int)no.StatusCode).ShouldBeInRange(from: 400, to: 499, customMessage: step.Route);
                no.StatusCode.ShouldNotBe(expected: HttpStatusCode.Unauthorized, customMessage: step.Route);
            }

            LibraryAnswer yes = await SendAsync(client: client, step: step, call: step.Stored);
            ((int)yes.StatusCode).ShouldBeInRange(from: 200, to: 204, customMessage: step.Route + yes.Text);
        }

        JsonObject after = (await LibraryCalls.GetLibraryAsync(client: client)).Body;
        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldHoldTheFlow(entries: entries, steps: steps);
        EveryLogEntry.ShouldHoldNone(entries: entries, secrets: SecretsOf(steps: steps, libraries: [before, after]));
        ErrorsIn(entries: entries).ShouldBeEmpty();
    }

    /// <summary>
    /// A save that fails for good answers 500 with a trace id and without a text of the library, for every changing
    /// route. The exception reaches the log of the exception handler with that trace id, as the only entry at
    /// <c>Error</c> of the request, and no entry of any level holds a text of the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LibraryFlow_SaveFails_LogsNoContent()
    {
        using var logs = new EveryLogEntry();
        var failingLog = new FailingLogInterceptor();
        await using var shared = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            failingLog.AddTo(services: services);
        });
        await using WebApplicationFactory<Program> factory = WritingEveryLevel(shared: shared);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Step[] steps = StepsOf(filled: filled);
        ShouldCoverEveryChangingRoute(factory: factory, steps: steps);
        JsonObject library = (await LibraryCalls.GetLibraryAsync(client: client)).Body;
        LoggedSecret[] secrets = SecretsOf(steps: steps, libraries: [library]);
        failingLog.IsFailing = true;

        foreach (Step step in steps)
        {
            int seen = logs.Entries.Count;
            LibraryAnswer answer = await SendAsync(client: client, step: step, call: step.Stored);

            answer.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError, customMessage: step.Route);
            string traceId = TraceOf(answer: answer);
            secrets.Where(predicate: secret => answer.Text.Contains(
                    value: secret.Value,
                    comparisonType: secret.Comparison))
                    .ShouldBeEmpty(customMessage: step.Route);
            LoggedEntry error = logs.Entries.Skip(count: seen)
                    .Where(predicate: entry => entry.Level >= LogLevel.Error)
                    .ShouldHaveSingleItem(customMessage: step.Route);
            error.Category.ShouldBe(expected: ExceptionHandlerCategory);
            error.Text.ShouldContain(expected: traceId, caseSensitivity: Case.Sensitive);
            error.Text.ShouldContain(expected: FailureMessage, caseSensitivity: Case.Sensitive);
        }

        failingLog.Failures.ShouldBe(expected: steps.Length);
        EveryLogEntry.ShouldHoldNone(entries: logs.Entries, secrets: secrets);
    }

    /// <summary>
    /// A save that another one beat and that is then stored is no error of the service: the lines that the database
    /// library writes for it are at <c>Debug</c>, and the line of the product is the one that says what happened.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LibraryFlow_SaveIsBeatenAndThenStored_LogsNoEntryAtErrorOrAbove()
    {
        using var logs = new EveryLogEntry();
        var seam = new WriteSeam();
        await using var shared = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            seam.AddTo(services: services);
        });
        await using WebApplicationFactory<Program> factory = WritingEveryLevel(shared: shared);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        seam.BeforeWrite = async () =>
        {
            seam.BeforeWrite = null;
            await LibraryFiller.AddJobAsync(factory: factory, accountId: filled.LibraryId, company: "Wombat Ltd");
        };

        LibraryAnswer answer = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryJobs, id: filled.JobIds[0]),
                body: LibraryCalls.EditJobBody(version: 1, company: "Quokka Ltd"));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ErrorsIn(entries: entries).ShouldBeEmpty();
        foreach (EventId lowered in (EventId[])[CoreEventId.SaveChangesFailed, RelationalEventId.CommandError])
        {
            entries.Where(predicate: entry => entry.EventId == lowered.Id)
                    .ShouldHaveSingleItem(customMessage: lowered.Name)
                    .Level.ShouldBe(expected: LogLevel.Debug);
        }

        entries.Count(predicate: entry => entry.Text.StartsWith(
                value: LibraryStoreCategory,
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
        EveryLogEntry.ShouldHoldNone(
                entries: entries,
                secrets:
                [
                    new LoggedSecret(name: "the company of the other save", value: "Wombat Ltd"),
                    new LoggedSecret(name: "the company of the beaten save", value: "Quokka Ltd"),
                ]);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string EveryLevel = "Trace";
    private const char Bell = '\u0007';
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string ExceptionHandlerCategory =
            "Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware";

    private const string FailureMessage = "The test lets the write of the change log fail.";
    private const string LibraryStoreCategory = "ResumeConstructor.Core.DAL.Library.LibraryStore";

    private static readonly string[] _levelSettings =
    [
        "Logging:LogLevel:Default",
        "Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics",
        "Logging:LogLevel:Microsoft.AspNetCore.Routing",
    ];

    /// <summary>The members of a body whose text is not looked for, for the reason the class names.</summary>
    private static readonly string[] _openMembers = ["start", "end", "issued", "expires"];

    /// <summary>The types of a contact that the contract names.</summary>
    private static readonly string[] _contactTypes = Enum.GetNames<ContactType>();

    /// <summary>The levels of a spoken language that the contract names.</summary>
    private static readonly string[] _languageLevels = Enum.GetNames<LanguageLevel>();

    private static Task<LibraryFiller.Filled> SignInAsync(WebApplicationFactory<Program> factory, HttpClient client)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
    }

    /// <summary>Derives a host that holds no entry back before it reaches a logger.</summary>
    private static WebApplicationFactory<Program> WritingEveryLevel(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (string setting in _levelSettings)
            {
                builder.UseSetting(key: setting, value: EveryLevel);
            }
        });
    }

    private static Task<LibraryAnswer> SendAsync(HttpClient client, Step step, Call call)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: step.Method,
                address: call.Address,
                body: call.Body?.DeepClone().AsObject());
    }

    private static void ShouldCoverEveryChangingRoute(WebApplicationFactory<Program> factory, Step[] steps)
    {
        IEnumerable<string> changing = MappedRoutes.ReadAll(factory: factory)
                .Where(predicate: route => route.ChangesSomething && route.IsUnder(address: ApiRoutes.Library))
                .Select(selector: route => route.ToString());
        steps.Select(selector: step => step.Route).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: changing.Order(comparer: StringComparer.Ordinal),
                customMessage: "Every route that changes the library has its steps in this flow.");
        steps.ShouldAllBe(elementPredicate: step => step.Refused.Count > 0);
    }

    /// <summary>
    /// The capture saw the flow and every level: it holds the line of every request with its address, and an entry
    /// below <c>Information</c>.
    /// </summary>
    private static void ShouldHoldTheFlow(IReadOnlyList<LoggedEntry> entries, Step[] steps)
    {
        foreach (Step step in steps)
        {
            string path = step.Stored.Address.Split(separator: '?')[0];
            entries.Any(predicate: entry => string.Equals(
                    a: entry.Category,
                    b: RequestLogCategory,
                    comparisonType: StringComparison.Ordinal)
                    && entry.Text.Contains(value: path, comparisonType: StringComparison.Ordinal))
                    .ShouldBeTrue(customMessage: step.Route);
        }

        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
    }

    /// <summary>
    /// Gives the trace of a problem answer. Its trace id is <c>version-trace-span-flags</c>, and a log writes the parts
    /// one by one.
    /// </summary>
    private static string TraceOf(LibraryAnswer answer)
    {
        string trace = answer.Body["traceId"].ShouldNotBeNull().GetValue<string>().Split(separator: '-')[1];
        trace.Length.ShouldBe(expected: 32);
        return trace;
    }

    private static string[] ErrorsIn(IReadOnlyList<LoggedEntry> entries)
    {
        return
        [
            .. entries.Where(predicate: entry => entry.Level >= LogLevel.Error)
                    .Select(selector: entry => entry.Describe()),
        ];
    }

    /// <summary>Collects every text of every body of the flow and of the libraries that were read.</summary>
    private static LoggedSecret[] SecretsOf(Step[] steps, JsonObject[] libraries)
    {
        IEnumerable<JsonNode?> bodies = steps.SelectMany(selector: step => step.Refused.Append(element: step.Stored))
                .Select(selector: call => (JsonNode?)call.Body);
        LoggedSecret[] secrets =
        [
            .. bodies.Concat(second: libraries)
                    .SelectMany(selector: body => TextsOf(node: body, member: "body"))
                    .DistinctBy(keySelector: secret => secret.Value, comparer: StringComparer.Ordinal),
        ];
        secrets.Length.ShouldBeGreaterThan(expected: 40);
        return secrets;
    }

    private static bool IsOpen(string member, JsonNode? value)
    {
        string[] words = member switch
        {
            "type" => _contactTypes,
            "level" => _languageLevels,
            _ => [],
        };
        return _openMembers.Contains(value: member, comparer: StringComparer.Ordinal)
                || words.Contains(value: value?.ToString(), comparer: StringComparer.Ordinal);
    }

    private static IEnumerable<LoggedSecret> TextsOf(JsonNode? node, string member)
    {
        return node switch
        {
            JsonObject body => body.Where(predicate: pair => !IsOpen(member: pair.Key, value: pair.Value))
                    .SelectMany(selector: pair => TextsOf(node: pair.Value, member: pair.Key)),
            JsonArray list => list.SelectMany(selector: element => TextsOf(node: element, member: member)),
            JsonValue value when value.GetValueKind() is JsonValueKind.String => SecretOf(
                    member: member,
                    text: value.ToString()),
            _ => [],
        };
    }

    /// <summary>
    /// Names a text by its member. An id and a run of one blank are no text that could be found. A control character at
    /// the end is left out, because a log could leave it out too.
    /// </summary>
    private static LoggedSecret[] SecretOf(string member, string text)
    {
        return Guid.TryParse(input: text, result: out _) || string.IsNullOrWhiteSpace(value: text)
                ? []
                : [new LoggedSecret(name: $"a value of {member}", value: text.TrimEnd(trimChar: Bell).Trim())];
    }

    /// <summary>
    /// Makes the whole flow. Every stored call names the version 1 and another item than the calls before it, so the
    /// flow runs in the same way on a host that stores nothing. The orders come first: they name every item of a list.
    /// </summary>
    private static Step[] StepsOf(LibraryFiller.Filled filled)
    {
        return
        [
            .. OrderSteps(filled: filled),
            .. ProfileSteps(filled: filled),
            .. ContactSteps(filled: filled),
            .. JobSteps(filled: filled),
            .. RoleSteps(filled: filled),
            .. BulletSteps(filled: filled),
            .. SummarySteps(filled: filled),
            .. EducationSteps(filled: filled),
            .. ProjectSteps(filled: filled),
            .. CertificationSteps(filled: filled),
            .. SpokenLanguageSteps(filled: filled),
            .. SkillGroupSteps(filled: filled),
            .. SkillSteps(filled: filled),
            .. CustomSectionSteps(filled: filled),
            .. CustomItemSteps(filled: filled),
            .. DeletionSteps(filled: filled),
        ];
    }

    private static IEnumerable<Step> OrderSteps(LibraryFiller.Filled filled)
    {
        (string Pattern, string List, Guid[] Ids)[] lists =
        [
            (ApiRoutes.LibraryContactsOrder, ApiRoutes.LibraryContacts, [.. filled.ContactIds]),
            (ApiRoutes.LibraryJobsOrder, ApiRoutes.LibraryJobs, [.. filled.JobIds]),
            (
                    ApiRoutes.LibraryJobRolesOrder,
                    LibraryCalls.RolesOf(jobId: filled.JobIds[0]),
                    [.. filled.RoleIds.Take(count: 2)]),
            (
                    ApiRoutes.LibraryRoleBulletsOrder,
                    LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]),
                    [.. filled.BulletIds]),
            (ApiRoutes.LibrarySummariesOrder, ApiRoutes.LibrarySummaries, [.. filled.SummaryIds]),
            (ApiRoutes.LibraryEducationOrder, ApiRoutes.LibraryEducation, [.. filled.EducationIds]),
            (ApiRoutes.LibraryProjectsOrder, ApiRoutes.LibraryProjects, [.. filled.ProjectIds]),
            (ApiRoutes.LibraryCertificationsOrder, ApiRoutes.LibraryCertifications, [.. filled.CertificationIds]),
            (
                    ApiRoutes.LibrarySpokenLanguagesOrder,
                    ApiRoutes.LibrarySpokenLanguages,
                    [.. filled.SpokenLanguageIds]),
            (ApiRoutes.LibrarySkillGroupsOrder, ApiRoutes.LibrarySkillGroups, [.. filled.SkillGroupIds]),
            (
                    ApiRoutes.LibrarySkillGroupSkillsOrder,
                    LibraryCalls.SkillsOf(skillGroupId: filled.SkillGroupIds[0]),
                    [.. filled.SkillIds]),
            (ApiRoutes.LibraryCustomSectionsOrder, ApiRoutes.LibraryCustomSections, [.. filled.CustomSectionIds]),
            (
                    ApiRoutes.LibraryCustomSectionItemsOrder,
                    LibraryCalls.CustomItemsOf(customSectionId: filled.CustomSectionIds[0]),
                    [.. filled.CustomItemIds]),
        ];
        return lists.Select(selector: list => Step.At(
                method: HttpMethod.Put,
                pattern: list.Pattern,
                address: $"{list.List}/order",
                stored: LibraryCalls.OrderBody(ids: [.. list.Ids.Reverse()]),
                refused:
                [
                    LibraryCalls.OrderBody(ids: [list.Ids[0], Guid.NewGuid()]),
                    Unbound(text: "Order Bandicoot"),
                ]));
    }

    private static IEnumerable<Step> ProfileSteps(LibraryFiller.Filled filled)
    {
        return
        [
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.LibraryProfile,
                    address: ApiRoutes.LibraryProfile,
                    stored: LibraryCalls.ProfileBody(
                            libraryId: filled.LibraryId,
                            fullName: "Zelda Quokkason",
                            location: "Wombat Falls",
                            version: 1),
                    refused:
                    [
                        LibraryCalls.ProfileBody(
                                libraryId: filled.LibraryId,
                                fullName: "Zelda Numbatson",
                                location: "Numbat Falls",
                                version: 9),
                        LibraryCalls.ProfileBody(
                                libraryId: filled.LibraryId,
                                fullName: $"Zelda Dingoson{Bell}",
                                location: "Dingo Falls",
                                version: 1),
                        Unbound(text: "Profile Bandicoot"),
                    ]),
        ];
    }

    private static IEnumerable<Step> ContactSteps(LibraryFiller.Filled filled)
    {
        return
        [
            Step.At(
                    method: HttpMethod.Post,
                    pattern: ApiRoutes.LibraryContacts,
                    address: ApiRoutes.LibraryContacts,
                    stored: LibraryCalls.AddContactBody(
                            libraryId: filled.LibraryId,
                            type: "Other",
                            value: "https://quokka.example.test/me",
                            label: "Quokka page"),
                    refused:
                    [
                        LibraryCalls.AddContactBody(
                                libraryId: Guid.NewGuid(),
                                type: "Phone",
                                value: "+34 600 987 123"),
                        LibraryCalls.AddContactBody(
                                libraryId: filled.LibraryId,
                                type: "Email",
                                value: "numbat at example.test"),
                        LibraryCalls.AddContactBody(
                                libraryId: filled.LibraryId,
                                type: "Type Potoroo",
                                value: "+34 600 987 124"),
                        Unbound(text: "Contact Bandicoot"),
                    ]),
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.LibraryContact,
                    address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryContacts, id: filled.ContactIds[0]),
                    stored: LibraryCalls.EditContactBody(
                            version: 1,
                            type: "Email",
                            value: "zelda.quokka@example.test"),
                    refused:
                    [
                        LibraryCalls.EditContactBody(
                                version: 9,
                                type: "Email",
                                value: "zelda.numbat@example.test"),
                        LibraryCalls.EditContactBody(version: 1, type: "Website", value: "ftp://dingo.example.test"),
                        LibraryCalls.EditContactBody(version: 1, type: "Type Pademelon", value: "+34 600 987 125"),
                        Unbound(text: "Contact Bilby"),
                    ]),
        ];
    }

    private static IEnumerable<Step> JobSteps(LibraryFiller.Filled filled)
    {
        return
        [
            Step.At(
                    method: HttpMethod.Post,
                    pattern: ApiRoutes.LibraryJobs,
                    address: ApiRoutes.LibraryJobs,
                    stored: LibraryCalls.AddJobBody(
                            libraryId: filled.LibraryId,
                            company: "Quokka Works",
                            role: LibraryCalls.RoleBody(title: "Quokka Keeper", start: "2020", location: "Quokka Bay"),
                            description: "Feeds quokkas"),
                    refused:
                    [
                        LibraryCalls.AddJobBody(
                                libraryId: Guid.NewGuid(),
                                company: "Numbat Works",
                                role: LibraryCalls.RoleBody(title: "Numbat Keeper", start: "2020"),
                                description: "Feeds numbats"),
                        LibraryCalls.AddJobBody(
                                libraryId: filled.LibraryId,
                                company: $"Dingo Works{Bell}",
                                role: LibraryCalls.RoleBody(title: "Dingo Keeper", start: "the spring of 2020"),
                                description: "Feeds dingos"),
                        Unbound(text: "Job Bandicoot"),
                    ]),
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.LibraryJob,
                    address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryJobs, id: filled.JobIds[0]),
                    stored: LibraryCalls.EditJobBody(
                            version: 1,
                            company: "Quokka Mills",
                            description: "Brushes quokkas"),
                    refused:
                    [
                        LibraryCalls.EditJobBody(version: 9, company: "Numbat Mills", description: "Brushes numbats"),
                        LibraryCalls.EditJobBody(version: 1, company: $"Dingo Mills{Bell}"),
                        Unbound(text: "Job Bilby"),
                    ]),
        ];
    }

    private static IEnumerable<Step> RoleSteps(LibraryFiller.Filled filled)
    {
        string added = LibraryCalls.RolesOf(jobId: filled.JobIds[0]);
        return
        [
            new Step(
                    method: HttpMethod.Post,
                    pattern: ApiRoutes.LibraryJobRoles,
                    stored: new Call(
                            address: added,
                            body: LibraryCalls.RoleBody(title: "Quokka Lead", start: "2020", location: "Quokka Hill")),
                    refused:
                    [
                        new Call(
                                address: LibraryCalls.RolesOf(jobId: Guid.NewGuid()),
                                body: LibraryCalls.RoleBody(title: "Numbat Lead", start: "2020")),
                        new Call(
                                address: added,
                                body: LibraryCalls.RoleBody(
                                        title: "Dingo Lead",
                                        start: "2020",
                                        location: $"Dingo Hill{Bell}")),
                        new Call(address: added, body: Unbound(text: "Role Bandicoot")),
                    ]),
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.LibraryRole,
                    address: LibraryCalls.AddressOf(list: LibraryCalls.Roles, id: filled.RoleIds[0]),
                    stored: LibraryCalls.EditRoleBody(
                            version: 1,
                            role: LibraryCalls.RoleBody(title: "Quokka Chief", start: "2020", location: "Quokka Lake")),
                    refused:
                    [
                        LibraryCalls.EditRoleBody(
                                version: 9,
                                role: LibraryCalls.RoleBody(title: "Numbat Chief", start: "2020")),
                        LibraryCalls.EditRoleBody(
                                version: 1,
                                role: LibraryCalls.RoleBody(title: $"Dingo Chief{Bell}", start: "2020")),
                        Unbound(text: "Role Bilby"),
                    ]),
        ];
    }

    private static IEnumerable<Step> BulletSteps(LibraryFiller.Filled filled)
    {
        string added = LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]);
        return
        [
            new Step(
                    method: HttpMethod.Post,
                    pattern: ApiRoutes.LibraryRoleBullets,
                    stored: new Call(
                            address: added,
                            body: LibraryCalls.AddBulletBody(
                                    LibraryCalls.Run(text: "Counted quokkas in ", bold: true),
                                    LibraryCalls.Run(text: "the census", link: "https://census.example.test/quokka"))),
                    refused:
                    [
                        new Call(
                                address: LibraryCalls.BulletsOf(roleId: Guid.NewGuid()),
                                body: LibraryCalls.AddBulletBody(runs: LibraryCalls.Run(text: "Counted numbats"))),
                        new Call(
                                address: added,
                                body: LibraryCalls.AddBulletBody(runs: LibraryCalls.Run(
                                        text: "Counted dingos",
                                        link: "javascript:dingo(1)"))),
                        new Call(address: added, body: Unbound(text: "Bullet Bandicoot")),
                    ]),
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.LibraryBullet,
                    address: LibraryCalls.AddressOf(list: LibraryCalls.Bullets, id: filled.BulletIds[0]),
                    stored: LibraryCalls.EditBulletBody(
                            version: 1,
                            runs: LibraryCalls.Run(text: "Drew quokkas", link: "mailto:quokka@example.test")),
                    refused:
                    [
                        LibraryCalls.EditBulletBody(version: 9, runs: LibraryCalls.Run(text: "Drew numbats")),
                        LibraryCalls.EditBulletBody(version: 1, runs: LibraryCalls.Run(text: $"Drew dingos{Bell}")),
                        Unbound(text: "Bullet Bilby"),
                    ]),
        ];
    }

    private static Step[] SummarySteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibrarySummaries,
                itemPattern: ApiRoutes.LibrarySummary,
                itemId: filled.SummaryIds[0],
                added:
                [
                    LibraryBodies.Summary(
                            label: "For quokka parks",
                            runs: LibraryCalls.Run(
                                    text: "Patient quokka warden",
                                    link: "https://warden.example.test/quokka")),
                    LibraryBodies.Summary(
                            label: "For numbat parks",
                            runs: LibraryCalls.Run(text: "Patient numbat warden")),
                    LibraryBodies.Summary(
                            label: "For dingo parks",
                            runs: LibraryCalls.Run(text: $"Patient dingo warden{Bell}")),
                    LibraryBodies.Summary(
                            label: "For potoroo parks",
                            runs: LibraryCalls.Run(text: "Patient potoroo warden", link: "javascript:potoroo(2)")),
                ],
                edited:
                [
                    LibraryBodies.Summary(
                            label: "For quokka zoos",
                            runs: LibraryCalls.Run(
                                    text: "Cheerful quokka guide",
                                    link: "mailto:guide.quokka@example.test")),
                    LibraryBodies.Summary(
                            label: "For numbat zoos",
                            runs: LibraryCalls.Run(text: "Cheerful numbat guide")),
                    LibraryBodies.Summary(
                            label: "For dingo zoos",
                            runs: LibraryCalls.Run(text: $"Cheerful dingo guide{Bell}")),
                ]);
    }

    private static Step[] EducationSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibraryEducation,
                itemPattern: ApiRoutes.LibraryEducationEntry,
                itemId: filled.EducationIds[0],
                added:
                [
                    EducationOf(words: "Quokka care", textLink: "https://care.example.test/quokka"),
                    EducationOf(words: "Numbat care"),
                    EducationOf(words: "Dingo care", last: $"{Bell}"),
                    EducationOf(words: "Potoroo care", textLink: "javascript:potoroo(3)"),
                ],
                edited:
                [
                    EducationOf(words: "Quokka history", textLink: "https://history.example.test/quokka"),
                    EducationOf(words: "Numbat history"),
                    EducationOf(words: "Dingo history", last: $"{Bell}"),
                ]);
    }

    /// <summary>Makes an education entry with a text in every member, each of them with the given words.</summary>
    private static JsonObject EducationOf(string words, string last = "", string? textLink = null)
    {
        return LibraryBodies.Education(
                qualification: $"{words} diploma",
                institution: $"{words} school{last}",
                location: $"{words} valley",
                start: "2020",
                end: "2021",
                runs: [LibraryCalls.Run(text: $"Wrote of {words}", link: textLink)]);
    }

    private static Step[] ProjectSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibraryProjects,
                itemPattern: ApiRoutes.LibraryProject,
                itemId: filled.ProjectIds[0],
                added:
                [
                    ProjectOf(
                            words: "Quokka fence",
                            link: "https://fence.example.test/quokka",
                            textLink: "https://fence.example.test/posts"),
                    ProjectOf(words: "Numbat fence", link: "https://fence.example.test/numbat"),
                    ProjectOf(words: "Dingo fence", link: "ftp://fence.example.test/dingo"),
                    ProjectOf(
                            words: "Potoroo fence",
                            link: "https://fence.example.test/potoroo",
                            textLink: "javascript:potoroo(4)"),
                ],
                edited:
                [
                    ProjectOf(words: "Quokka bridge", link: "https://bridge.example.test/quokka"),
                    ProjectOf(words: "Numbat bridge", link: "https://bridge.example.test/numbat"),
                    ProjectOf(words: "Dingo bridge", link: "mailto:bridge.dingo@example.test"),
                ]);
    }

    /// <summary>Makes a project with a text in every member, each of them with the given words.</summary>
    private static JsonObject ProjectOf(string words, string link, string? textLink = null)
    {
        return LibraryBodies.Project(
                name: $"{words} plan",
                link: link,
                start: "2020",
                end: "2021",
                runs: [LibraryCalls.Run(text: $"Put up a {words}", link: textLink)]);
    }

    private static Step[] CertificationSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibraryCertifications,
                itemPattern: ApiRoutes.LibraryCertification,
                itemId: filled.CertificationIds[0],
                added:
                [
                    CertificationOf(words: "Quokka handler", link: "https://handler.example.test/quokka"),
                    CertificationOf(words: "Numbat handler", link: "https://handler.example.test/numbat"),
                    CertificationOf(words: "Dingo handler", link: "https://crane.example.test/dingo", last: $"{Bell}"),
                    CertificationOf(words: "Potoroo handler", link: "javascript:potoroo(5)"),
                ],
                edited:
                [
                    CertificationOf(words: "Quokka driver", link: "https://driver.example.test/quokka"),
                    CertificationOf(words: "Numbat driver", link: "https://driver.example.test/numbat"),
                    CertificationOf(words: "Dingo driver", link: "https://driver.example.test/dingo", last: $"{Bell}"),
                ]);
    }

    /// <summary>Makes a certification with a text in every member, each of them with the given words.</summary>
    private static JsonObject CertificationOf(string words, string link, string last = "")
    {
        return LibraryBodies.Certification(
                name: $"{words} licence{last}",
                issuer: $"{words} board",
                issued: "2020",
                expires: "2021",
                link: link);
    }

    private static Step[] SpokenLanguageSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibrarySpokenLanguages,
                itemPattern: ApiRoutes.LibrarySpokenLanguage,
                itemId: filled.SpokenLanguageIds[0],
                added:
                [
                    LibraryBodies.SpokenLanguage(name: "Quokkish", level: "C1"),
                    LibraryBodies.SpokenLanguage(name: "Numbatish", level: "B1"),
                    LibraryBodies.SpokenLanguage(name: $"Dingoish{Bell}", level: "A2"),
                    LibraryBodies.SpokenLanguage(name: "Potorooish", level: "Level Potoroo"),
                ],
                edited:
                [
                    LibraryBodies.SpokenLanguage(name: "Old Quokkish", level: "C2"),
                    LibraryBodies.SpokenLanguage(name: "Old Numbatish", level: "B2"),
                    LibraryBodies.SpokenLanguage(name: $"Old Dingoish{Bell}", level: "A1"),
                    LibraryBodies.SpokenLanguage(name: "Old Potorooish", level: "Level Pademelon"),
                ]);
    }

    private static Step[] SkillGroupSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibrarySkillGroups,
                itemPattern: ApiRoutes.LibrarySkillGroup,
                itemId: filled.SkillGroupIds[0],
                added:
                [
                    LibraryBodies.SkillGroup(name: "Quokka grooming"),
                    LibraryBodies.SkillGroup(name: "Numbat grooming"),
                    LibraryBodies.SkillGroup(name: $"Dingo grooming{Bell}"),
                ],
                edited:
                [
                    LibraryBodies.SkillGroup(name: "Quokka counting"),
                    LibraryBodies.SkillGroup(name: "Numbat counting"),
                    LibraryBodies.SkillGroup(name: $"Dingo counting{Bell}"),
                ]);
    }

    private static Step[] SkillSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAnInnerList(
                parentId: filled.SkillGroupIds[0],
                addressIn: LibraryCalls.SkillsOf,
                listPattern: ApiRoutes.LibrarySkillGroupSkills,
                itemPattern: ApiRoutes.LibrarySkill,
                itemAddress: LibraryCalls.AddressOf(list: LibraryCalls.Skills, id: filled.SkillIds[0]),
                added:
                [
                    LibraryBodies.Skill(name: "Quokka whispering"),
                    LibraryBodies.Skill(name: "Numbat whispering"),
                    LibraryBodies.Skill(name: $"Dingo whispering{Bell}"),
                ],
                edited:
                [
                    LibraryBodies.Skill(name: "Quokka whistling"),
                    LibraryBodies.Skill(name: "Numbat whistling"),
                    LibraryBodies.Skill(name: $"Dingo whistling{Bell}"),
                ]);
    }

    private static Step[] CustomSectionSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAList(
                libraryId: filled.LibraryId,
                listPattern: ApiRoutes.LibraryCustomSections,
                itemPattern: ApiRoutes.LibraryCustomSection,
                itemId: filled.CustomSectionIds[0],
                added:
                [
                    LibraryBodies.CustomSection(title: "Quokka talks"),
                    LibraryBodies.CustomSection(title: "Numbat talks"),
                    LibraryBodies.CustomSection(title: $"Dingo talks{Bell}"),
                ],
                edited:
                [
                    LibraryBodies.CustomSection(title: "Quokka prizes"),
                    LibraryBodies.CustomSection(title: "Numbat prizes"),
                    LibraryBodies.CustomSection(title: $"Dingo prizes{Bell}"),
                ]);
    }

    private static Step[] CustomItemSteps(LibraryFiller.Filled filled)
    {
        return StepsOfAnInnerList(
                parentId: filled.CustomSectionIds[0],
                addressIn: LibraryCalls.CustomItemsOf,
                listPattern: ApiRoutes.LibraryCustomSectionItems,
                itemPattern: ApiRoutes.LibraryCustomItem,
                itemAddress: LibraryCalls.AddressOf(list: LibraryCalls.CustomItems, id: filled.CustomItemIds[0]),
                added:
                [
                    CustomItemOf(words: "Quokka summit", textLink: "https://summit.example.test/quokka"),
                    CustomItemOf(words: "Numbat summit"),
                    CustomItemOf(words: "Dingo summit", last: $"{Bell}"),
                    CustomItemOf(words: "Potoroo summit", textLink: "javascript:potoroo(6)"),
                ],
                edited:
                [
                    CustomItemOf(words: "Quokka medal", textLink: "https://medal.example.test/quokka"),
                    CustomItemOf(words: "Numbat medal"),
                    CustomItemOf(words: "Dingo medal", last: $"{Bell}"),
                ]);
    }

    /// <summary>Makes an item of a custom section with a text in every member, each with the given words.</summary>
    private static JsonObject CustomItemOf(string words, string last = "", string? textLink = null)
    {
        return LibraryBodies.CustomItem(
                title: $"{words} speaker",
                subtitle: $"{words} committee{last}",
                start: "2020",
                end: "2021",
                runs: [LibraryCalls.Run(text: $"Spoke at a {words}", link: textLink)]);
    }

    /// <summary>
    /// Makes the steps that add an item to a list of the library itself and edit its first item. Of each values the
    /// first ones are stored. The second ones are refused for the library of somebody else or for the version, and the
    /// rest for themselves. A body that cannot be read is refused too.
    /// </summary>
    private static Step[] StepsOfAList(
            Guid libraryId,
            string listPattern,
            string itemPattern,
            Guid itemId,
            JsonObject[] added,
            JsonObject[] edited)
    {
        return
        [
            Step.At(
                    method: HttpMethod.Post,
                    pattern: listPattern,
                    address: listPattern,
                    stored: LibraryBodies.Add(libraryId: libraryId, values: added[0]),
                    refused:
                    [
                        LibraryBodies.Add(libraryId: Guid.NewGuid(), values: added[1]),
                        .. added.Skip(count: 2)
                                .Select(selector: values => LibraryBodies.Add(libraryId: libraryId, values: values)),
                        Unbound(text: "Section Bandicoot"),
                    ]),
            EditStep(
                    pattern: itemPattern,
                    address: LibraryCalls.AddressOf(list: listPattern, id: itemId),
                    edited: edited),
        ];
    }

    /// <summary>
    /// Makes the same steps for a list that stands under an item. Its add sends the values alone, so the second ones
    /// are refused for a parent that nobody has.
    /// </summary>
    private static Step[] StepsOfAnInnerList(
            Guid parentId,
            Func<Guid, string> addressIn,
            string listPattern,
            string itemPattern,
            string itemAddress,
            JsonObject[] added,
            JsonObject[] edited)
    {
        string address = addressIn(parentId);
        return
        [
            new Step(
                    method: HttpMethod.Post,
                    pattern: listPattern,
                    stored: new Call(address: address, body: added[0]),
                    refused:
                    [
                        new Call(address: addressIn(Guid.NewGuid()), body: added[1]),
                        .. added.Skip(count: 2).Select(selector: values => new Call(address: address, body: values)),
                        new Call(address: address, body: Unbound(text: "Inner Bandicoot")),
                    ]),
            EditStep(pattern: itemPattern, address: itemAddress, edited: edited),
        ];
    }

    private static Step EditStep(string pattern, string address, JsonObject[] edited)
    {
        return Step.At(
                method: HttpMethod.Put,
                pattern: pattern,
                address: address,
                stored: LibraryBodies.Edit(version: 1, values: edited[0]),
                refused:
                [
                    LibraryBodies.Edit(version: 9, values: edited[1]),
                    .. edited.Skip(count: 2)
                            .Select(selector: values => LibraryBodies.Edit(version: 1, values: values)),
                    Unbound(text: "Section Bilby"),
                ]);
    }

    /// <summary>
    /// Deletes the second item of every list, from the lowest level up. An item under another one is the second of the
    /// first parent, and the parent that is deleted is the second one, so none of them went with another.
    /// </summary>
    private static IEnumerable<Step> DeletionSteps(LibraryFiller.Filled filled)
    {
        (string Pattern, string List, Guid Id)[] items =
        [
            (ApiRoutes.LibraryBullet, LibraryCalls.Bullets, filled.BulletIds[1]),
            (ApiRoutes.LibraryRole, LibraryCalls.Roles, filled.RoleIds[1]),
            (ApiRoutes.LibraryJob, ApiRoutes.LibraryJobs, filled.JobIds[1]),
            (ApiRoutes.LibraryContact, ApiRoutes.LibraryContacts, filled.ContactIds[1]),
            (ApiRoutes.LibrarySummary, ApiRoutes.LibrarySummaries, filled.SummaryIds[1]),
            (ApiRoutes.LibraryEducationEntry, ApiRoutes.LibraryEducation, filled.EducationIds[1]),
            (ApiRoutes.LibraryProject, ApiRoutes.LibraryProjects, filled.ProjectIds[1]),
            (ApiRoutes.LibraryCertification, ApiRoutes.LibraryCertifications, filled.CertificationIds[1]),
            (ApiRoutes.LibrarySpokenLanguage, ApiRoutes.LibrarySpokenLanguages, filled.SpokenLanguageIds[1]),
            (ApiRoutes.LibrarySkill, LibraryCalls.Skills, filled.SkillIds[1]),
            (ApiRoutes.LibrarySkillGroup, ApiRoutes.LibrarySkillGroups, filled.SkillGroupIds[1]),
            (ApiRoutes.LibraryCustomItem, LibraryCalls.CustomItems, filled.CustomItemIds[1]),
            (ApiRoutes.LibraryCustomSection, ApiRoutes.LibraryCustomSections, filled.CustomSectionIds[1]),
        ];
        return items.Select(selector: item => new Step(
                method: HttpMethod.Delete,
                pattern: item.Pattern,
                stored: new Call(
                        address: $"{LibraryCalls.AddressOf(list: item.List, id: item.Id)}?version=1",
                        body: null),
                refused:
                [
                    new Call(
                            address: $"{LibraryCalls.AddressOf(list: item.List, id: item.Id)}?version=9",
                            body: null),
                    new Call(
                            address: $"{LibraryCalls.AddressOf(list: item.List, id: Guid.NewGuid())}?version=1",
                            body: null),
                ]));
    }

    /// <summary>
    /// Makes a body that no changing route can read: each of its members has the text in a wrong place.
    /// </summary>
    private static JsonObject Unbound(string text)
    {
        return new JsonObject
        {
            ["libraryId"] = text,
            ["version"] = text,
            ["ids"] = new JsonArray(items: [JsonValue.Create(value: text)]),
            ["title"] = new JsonArray(items: [JsonValue.Create(value: text)]),
            ["name"] = new JsonArray(items: [JsonValue.Create(value: text)]),
            ["runs"] = text,
        };
    }

    /// <summary>One request of a step.</summary>
    private sealed class Call
    {
        internal Call(string address, JsonObject? body)
        {
            Address = address;
            Body = body;
        }

        internal string Address { get; }

        internal JsonObject? Body { get; }
    }

    /// <summary>What the flow does with one route: the refused calls, and then the one that is stored.</summary>
    private sealed class Step
    {
        internal Step(HttpMethod method, string pattern, Call stored, IReadOnlyList<Call> refused)
        {
            Method = method;
            Route = MappedRoutes.MappedRoute.NameOf(method: method, pattern: pattern);
            Stored = stored;
            Refused = refused;
        }

        internal HttpMethod Method { get; }

        internal string Route { get; }

        internal Call Stored { get; }

        internal IReadOnlyList<Call> Refused { get; }

        /// <summary>Makes a step whose calls all have one address.</summary>
        internal static Step At(
                HttpMethod method,
                string pattern,
                string address,
                JsonObject stored,
                JsonObject[] refused)
        {
            return new Step(
                    method: method,
                    pattern: pattern,
                    stored: new Call(address: address, body: stored),
                    refused: [.. refused.Select(selector: body => new Call(address: address, body: body))]);
        }
    }
}
