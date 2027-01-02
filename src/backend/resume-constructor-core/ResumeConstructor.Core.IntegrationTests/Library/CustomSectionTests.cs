using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes of the custom sections, whose title a user chooses, and of the items in them: which values they
/// keep and refuse, that a section may be empty and takes its items along, and that an item stands in a section of its
/// user. The order of both lists is proved by <see cref="LibraryOrderTests"/>, and the isolation, the record and the
/// limit by the walks over every route.
/// </summary>
public sealed class CustomSectionTests
{
    /// <summary>
    /// Gets titles of a section that are kept, and what is kept of them where that is something else. The third one is
    /// the title of another section of the library.
    /// </summary>
    public static TheoryData<string, string?> KeptTitles
    {
        get
        {
            return new()
            {
                { """{ "title": "Talks & <b>panels</b>" }""", null },
                { """{ "title": "  Talks   abroad " }""", """{ "title": "Talks abroad" }""" },
                { """{ "title": "Exhibitions" }""", null },
            };
        }
    }

    /// <summary>Gets titles of a section that break a rule, with the field errors of each.</summary>
    public static TheoryData<string, string[]> WrongTitles
    {
        get
        {
            return new()
            {
                { "{}", ["title Required"] },
                { """{ "title": " " }""", ["title Required"] },
                { """{ "title": "a\u0001" }""", ["title Invalid"] },
                { $$"""{ "title": "{{_longLine}}" }""", ["title TooLong 200"] },
            };
        }
    }

    /// <summary>Gets values of an item that are kept, and what is kept of them where that is something else.</summary>
    public static TheoryData<string, string?> KeptValues
    {
        get
        {
            return new()
            {
                { """{ "title": "Award" }""", null },
                { """{ "title": "Award", "start": "2019-09" }""", null },
                { """{ "title": "Award", "end": "2021" }""", null },
                {
                    """
                    {
                      "title": "Award", "subtitle": "Example Academy", "start": "2019-09", "end": "2019",
                      "runs": [
                        { "text": "For a ", "bold": false },
                        { "text": "bridge", "bold": true, "link": "https://example.test/bridge" }
                      ]
                    }
                    """,
                    null
                },
                {
                    """
                    {
                      "title": " Best   bridge ", "subtitle": " ", "start": null, "end": null,
                      "runs": [{ "text": " ", "bold": true }]
                    }
                    """,
                    """{ "title": "Best bridge" }"""
                },
                { """{ "title": "Award", "runs": [] }""", """{ "title": "Award" }""" },
            };
        }
    }

