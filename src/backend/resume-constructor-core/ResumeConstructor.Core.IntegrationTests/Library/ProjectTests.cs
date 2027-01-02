using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add and edit a project: which values they keep, which ones they refuse, and that the
/// greatest project fits into a request. The order is proved by <see cref="LibraryOrderTests"/>, and the isolation, the
/// record and the limit by the walks over every route.
/// </summary>
public sealed class ProjectTests
{
    /// <summary>Gets values that are kept, and what is kept of them where that is something else.</summary>
    public static TheoryData<string, string?> KeptValues
    {
        get
        {
            return new()
            {
                { """{ "name": "Kite" }""", null },
                { """{ "name": "Kite", "start": "2023" }""", null },
                { """{ "name": "Kite", "end": "2023-05" }""", null },
                { """{ "name": "Kite", "runs": [] }""", """{ "name": "Kite" }""" },
                { """{ "name": " Kite ", "link": " ", "end": "" }""", """{ "name": "Kite" }""" },
                {
                    """
                    {
                      "name": "Kite", "link": "http://example.test/kite?a=1#b", "start": "2023-04", "end": "2023-05",
                      "runs": [
                        { "text": "Flew it, ", "bold": false },
                        { "text": "twice", "bold": true },
                        { "text": " by mail", "bold": false, "link": "mailto:kite@example.test" }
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
                { "{}", ["name Required"] },
                { $$"""{ "name": "{{_longLine}}" }""", ["name TooLong 200"] },
                { """{ "name": "Kite", "link": "mailto:a@example.test" }""", ["link Invalid"] },
                { """{ "name": "Kite", "link": "javascript:alert(1)" }""", ["link Invalid"] },
                { """{ "name": "Kite", "link": "example.test/kite" }""", ["link Invalid"] },
                { $$"""{ "name": "Kite", "link": "https://example.test/{{_longPath}}" }""", ["link TooLong 1000"] },
                { """{ "name": "Kite", "start": "2023-04", "end": "2022" }""", ["end Invalid"] },
                {
                    """{ "name": " ", "link": "kite", "start": "May 2023" }""",
                    ["name Required", "link Invalid", "start Invalid"]
                },
                {
                    $$"""{ "name": "Kite", "runs": [{ "text": "{{_longText}}", "bold": false }] }""",
                    ["runs TooLong 2000"]
                },
                {
                    """{ "name": "Kite", "runs": [{ "text": "a", "bold": false, "link": "javascript:alert(1)" }] }""",
                    ["runs.link Invalid"]
                },
            };
        }
    }

    /// <summary>
    /// A project is kept with a link, dates and a text, and with none of them. What is left out, or is empty, is not in
    /// the answer: an empty list of runs is no text. An edit without a value removes it.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptValues))]
    public Task AddAndEdit_AnyValuesOfAProject_KeepsThemAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: List, sent: sent, kept: kept);
    }

    /// <summary>
    /// A missing name, a link that opens no web page, a date that is none, an end before the start and a text that is
    /// too long or has a wrong link answer 400, each error at its field.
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

    /// <summary>
    /// The greatest project is over the bound of a body that was enough for the greatest bullet. It fits into the one
    /// of now, and is stored and read again whole.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddAndEdit_TheGreatestProject_FitsIntoTheBodyLimitAndIsKeptWhole()
    {
        JsonObject values = LibraryBodies.Project(
                name: LibraryBodies.WideText(length: 200),
                link: LibraryBodies.GreatestAddress(),
                start: "2023-04",
                end: "2023-05",
                runs: LibraryBodies.GreatestRuns());

        Encoding.UTF8.GetByteCount(s: SectionProofs.TextOfAnAdd(values: values))
                .ShouldBeInRange(from: 16_385, to: 24_575);
        await SectionProofs.ShouldKeepAsync(list: List, sent: values.ToJsonString());
    }

    private const string List = "projects";

    private static readonly string _longLine = new(c: 'b', count: 201);
    private static readonly string _longPath = new(c: 'b', count: 1000);
    private static readonly string _longText = new(c: 'b', count: 2001);
}
