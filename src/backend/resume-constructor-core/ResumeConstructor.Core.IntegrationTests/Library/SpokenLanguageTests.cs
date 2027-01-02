using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add and edit a spoken language: which names and levels they keep, and which ones they
/// refuse. The order is proved by <see cref="LibraryOrderTests"/>, and the isolation, the record and the limit by the
/// walks over every route.
/// </summary>
public sealed class SpokenLanguageTests
{
    /// <summary>Gets the values that break a rule, with the field errors of each.</summary>
    public static TheoryData<string, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { """{ "name": "Basque" }""", ["level Invalid"] },
                { """{ "name": "Basque", "level": null }""", ["level Invalid"] },
                { """{ "level": "B2" }""", ["name Required"] },
                { """{ "name": "  " }""", ["name Required", "level Invalid"] },
                { """{ "name": "Basque\u0007", "level": "B2" }""", ["name Invalid"] },
                { $$"""{ "name": "{{new string(c: 'b', count: 201)}}", "level": "B2" }""", ["name TooLong 200"] },
            };
        }
    }

    /// <summary>A language is kept with each level of the contract.</summary>
    /// <param name="level">The level.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("A1")]
    [InlineData("A2")]
    [InlineData("B1")]
    [InlineData("B2")]
    [InlineData("C1")]
    [InlineData("C2")]
    [InlineData("Native")]
    public Task AddAndEdit_EachLevel_KeepsTheNameAndTheLevel(string level)
    {
        return SectionProofs.ShouldKeepAsync(
                list: List,
                sent: $$"""{ "name": "Basque", "level": "{{level}}" }""");
    }

    /// <summary>The longest name is kept whole, and a name is kept without the blanks around it.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task AddAndEdit_TheLongestName_KeepsItWithoutTheBlanksAroundIt()
    {
        string name = LibraryBodies.WideText(length: 200);
        return SectionProofs.ShouldKeepAsync(
                list: List,
                sent: $$"""{ "name": " {{name}} ", "level": "Native" }""",
                kept: $$"""{ "name": "{{name}}", "level": "Native" }""");
    }

    /// <summary>
    /// A missing level and a name that breaks a rule answer 400 with the fields, each error beside the others.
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
    /// A level that is no name of the contract is refused as the type of a contact is: 400 without a code. The word
    /// for no level, <c>Unknown</c>, is one of them, so it is never stored in place of a real one.
    /// </summary>
    /// <param name="level">The level as JSON.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\"Fluent\"")]
    [InlineData("\"Unknown\"")]
    [InlineData("\"b2\"")]
    [InlineData("\"\"")]
    [InlineData("4")]
    public Task AddAndEdit_LevelThatTheContractDoesNotName_Answers400WithoutACode(string level)
    {
        return SectionProofs.ShouldNotBindAsync(
                list: List,
                values: $$"""{ "name": "Basque", "level": {{level}} }""");
    }

    private const string List = "spokenLanguages";
}
