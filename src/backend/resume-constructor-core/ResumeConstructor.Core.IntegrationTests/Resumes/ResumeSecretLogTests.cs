using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using Call = ResumeConstructor.Core.IntegrationTests.Infrastructure.SecretLogFlow.Call;
using Step = ResumeConstructor.Core.IntegrationTests.Infrastructure.SecretLogFlow.Step;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proof that nothing a request says about a resume reaches a log, on a host that writes every level of every category.
/// A flow calls every route that changes a resume, with refused requests and a stored one. Every name and every id of
/// every body is then looked for in every entry: an id tells which item of the library a person puts into a resume. The
/// names of the fixed sections are not looked for, because they are words of the contract. The id of a resume stands in
/// the address of a request, so it is found where a path is written, and may be nowhere else.
/// </summary>
public sealed class ResumeSecretLogTests
{
    /// <summary>
    /// Every changing route, called with values that are refused and with values that are stored, leaves no name and no
    /// id of a body in any entry of any level, and no entry at <c>Error</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResumeFlow_EveryChangingRoute_LogsNoContentOfABody()
    {
        using var logs = new EveryLogEntry();
        await using var shared = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        await using WebApplicationFactory<Program> factory = SecretLogFlow.WritingEveryLevel(shared: shared);
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: "ada.lovelace@example.test");
        Step[] steps = StepsOf(filled: filled);
        SecretLogFlow.ShouldCoverEveryChangingRoute(factory: factory, steps: steps, address: ApiRoutes.Resumes);

