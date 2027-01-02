using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add and edit a summary: that a user keeps as many as they like, which values are kept, and
/// which ones are refused. The order is proved by <see cref="LibraryOrderTests"/>, and the isolation, the record and
/// the limit by the walks over every route.
/// </summary>
public sealed class SummaryTests
{
    /// <summary>Gets values that are kept, and what is kept of them where that is something else.</summary>
    public static TheoryData<string, string?> KeptValues
    {
        get
        {
            return new()
            {
                { """{ "runs": [{ "text": "Keeps bees", "bold": false }] }""", null },
                { """{ "label": "For a farm", "runs": [{ "text": "Keeps bees", "bold": true }] }""", null },
                {
                    """{ "label": " ", "runs": [{ "text": "A ", "bold": false }, { "text": "bee", "bold": false }] }""",
                    """{ "runs": [{ "text": "A bee", "bold": false }] }"""
                },
                {
                    """
                    {
                      "label": "For a farm",
                      "runs": [
                        { "text": "Keeps ", "bold": false },
                        { "text": "bees", "bold": true, "link": "https://example.test/bees" }
                      ]
                    }
                    """,
                    null
                },
            };
        }
    }

    /// <summary>Gets the values that break a rule, with the field errors of each.</summary>
    public static TheoryData<string, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { "{}", ["runs Required"] },
                { """{ "label": "For a farm", "runs": [] }""", ["runs Required"] },
                { """{ "runs": [{ "text": " ", "bold": false }] }""", ["runs Required"] },
                { """{ "runs": [null] }""", ["runs Invalid"] },
                { $$"""{ "runs": [{ "text": "{{_longText}}", "bold": false }] }""", ["runs TooLong 2000"] },
                { """{ "runs": [{ "text": "here", "bold": false, "link": "file:///a" }] }""", ["runs.link Invalid"] },
                { $$"""{ "label": "{{_longLine}}", "runs": [] }""", ["runs Required", "label TooLong 200"] },
            };
        }
    }

    /// <summary>
    /// A library takes several summaries, also two with the same text and no label: each is an item of its own, and all
    /// of them stand after the stored ones in the order of the adds.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSummary_ThreeOfWhichTwoAreEqual_KeepsAllThree()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: "ada.lovelace@example.test");

        foreach (string text in (string[])["Keeps bees", "Keeps goats", "Keeps bees"])
        {
            LibraryAnswer added = await LibraryCalls.SendAsync(
                    client: client,
                    method: HttpMethod.Post,
                    address: ApiRoutes.LibrarySummaries,
                    body: LibraryBodies.Add(
                            libraryId: filled.LibraryId,
                            values: LibraryBodies.Summary(label: null, runs: LibraryCalls.Run(text: text))));
            added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        }

        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        string?[] texts =
        [
            .. LibraryLists.Find(name: List).ReadFrom(library: library.Body).Skip(count: 2)
                    .Select(selector: summary => summary?["runs"]?[0]?["text"]?.GetValue<string>()),
        ];
        texts.ShouldBe(expected: ["Keeps bees", "Keeps goats", "Keeps bees"]);
        library.Body["summaries"].ShouldNotBeNull().AsArray()
                .Select(selector: summary => summary?["id"]?.GetValue<string>())
                .ShouldBeUnique(comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// A summary is kept with a label and without one. A blank label is none, and an edit without a label removes it.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptValues))]
    public Task AddAndEdit_AnyValuesOfASummary_KeepsThemAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: List, sent: sent, kept: kept);
    }

    /// <summary>
    /// A missing text, one that is too long, a link that runs code or opens a file, and a label that is too long answer
    /// 400, each error at its field.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public Task AddAndEdit_WrongValues_Answer400WithTheFields(string values, string[] expected)
    {
        return SectionProofs.ShouldNameTheFieldsAsync(list: List, values: values, expected: expected);
    }

    /// <summary>The greatest summary is stored and read again whole.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task AddAndEdit_TheGreatestSummary_IsKeptWhole()
    {
        return SectionProofs.ShouldKeepAsync(
                list: List,
                sent: LibraryBodies.Summary(
                        label: LibraryBodies.WideText(length: 200),
                        runs: LibraryBodies.GreatestRuns()).ToJsonString());
    }

    private const string List = "summaries";

    private static readonly string _longLine = new(c: 'b', count: 201);
    private static readonly string _longText = new(c: 'b', count: 2001);
}
