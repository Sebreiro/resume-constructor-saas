using System.Linq;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes of the skill groups and of the skills in them: which names they keep and refuse, that a group
/// may be empty and takes its skills along, and that a skill stands in a group of its user. The order of both lists is
/// proved by <see cref="LibraryOrderTests"/>, and the isolation, the record and the limit by the walks over every
/// route.
/// </summary>
public sealed class SkillTests
{
    /// <summary>
    /// Gets names that are kept, for both lists, and what is kept of them where that is something else. A name is plain
    /// text, so signs of another language or of a markup stay as they are.
    /// </summary>
    public static TheoryData<string, string, string?> KeptNames
    {
        get
        {
            return new()
            {
                { Groups, """{ "name": "Power tools" }""", null },
                { Groups, """{ "name": "  Power   tools " }""", """{ "name": "Power tools" }""" },
                { Groups, """{ "name": "Measuring" }""", null },
                { Skills, """{ "name": "C++ & <b>C#</b>" }""", null },
                { Skills, """{ "name": " Draw  knife " }""", """{ "name": "Draw knife" }""" },
                { Skills, """{ "name": "Block plane" }""", null },
            };
        }
    }

    /// <summary>Gets names that break a rule, for both lists, with the field errors of each.</summary>
    public static TheoryData<string, string, string[]> WrongNames
    {
        get
        {
            (string Values, string[] Expected)[] names =
            [
                ("{}", ["name Required"]),
                ("""{ "name": " " }""", ["name Required"]),
                ("""{ "name": "a\u0001" }""", ["name Invalid"]),
                ($$"""{ "name": "{{_longLine}}" }""", ["name TooLong 200"]),
            ];
            return
            [
                .. names.Select(selector: name => (Groups, name.Values, name.Expected)),
                .. names.Select(selector: name => (Skills, name.Values, name.Expected)),
            ];
        }
    }

    /// <summary>
    /// A group and a skill are kept with their name alone. A new group is answered with an empty list of skills, and
    /// an edit of a group leaves its skills in the answer. The name of another group or skill is no conflict.
    /// </summary>
    /// <param name="list">The name of the list.</param>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptNames))]
    public Task AddAndEdit_AnyName_KeepsItAndNothingElse(string list, string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: list, sent: sent, kept: kept);
    }

    /// <summary>A missing name, a blank one, one with a control sign and one that is too long answer 400.</summary>
    /// <param name="list">The name of the list.</param>
    /// <param name="values">The values.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongNames))]
    public Task AddAndEdit_WrongName_Answers400WithTheField(string list, string values, string[] expected)
    {
        return SectionProofs.ShouldNameTheFieldsAsync(list: list, values: values, expected: expected);
    }

    /// <summary>
    /// The same skill twice in one group is two skills, the later one last. An edit, an order or a deletion touches the
    /// one it names.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task PostSkill_TheSameTwice_AreTwoSkills()
    {
        return GroupProofs.ShouldKeepEqualItemsApartAsync(
                section: _section,
                values: LibraryBodies.Skill(name: "Draw knife"),
                others: LibraryBodies.Skill(name: "Spoke shave"));
    }

    /// <summary>The last skill of a group can be deleted: the group stays, is empty and takes a new skill.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task DeleteSkill_TheLastOne_KeepsTheEmptyGroup()
    {
        return GroupProofs.ShouldStayWithoutItemsAsync(
                section: _section,
                values: LibraryBodies.Skill(name: "Draw knife"));
    }

    /// <summary>The deletion of a group deletes its skills with it, as one change.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task DeleteSkillGroup_WithSkills_TakesThemAlong()
    {
        return GroupProofs.ShouldTakeTheItemsAlongAsync(
                section: _section,
                values: LibraryBodies.Skill(name: "Draw knife"));
    }

    /// <summary>
    /// No skill is added or ordered under a group of another user, a job, a custom section, a skill, a group that was
    /// deleted or an id of nobody, and a caller sees no difference between these.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task AddAndOrderSkills_UnderWhatIsNoGroupOfTheUser_AnswerAsForNobody()
    {
        return GroupProofs.ShouldRefuseEveryOtherParentAsync(
                section: _section,
                values: LibraryBodies.Skill(name: "Draw knife"));
    }

    /// <summary>An edit cannot move a skill to another group.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task PutSkill_BodyNamesAnotherGroup_StaysInItsGroup()
    {
        return GroupProofs.ShouldStayInTheGroupAsync(
                section: _section,
                values: LibraryBodies.Skill(name: "Draw knife"));
    }

    private const string Groups = "skillGroups";
    private const string Skills = "skills";

    private static readonly string _longLine = new(c: 'b', count: 201);

    private static readonly GroupProofs.Section _section = new()
    {
        Groups = Groups,
        Items = Skills,
        NameOfGroupId = "skillGroupId",
        AddressOfItemsIn = LibraryCalls.SkillsOf,
        IdsOfOtherKinds = filled => [filled.JobIds[0], filled.CustomSectionIds[0]],
    };
}