        IReadOnlyList<LibraryAnswer> stored = await SecretLogFlow.RunAsync(client: client, steps: steps);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        SecretLogFlow.ShouldHoldTheFlow(entries: entries, steps: steps);
        EveryLogEntry.ShouldHoldNone(entries: entries, secrets: SecretsOf(steps: steps));
        string createdId = stored[0].Body["id"].ShouldNotBeNull().GetValue<string>();
        EntriesWith(entries: entries, id: filled.ResumeId.ToString()).ShouldNotBeEmpty();
        ShouldHoldInPathsOnly(entries: entries, resumeIds: [filled.ResumeId.ToString(), createdId]);
        SecretLogFlow.ErrorsIn(entries: entries).ShouldBeEmpty();
    }

    private const char Bell = '\u0007';
    private const string SectionMember = "section";
    private const string ProductNamespace = "ResumeConstructor.";

    /// <summary>
    /// Makes the whole flow over the filled resume. The stored rename raises its version, so the deletion, which comes
    /// last, names the version 2.
    /// </summary>
    private static Step[] StepsOf(ResumeFiller.Filled filled)
    {
        string address = ResumeCalls.AddressOf(resumeId: filled.ResumeId);
        return
        [
            CreationStep(libraryId: filled.Library.LibraryId),
            Step.At(
                    method: HttpMethod.Put,
                    pattern: ApiRoutes.Resume,
                    address: address,
                    stored: ResumeCalls.RenameBody(version: 1, name: "Quokka night pilot"),
                    refused:
                    [
                        ResumeCalls.RenameBody(version: 9, name: "Numbat night pilot"),
                        ResumeCalls.RenameBody(version: 1, name: $"Dingo night pilot{Bell}"),
                        Unbound(text: "Rename Bandicoot"),
                    ]),
            TickStep(address: $"{address}/items/shown", library: filled.Library),
            ItemOrderStep(address: $"{address}/items/order", library: filled.Library),
            SectionOrderStep(address: $"{address}/sections/order", library: filled.Library),
            new Step(
                    method: HttpMethod.Delete,
                    pattern: ApiRoutes.Resume,
                    stored: new Call(address: $"{address}?version=2", body: null),
                    refused:
                    [
                        new Call(address: $"{address}?version=9", body: null),
                        new Call(
                                address: $"{ResumeCalls.AddressOf(resumeId: Guid.NewGuid())}?version=2",
                                body: null),
                    ]),
        ];
    }

    private static Step CreationStep(Guid libraryId)
    {
        return Step.At(
                method: HttpMethod.Post,
                pattern: ApiRoutes.Resumes,
                address: ApiRoutes.Resumes,
                stored: ResumeCalls.CreateBody(libraryId: libraryId, name: "Quokka harbour pilot"),
                refused:
                [
                    ResumeCalls.CreateBody(libraryId: Guid.NewGuid(), name: "Numbat harbour pilot"),
                    ResumeCalls.CreateBody(libraryId: libraryId, name: $"Dingo harbour pilot{Bell}"),
                    Unbound(text: "Creation Bandicoot"),
                ]);
    }

    private static Step TickStep(string address, LibraryFiller.Filled library)
    {
        (Guid job, Guid role) = (library.JobIds[0], library.RoleIds[0]);
        return Step.At(
                method: HttpMethod.Put,
                pattern: ApiRoutes.ResumeItemsShown,
                address: address,
                stored: ResumeCalls.ShowBody(isShown: true, job, role),
                refused:
                [
                    ResumeCalls.ShowBody(isShown: true, library.SkillIds[0], Guid.NewGuid()),
                    ResumeCalls.ShowBody(isShown: false, library.ProjectIds[0], library.ProjectIds[0]),
                    Unbound(text: "Tick Bandicoot"),
                ]);
    }

    private static Step ItemOrderStep(string address, LibraryFiller.Filled library)
    {
        (Guid contact, Guid secondContact) = (library.ContactIds[0], library.ContactIds[1]);
        return Step.At(
                method: HttpMethod.Put,
                pattern: ApiRoutes.ResumeItemsOrder,
                address: address,
                stored: ResumeCalls.OrderBody(secondContact, contact),
                refused:
                [
                    ResumeCalls.OrderBody(library.EducationIds[0]),
                    ResumeCalls.OrderBody(library.SummaryIds[0], Guid.NewGuid()),
                    ResumeCalls.OrderBody(library.BulletIds[0], library.BulletIds[0]),
                    Unbound(text: "Order Bandicoot"),
                ]);
    }

    private static Step SectionOrderStep(string address, LibraryFiller.Filled library)
    {
        JsonObject first = ResumeCalls.OwnPlace(itemId: library.CustomSectionIds[0]);
        JsonObject second = ResumeCalls.OwnPlace(itemId: library.CustomSectionIds[1]);
        JsonObject noSection = ResumeCalls.OwnPlace(itemId: library.CertificationIds[0]);
        return Step.At(
                method: HttpMethod.Put,
                pattern: ApiRoutes.ResumeSectionsOrder,
                address: address,
                stored: WithTheFixedOnes(second, first),
                refused:
                [
                    WithTheFixedOnes(first),
                    WithTheFixedOnes(first, noSection),
                    WithTheFixedOnes(first, second, second),
                    WithTheFixedOnes(first, ResumeCalls.FixedPlace(section: "Section Pademelon")),
                    Unbound(text: "Section Bandicoot"),
                ]);
    }

    /// <summary>Makes an order of the sections: the given places, and then every fixed section.</summary>
    private static JsonObject WithTheFixedOnes(params JsonObject[] places)
    {
        return ResumeCalls.OrderSectionsBody(places:
        [
            .. places.Select(selector: place => place.DeepClone().AsObject()),
            .. ResumeCalls.FixedSections.Select(selector: ResumeCalls.FixedPlace),
        ]);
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
            ["isShown"] = text,
            ["itemIds"] = new JsonArray(items: [JsonValue.Create(value: text)]),
            ["sections"] = text,
        };
    }

    /// <summary>Collects every name, every id and every wrong text of every body of the flow.</summary>
    private static LoggedSecret[] SecretsOf(Step[] steps)
    {
        LoggedSecret[] secrets =
        [
            .. steps.SelectMany(selector: step => step.Bodies)
                    .SelectMany(selector: body => TextsOf(node: body, member: "body"))
                    .Append(element: new LoggedSecret(name: "the first name", value: ResumeFiller.Name))
                    .DistinctBy(keySelector: secret => secret.Value, comparer: StringComparer.Ordinal),
        ];
        secrets.Count(predicate: secret => Guid.TryParse(input: secret.Value, result: out _))
                .ShouldBeGreaterThan(expected: 15);
        secrets.Count(predicate: secret => secret.Value.Contains(
                value: "pilot",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 6);
        return secrets;
    }

    /// <summary>
    /// Gives every text of a part of a body, without the names of the fixed sections. A control character at the end is
    /// left out, because a log could leave it out too.
    /// </summary>
    private static IEnumerable<LoggedSecret> TextsOf(JsonNode? node, string member)
    {
        return node switch
        {
            JsonObject body => body.SelectMany(selector: pair => TextsOf(node: pair.Value, member: pair.Key)),
            JsonArray list => list.SelectMany(selector: element => TextsOf(node: element, member: member)),
            JsonValue value when value.GetValueKind() is JsonValueKind.String => SecretOf(
                    member: member,
                    text: value.Deserialize<string>().ShouldNotBeNull()),
            _ => [],
        };
    }

    private static LoggedSecret[] SecretOf(string member, string text)
    {
        bool isWordOfTheContract = string.Equals(
                a: member,
                b: SectionMember,
                comparisonType: StringComparison.Ordinal)
                && ResumeCalls.FixedSections.Contains(value: text, comparer: StringComparer.Ordinal);
        return isWordOfTheContract
                ? []
                :
                [
                    new LoggedSecret(
                            name: $"a value of {member}",
                            value: text.TrimEnd(trimChar: Bell),
                            ignoresCase: true),
                ];
    }

    private static LoggedEntry[] EntriesWith(IReadOnlyList<LoggedEntry> entries, string id)
    {
        return
        [
            .. entries.Where(predicate: entry => entry.Text.Contains(
                    value: id,
                    comparisonType: StringComparison.OrdinalIgnoreCase)),
        ];
    }

    /// <summary>
    /// Expects the ids of the resumes only where the path of a request is written, and never in an entry of the
    /// product. A failure names the entry without its text.
    /// </summary>
    private static void ShouldHoldInPathsOnly(IReadOnlyList<LoggedEntry> entries, string[] resumeIds)
    {
        foreach (string id in resumeIds)
        {
            EntriesWith(entries: entries, id: id)
                    .Where(predicate: entry => IsOfTheProduct(entry: entry)
                            || entry.Text.Replace(
                                    oldValue: $"{ApiRoutes.Resumes}/{id}",
                                    newValue: string.Empty,
                                    comparisonType: StringComparison.OrdinalIgnoreCase)
                                    .Contains(value: id, comparisonType: StringComparison.OrdinalIgnoreCase))
                    .Select(selector: entry => entry.Describe())
                    .ShouldBeEmpty();
        }
    }

    private static bool IsOfTheProduct(LoggedEntry entry)
    {
        return entry.Category.StartsWith(value: ProductNamespace, comparisonType: StringComparison.Ordinal);
    }
}
