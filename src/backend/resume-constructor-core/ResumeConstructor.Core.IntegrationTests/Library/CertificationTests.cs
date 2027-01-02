using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add and edit a certification: which values they keep, and which ones they refuse. The
/// order is proved by <see cref="LibraryOrderTests"/>, and the isolation, the record and the limit by the walks over
/// every route.
/// </summary>
public sealed class CertificationTests
{
    /// <summary>Gets values that are kept, and what is kept of them where that is something else.</summary>
    public static TheoryData<string, string?> KeptValues
    {
        get
        {
            return new()
            {
                { """{ "name": "Crane licence" }""", null },
                { """{ "name": "Crane licence", "issued": "2021-02" }""", null },
                { """{ "name": "Crane licence", "expires": "2030" }""", null },
                { """{ "name": "Crane  licence ", "issuer": " ", "link": "" }""", """{ "name": "Crane licence" }""" },
                {
                    """
                    {
                      "name": "Crane licence", "issuer": "Example Port", "issued": "2021-02", "expires": "2021-02",
                      "link": "https://example.test/crane"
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
                { $$"""{ "name": "Crane licence", "issuer": "{{_longLine}}" }""", ["issuer TooLong 200"] },
                { """{ "name": "Crane licence", "issued": "2021-02", "expires": "2021-01" }""", ["expires Invalid"] },
                {
                    """{ "name": "Crane licence", "issued": "2021-00", "expires": "never" }""",
                    ["issued Invalid", "expires Invalid"]
                },
                { """{ "name": "Crane licence", "link": "mailto:a@example.test" }""", ["link Invalid"] },
                { """{ "name": "Crane licence", "link": "data:text/html,a" }""", ["link Invalid"] },
                { $$"""{ "name": "a", "link": "https://example.test/{{_longPath}}" }""", ["link TooLong 1000"] },
            };
        }
    }

    /// <summary>
    /// A certification is kept with both dates, with one of them alone and with none. What is left out, or is blank, is
    /// not in the answer, and an edit without a value removes it.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptValues))]
    public Task AddAndEdit_AnyValuesOfACertification_KeepsThemAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: List, sent: sent, kept: kept);
    }

    /// <summary>
    /// A missing name, a text that is too long, a date that is none, a certification that expires before it was issued
    /// and a link that opens no web page answer 400, each error at its field.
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

    /// <summary>The greatest certification is stored and read again whole.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task AddAndEdit_TheGreatestCertification_IsKeptWhole()
    {
        return SectionProofs.ShouldKeepAsync(
                list: List,
                sent: LibraryBodies.Certification(
                        name: LibraryBodies.WideText(length: 200),
                        issuer: LibraryBodies.WideText(length: 200),
                        issued: "2021-02",
                        expires: "2024-02",
                        link: LibraryBodies.GreatestAddress()).ToJsonString());
    }

    private const string List = "certifications";

    private static readonly string _longLine = new(c: 'b', count: 201);
    private static readonly string _longPath = new(c: 'b', count: 1000);
}
