using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add and edit an education entry: which values they keep, which ones they refuse, and that
/// the greatest entry fits into a request. The order is proved by <see cref="LibraryOrderTests"/>, and the isolation,
/// the record and the limit by the walks over every route.
/// </summary>
public sealed class EducationTests
{
    /// <summary>Gets values that are kept, and what is kept of them where that is something else.</summary>
    public static TheoryData<string, string?> KeptValues
    {
        get
        {
            return new()
            {
                { """{ "qualification": "Course in weaving", "institution": "Example Mill" }""", null },
                {
                    """{ "qualification": "Course in weaving", "institution": "Example Mill", "start": "2019-09" }""",
                    null
                },
                { """{ "qualification": "Course in weaving", "institution": "Example Mill", "end": "2021" }""", null },
                {
                    """
                    {
                      "qualification": "Course in weaving", "institution": "Example Mill", "location": "Cuenca",
                      "start": "2019-09", "end": "2019",
                      "runs": [
                        { "text": "Wove ", "bold": false },
                        { "text": "linen", "bold": true, "link": "https://example.test/linen" }
                      ]
                    }
                    """,
                    null
                },
                {
                    """
                    {
                      "qualification": " Course in weaving ", "institution": "Example  Mill", "location": " ",
                      "start": null, "runs": [{ "text": " ", "bold": true }]
                    }
                    """,
                    """{ "qualification": "Course in weaving", "institution": "Example Mill" }"""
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
                { "{}", ["qualification Required", "institution Required"] },
                {
                    """{ "qualification": "a", "institution": "b", "start": "2021-03", "end": "2021-02" }""",
                    ["end Invalid"]
                },
                {
                    """{ "qualification": "a", "institution": "b", "start": "2021-13", "end": "soon" }""",
                    ["start Invalid", "end Invalid"]
                },
                { $$"""{ "qualification": "{{_longLine}}", "institution": "b" }""", ["qualification TooLong 200"] },
                { $$"""{ "qualification": "a", "institution": "{{_longLine}}" }""", ["institution TooLong 200"] },
                {
                    $$"""{ "qualification": "a", "institution": "b", "location": "{{_longLine}}" }""",
                    ["location TooLong 200"]
                },
                { """{ "qualification": "a", "institution": "b", "runs": [null] }""", ["runs Invalid"] },
            };
        }
    }

    /// <summary>
    /// An entry is kept with both dates, with one of them alone and with none. What is left out, or holds blanks only,
    /// is not in the answer, and an edit without a value removes it.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptValues))]
    public Task AddAndEdit_AnyValuesOfAnEntry_KeepsThemAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: List, sent: sent, kept: kept);
    }

    /// <summary>
    /// A missing qualification or institution, a text that is too long, a date that is none and an end before the start
    /// answer 400, each error at its field.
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

    /// <summary>The greatest entry fits into a request, and is stored and read again whole.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddAndEdit_TheGreatestEntry_FitsIntoTheBodyLimitAndIsKeptWhole()
    {
        JsonObject values = LibraryBodies.Education(
                qualification: LibraryBodies.WideText(length: 200),
                institution: LibraryBodies.WideText(length: 200),
                location: LibraryBodies.WideText(length: 200),
                start: "2019-09",
                end: "2021-06",
                runs: LibraryBodies.GreatestRuns());

        Encoding.UTF8.GetByteCount(s: SectionProofs.TextOfAnAdd(values: values))
                .ShouldBeInRange(from: 15_000, to: 24_576);
        await SectionProofs.ShouldKeepAsync(list: List, sent: values.ToJsonString());
    }

    private const string List = "education";

    private static readonly string _longLine = new(c: 'b', count: 201);
}