    /// <summary>Gets values of an item that break a rule, with the field errors of each.</summary>
    public static TheoryData<string, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { "{}", ["title Required"] },
                { """{ "title": "a", "start": "2021-03", "end": "2021-02" }""", ["end Invalid"] },
                { """{ "title": "a", "start": "2021-13", "end": "soon" }""", ["start Invalid", "end Invalid"] },
                {
                    $$"""{ "title": "{{_longLine}}", "subtitle": "{{_longLine}}" }""",
                    ["title TooLong 200", "subtitle TooLong 200"]
                },
                { """{ "title": "a", "runs": [null] }""", ["runs Invalid"] },
                {
                    """{ "title": "a", "runs": [{ "text": "here", "bold": false, "link": "file:///a" }] }""",
                    ["runs.link Invalid"]
                },
            };
        }
    }

    /// <summary>
    /// A section is kept with its title alone. A new one is answered with an empty list of items, and an edit leaves
    /// the items in the answer. The title of another section is no conflict: the two stay two sections.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptTitles))]
    public Task AddAndEdit_AnyTitleOfASection_KeepsItAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: Sections, sent: sent, kept: kept);
    }

    /// <summary>A missing title, a blank one, one with a control sign and one that is too long answer 400.</summary>
    /// <param name="values">The values.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongTitles))]
    public Task AddAndEdit_WrongTitleOfASection_Answers400WithTheField(string values, string[] expected)
    {
        return SectionProofs.ShouldNameTheFieldsAsync(list: Sections, values: values, expected: expected);
    }

    /// <summary>
    /// An item is kept with both dates, with one of them alone and with its title only. What is left out, or holds
    /// blanks only, is not in the answer, and an edit without a value removes it.
    /// </summary>
    /// <param name="sent">The values that are sent.</param>
    /// <param name="kept">The values that are kept; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptValues))]
    public Task AddAndEdit_AnyValuesOfAnItem_KeepsThemAndNothingElse(string sent, string? kept)
    {
        return SectionProofs.ShouldKeepAsync(list: Items, sent: sent, kept: kept);
    }

    /// <summary>
    /// A missing title, a text that is too long, a date that is none, an end before the start and a link that opens a
    /// file answer 400, each error at its field.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public Task AddAndEdit_WrongValuesOfAnItem_Answer400WithTheFields(string values, string[] expected)
    {
        return SectionProofs.ShouldNameTheFieldsAsync(list: Items, values: values, expected: expected);
    }

    /// <summary>The greatest item fits into a request, and is stored and read again whole.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddAndEdit_TheGreatestItem_FitsIntoTheBodyLimitAndIsKeptWhole()
    {
        JsonObject values = LibraryBodies.CustomItem(
                title: LibraryBodies.WideText(length: 200),
                subtitle: LibraryBodies.WideText(length: 200),
                start: "2019-09",
                end: "2021-06",
                runs: LibraryBodies.GreatestRuns());

        Encoding.UTF8.GetByteCount(s: SectionProofs.TextOf(body: values)).ShouldBeInRange(from: 15_000, to: 24_576);
        await SectionProofs.ShouldKeepAsync(list: Items, sent: values.ToJsonString());
    }

    /// <summary>
    /// The edges adjacency and ordering of an own section: two items with the same title side by side are two items, a
    /// new one stands last, and an edit, an order or a deletion touches the one it names.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task PostCustomItem_TheSameTitleTwice_AreTwoItems()
    {
        return GroupProofs.ShouldKeepEqualItemsApartAsync(
                section: _section,
                values: LibraryBodies.CustomItem(title: "Award"),
                others: LibraryBodies.CustomItem(title: "Award", subtitle: "Example Academy"));
    }

    /// <summary>
    /// The edge empty of an own section: its last item can be deleted, and the section stays, is answered with an empty
    /// list and takes a new item.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task DeleteCustomItem_TheLastOne_KeepsTheEmptySection()
    {
        return GroupProofs.ShouldStayWithoutItemsAsync(
                section: _section,
                values: LibraryBodies.CustomItem(title: "Award"));
    }

    /// <summary>The deletion of a section deletes its items with it, as one change.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task DeleteCustomSection_WithItems_TakesThemAlong()
    {
        return GroupProofs.ShouldTakeTheItemsAlongAsync(
                section: _section,
                values: LibraryBodies.CustomItem(title: "Award"));
    }

    /// <summary>
    /// No item is added or ordered under a section of another user, a job, a skill group, an item, a section that was
    /// deleted or an id of nobody, and a caller sees no difference between these.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task AddAndOrderCustomItems_UnderWhatIsNoSectionOfTheUser_AnswerAsForNobody()
    {
        return GroupProofs.ShouldRefuseEveryOtherParentAsync(
                section: _section,
                values: LibraryBodies.CustomItem(title: "Award"));
    }

    /// <summary>An edit cannot move an item to another section.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public Task PutCustomItem_BodyNamesAnotherSection_StaysInItsSection()
    {
        return GroupProofs.ShouldStayInTheGroupAsync(
                section: _section,
                values: LibraryBodies.CustomItem(title: "Award"));
    }

    private const string Sections = "customSections";
    private const string Items = "customItems";

    private static readonly string _longLine = new(c: 'b', count: 201);

    private static readonly GroupProofs.Section _section = new()
    {
        Groups = Sections,
        Items = Items,
        NameOfGroupId = "customSectionId",
        AddressOfItemsIn = LibraryCalls.CustomItemsOf,
        IdsOfOtherKinds = filled => [filled.JobIds[0], filled.SkillGroupIds[0]],
    };
}
