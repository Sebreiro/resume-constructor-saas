using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the two kinds that hold items, a skill group and a section of the person's own, and of the two kinds that
/// stand under them, a skill and a custom item, called directly: what each holds and refuses, where a child can stand,
/// and that a parent may be empty and takes its children with it when it is deleted. Most tests run once for each of
/// the two parents, or once for each of the four kinds.
/// </summary>
public sealed class GroupedItemRuleTests
{
    /// <summary>Every kind needs its name or its title; a blank one is missing.</summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public void CheckName_Missing_IsRequired(LibraryItemKind kind)
    {
        foreach (string? missing in _missing)
        {
            ViolationsOfName(kind: kind, name: missing)
                    .ShouldBe(expected: [Broken(field: NameFieldOf(kind: kind), kind: RuleKind.Required)]);
        }
    }

    /// <summary>A name and a title have at most 200 signs, and none of them is a control character.</summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.Skill)]
    [InlineData(LibraryItemKind.CustomSection)]
    [InlineData(LibraryItemKind.CustomItem)]
    public void CheckName_Signs_Are200AtMost(LibraryItemKind kind)
    {
        LibraryField field = NameFieldOf(kind: kind);

        ViolationsOfName(kind: kind, name: Signs(count: 200)).ShouldBeEmpty();
        ViolationsOfName(kind: kind, name: Signs(count: 201))
                .ShouldBe(expected: [Broken(field: field, kind: RuleKind.TooLong, limit: 200)]);
        ViolationsOfName(kind: kind, name: "a\u0007")
                .ShouldBe(expected: [Broken(field: field, kind: RuleKind.Invalid)]);
    }

    /// <summary>A custom item with a title only is complete: everything else is stored as missing.</summary>
    /// <param name="missing">The form in which the other fields are missing.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n")]
    public void CheckCustomItem_TitleOnly_IsStoredWithNothingElse(string? missing)
    {
        CustomItemValues values = Accepted(check: CustomItemValues.Check(
                title: " First  aid ",
                subtitle: missing,
                start: missing,
                end: missing,
                runs: RunsOf(text: missing)));

        values.Title.ShouldBe(expected: "First aid");
        values.Subtitle.ShouldBeNull();
        values.Start.ShouldBeNull();
        values.End.ShouldBeNull();
        values.Text.ShouldBeNull();
        CheckOfText(runs: []).Values.ShouldNotBeNull().Text.ShouldBeNull();
    }

    /// <summary>A subtitle has at most 200 signs.</summary>
    [Fact]
    public void CheckCustomItem_Subtitle_Has200SignsAtMost()
    {
        Accepted(check: CheckOfSubtitle(subtitle: Signs(count: 200)))
                .Subtitle.ShouldBe(expected: Signs(count: 200));
        ShouldBreak(
                check: CheckOfSubtitle(subtitle: Signs(count: 201)),
                violations: Broken(field: LibraryField.Subtitle, kind: RuleKind.TooLong, limit: 200));
    }

    /// <summary>
    /// The dates of a custom item are stored as they were given: both, one of them or none, in the order of time. None
    /// is made up for a missing one.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData(null, null)]
    [InlineData("2021", null)]
    [InlineData(null, "2016-06")]
    [InlineData("2021-03", "2021-03")]
    [InlineData("2021-03", "2021")]
    [InlineData("2021", "2021-01")]
    [InlineData("1900", "2100-12")]
    public void CheckCustomItem_DatesInOrderOrMissing_AreStoredAsGiven(string? start, string? end)
    {
        CustomItemValues values = Accepted(check: CheckOfDates(start: start, end: end));

        values.Start?.ToString().ShouldBe(expected: start);
        (values.Start is null).ShouldBe(expected: start is null);
        values.End?.ToString().ShouldBe(expected: end);
        (values.End is null).ShouldBe(expected: end is null);
    }

    /// <summary>An end before the start is refused on the end.</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData("2020", "2019")]
    [InlineData("2021-03", "2021-02")]
    [InlineData("2021", "2020-12")]
    public void CheckCustomItem_EndBeforeItsStart_IsInvalidOnTheEnd(string start, string end)
    {
        ShouldBreak(
                check: CheckOfDates(start: start, end: end),
                violations: Broken(field: LibraryField.End, kind: RuleKind.Invalid));
    }

    /// <summary>A date out of the years a date can have, or in another form, is refused on its own field.</summary>
    /// <param name="date">The date.</param>
    [Theory]
    [InlineData("1899")]
    [InlineData("2101")]
    [InlineData("2021-13")]
    public void CheckCustomItem_NoDate_IsInvalidOnItsField(string date)
    {
        ShouldBreak(
                check: CheckOfDates(start: date, end: null),
                violations: Broken(field: LibraryField.Start, kind: RuleKind.Invalid));
        ShouldBreak(
                check: CheckOfDates(start: null, end: date),
                violations: Broken(field: LibraryField.End, kind: RuleKind.Invalid));
    }

    /// <summary>
    /// The text of a custom item has at most 2000 signs, 80 runs, and 4000 signs with its addresses. A text of exactly
    /// the limit is stored, and one more is refused with the limit.
    /// </summary>
    [Fact]
    public void CheckCustomItem_TextOverALimit_IsTooLong()
    {
        TextRun[] runs =
        [
            .. Enumerable.Range(start: 0, count: 81)
                    .Select(selector: index => new TextRun(text: "a", isBold: index % 2 == 0, link: null)),
        ];
        TextRun[] links = [.. "abcd".Select(selector: sign => LinkRun(sign: sign, length: 999))];

        ShouldStoreText(runs: [Run(text: Signs(count: 2000))]);
        ShouldStoreText(runs: runs[..80]);
        ShouldStoreText(runs: links);
        ShouldBreak(
                check: CheckOfText(runs: [Run(text: Signs(count: 2001))]),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 2000));
        ShouldBreak(
                check: CheckOfText(runs: runs),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 80));
        ShouldBreak(
                check: CheckOfText(runs: [.. links, Run(text: "x")]),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 4000));
    }

    /// <summary>A wrong or too long address in the text names the link, and a missing run names the text.</summary>
    [Fact]
    public void CheckCustomItem_WrongLinkOrMissingRun_IsRefused()
    {
        ShouldStoreText(runs: [LinkRun(sign: 'a', length: 1000)]);
        ShouldBreak(
                check: CheckOfText(runs: [LinkRun(sign: 'a', length: 1001)]),
                violations: Broken(field: LibraryField.TextLink, kind: RuleKind.TooLong, limit: 1000));
        ShouldBreak(
                check: CheckOfText(runs: [new TextRun(text: "site", isBold: false, link: "ftp://example.test")]),
                violations: Broken(field: LibraryField.TextLink, kind: RuleKind.Invalid));
        ShouldBreak(
                check: CheckOfText(runs: [Run(text: "Led"), null]),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.Invalid));
    }

    /// <summary>Every broken field of a custom item is told, in the order of the fields.</summary>
    [Fact]
    public void CheckCustomItem_EveryFieldWrong_NamesAllInTheirOrder()
    {
        ShouldBreak(
                check: CustomItemValues.Check(
                        title: null,
                        subtitle: "\u0000",
                        start: "soon",
                        end: "later",
                        runs: [Run(text: "\u0000")]),
                violations:
                [
                    Broken(field: LibraryField.Title, kind: RuleKind.Required),
                    Broken(field: LibraryField.Subtitle, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.Start, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.End, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.Text, kind: RuleKind.Invalid),
                ]);
    }

    /// <summary>
    /// A new parent is complete without a child. Two with the same name are two, each with a list of its own.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void AddParent_TheSameTwice_MakesTwoEmptyOnes(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        ItemSeed seed = NewSeed();

        LibraryItem first = Add(library: library, kind: kind, parentId: null, seed: seed, name: "Tools")
                .Item.ShouldNotBeNull();
        LibraryItem second = AddParent(library: library, kind: kind, name: "Tools");

        ShouldBeNew(item: first, kind: kind, seed: seed, parentId: null);
        NameOf(item: first).ShouldBe(expected: "Tools");
        second.Id.ShouldNotBe(expected: first.Id);
        library.ListOf<LibraryItem>(parentId: null).ShouldBe(expected: [first, second]);
        ChildrenOf(library: library, parent: first).ShouldBeEmpty();
        ChildrenOf(library: library, parent: second).ShouldBeEmpty();
    }

    /// <summary>
    /// A child stands under the parent it was added to and has its owner. The same child twice, side by side or under
    /// another parent, is another item with another id.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void AddChild_TheSameThreeTimes_MakesThreeItems(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem twin = AddParent(library: library, kind: kind, name: "Tools");
        ItemSeed seed = NewSeed();

        LibraryItem first = Add(
                library: library,
                kind: ChildKindOf(parent: kind),
                parentId: parent.Id,
                seed: seed,
                name: "Git").Item.ShouldNotBeNull();
        LibraryItem second = AddChild(library: library, parent: parent, name: "Git");
        LibraryItem third = AddChild(library: library, parent: twin, name: "Git");

        ShouldBeNew(item: first, kind: ChildKindOf(parent: kind), seed: seed, parentId: parent.Id);
        NameOf(item: first).ShouldBe(expected: "Git");
        NameOf(item: second).ShouldBe(expected: "Git");
        new[] { first.Id, second.Id, third.Id }.ShouldBeUnique();
        ChildrenOf(library: library, parent: parent).ShouldBe(expected: [first, second]);
        ChildrenOf(library: library, parent: twin).ShouldBe(expected: [third]);
    }

    /// <summary>
    /// A child stands under its own kind of parent only. Under any other item, a deleted parent or nothing it is not
    /// found.
    /// </summary>
    /// <param name="parent">The kind of the parent that the child needs.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void AddChild_UnderAnythingElse_AnswersNotFound(LibraryItemKind parent)
    {
        UserLibrary library = NewLibrary();
        LibraryItem own = AddParent(library: library, kind: parent, name: "Tools");
        LibraryItem child = AddChild(library: library, parent: own, name: "Git");
        LibraryItem deleted = AddParent(library: library, kind: parent, name: "Old");
        Delete(library: library, item: deleted).ShouldBe(expected: LibraryChangeOutcome.Done);
        LibraryItem other = AddParent(library: library, kind: OtherParent(kind: parent), name: "Other");
        Job job = AddJob(library: library);
        Guid[] wrong = [child.Id, deleted.Id, other.Id, job.Id, NewSeed().Id];

        foreach (Guid parentId in wrong)
        {
            LibraryChangeResult result = Add(
                    library: library,
                    kind: ChildKindOf(parent: parent),
                    parentId: parentId,
                    seed: NewSeed(),
                    name: "Git");

            result.Outcome.ShouldBe(expected: LibraryChangeOutcome.NotFound);
            result.Item.ShouldBeNull();
        }

        ChildrenOf(library: library, parent: own).ShouldBe(expected: [child]);
        ChildrenOf(library: library, parent: other).ShouldBeEmpty();
    }

    /// <summary>
    /// Another name raises the version of the item once, and the name it has changes nothing. Neither the parent nor
    /// the child changes with the other.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void EditName_ParentAndChild_RaisesOnlyItsOwnVersion(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem child = AddChild(library: library, parent: parent, name: "Git");

        EditName(library: library, item: parent, name: "Databases").ShouldBeTrue();
        EditName(library: library, item: parent, name: " Databases ").ShouldBeFalse();
        EditName(library: library, item: child, name: "  Git ").ShouldBeFalse();

        NameOf(item: parent).ShouldBe(expected: "Databases");
        parent.Version.ShouldBe(expected: 2);
        child.Version.ShouldBe(expected: 1);
        EditName(library: library, item: child, name: "git").ShouldBeTrue();
        NameOf(item: child).ShouldBe(expected: "git");
        child.Version.ShouldBe(expected: 2);
        child.ParentId.ShouldBe(expected: parent.Id);
        parent.Version.ShouldBe(expected: 2);
    }

    /// <summary>
    /// Each field of a custom item counts as a change, also when an optional one is taken away: the version is raised
    /// once, and the same values again change nothing.
    /// </summary>
    /// <param name="title">The title.</param>
    /// <param name="subtitle">The subtitle, or nothing.</param>
    /// <param name="start">The start, or nothing.</param>
    /// <param name="end">The end, or nothing.</param>
    /// <param name="text">The text, or nothing.</param>
    [Theory]
    [InlineData("Translator", "Example Society", "2019-02", "2021", "Helped")]
    [InlineData("Volunteer", "Example Club", "2019-02", "2021", "Helped")]
    [InlineData("Volunteer", null, "2019-02", "2021", "Helped")]
    [InlineData("Volunteer", "Example Society", "2019", "2021", "Helped")]
    [InlineData("Volunteer", "Example Society", null, "2021", "Helped")]
    [InlineData("Volunteer", "Example Society", "2019-02", "2022", "Helped")]
    [InlineData("Volunteer", "Example Society", "2019-02", null, "Helped")]
    [InlineData("Volunteer", "Example Society", "2019-02", "2021", "Led")]
    [InlineData("Volunteer", "Example Society", "2019-02", "2021", null)]
    public void EditCustomItem_OneField_RaisesTheVersionOnce(
            string title,
            string? subtitle,
            string? start,
            string? end,
            string? text)
    {
        UserLibrary library = NewLibrary();
        LibraryItem section = AddParent(library: library, kind: LibraryItemKind.CustomSection, name: "Other");
        CustomItemValues values = Accepted(check: CustomItemValues.Check(
                title: "Volunteer",
                subtitle: "Example Society",
                start: "2019-02",
                end: "2021",
                runs: RunsOf(text: "Helped")));
        CustomItem item = library.Add(parentId: section.Id, seed: NewSeed(), values: values)
                .Item.ShouldBeOfType<CustomItem>();
        CustomItemValues changed = Accepted(check: CustomItemValues.Check(
                title: title,
                subtitle: subtitle,
                start: start,
                end: end,
                runs: RunsOf(text: text)));

        library.Edit(id: item.Id, version: 1, values: values).HasChanged.ShouldBeFalse();
        library.Edit(id: item.Id, version: 1, values: changed).HasChanged.ShouldBeTrue();
        library.Edit(id: item.Id, version: 2, values: changed).HasChanged.ShouldBeFalse();

        item.Version.ShouldBe(expected: 2);
        item.Title.ShouldBe(expected: title);
        item.Subtitle.ShouldBe(expected: subtitle);
        item.Start.ShouldBe(expected: changed.Start);
        item.End.ShouldBe(expected: changed.End);
        item.Text.ShouldBe(expected: changed.Text);
        library.Edit(id: item.Id, version: 2, values: values).HasChanged.ShouldBeTrue();
        item.Version.ShouldBe(expected: 3);
    }

    /// <summary>
    /// The children of one parent take the order their user gives them, and those of another stay where they are. A new
    /// child stands at the end, and an order that leaves one out or names a child of another parent changes nothing.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void OrderChildren_NewOrder_MovesOnlyThoseOfTheParent(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem other = AddParent(library: library, kind: kind, name: "Other");
        LibraryItem[] children = AddChildren(library: library, parent: parent, count: 3);
        LibraryItem[] others = AddChildren(library: library, parent: other, count: 2);
        int[] positions = [.. others.Select(selector: item => item.Position)];

        OrderChildren(library: library, parent: parent, children: [children[2], children[0], children[1]])
                .ShouldBe(expected: LibraryChangeOutcome.Done);
        LibraryItem added = AddChild(library: library, parent: parent, name: "Git");

        LibraryItem[] expected = [children[2], children[0], children[1], added];
        ChildrenOf(library: library, parent: parent).ShouldBe(expected: expected);
        OrderChildren(library: library, parent: parent, children: children)
                .ShouldBe(expected: LibraryChangeOutcome.OrderChanged);
        OrderChildren(library: library, parent: parent, children: [.. children, others[0]])
                .ShouldBe(expected: LibraryChangeOutcome.NotFound);
        ChildrenOf(library: library, parent: parent).ShouldBe(expected: expected);
        ChildrenOf(library: library, parent: other).ShouldBe(expected: others);
        others.Select(selector: item => item.Position).ShouldBe(expected: positions);
        expected.ShouldAllBe(elementPredicate: item => item.Version == 1);
    }

    /// <summary>
    /// The groups, and the sections, take the order their user gives them. The children go with their parent.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void OrderParents_NewOrder_KeepsTheirChildren(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem first = AddParent(library: library, kind: kind, name: "First");
        LibraryItem second = AddParent(library: library, kind: kind, name: "Second");
        LibraryItem child = AddChild(library: library, parent: first, name: "Git");

        LibraryChangeResult result = kind is LibraryItemKind.SkillGroup
                ? library.Order<SkillGroup>(parentId: null, ids: [second.Id, first.Id])
                : library.Order<CustomSection>(parentId: null, ids: [second.Id, first.Id]);

        result.HasChanged.ShouldBeTrue();
        library.ListOf<LibraryItem>(parentId: null).ShouldBe(expected: [second, first]);
        ChildrenOf(library: library, parent: first).ShouldBe(expected: [child]);
        ChildrenOf(library: library, parent: second).ShouldBeEmpty();
    }

    /// <summary>The last child of a parent can be deleted; the parent stays as it was and takes a new one.</summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void DeleteChild_TheLastOne_LeavesTheEmptyParent(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem child = AddChild(library: library, parent: parent, name: "Git");

        Delete(library: library, item: child).ShouldBe(expected: LibraryChangeOutcome.Done);

        child.DeletedAt.ShouldBe(expected: _deletedAt);
        ChildrenOf(library: library, parent: parent).ShouldBeEmpty();
        library.ListOf<LibraryItem>(parentId: null).ShouldBe(expected: [parent]);
        parent.DeletedAt.ShouldBeNull();
        parent.Version.ShouldBe(expected: 1);
        LibraryItem next = AddChild(library: library, parent: parent, name: "Git");
        ChildrenOf(library: library, parent: parent).ShouldBe(expected: [next]);
    }

    /// <summary>
    /// A deleted parent takes its children with it: all are marked with one moment and no version is raised. Another
    /// parent with the same name keeps its own.
    /// </summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void DeleteParent_WithChildren_MarksOnlyItsOwn(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem other = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem[] children = AddChildren(library: library, parent: parent, count: 2);
        LibraryItem[] kept = AddChildren(library: library, parent: other, count: 2);

        Delete(library: library, item: parent).ShouldBe(expected: LibraryChangeOutcome.Done);

        LibraryItem[] deleted = [parent, .. children];
        deleted.ShouldAllBe(elementPredicate: item => item.DeletedAt == _deletedAt && item.Version == 1);
        other.DeletedAt.ShouldBeNull();
        kept.ShouldAllBe(elementPredicate: item => item.DeletedAt == null);
        library.ListOf<LibraryItem>(parentId: null).ShouldBe(expected: [other]);
        ChildrenOf(library: library, parent: parent).ShouldBeEmpty();
        ChildrenOf(library: library, parent: other).ShouldBe(expected: kept);
    }

    /// <summary>The children of one parent are 200 at most, and another parent still takes one then.</summary>
    /// <param name="kind">The kind of the parent.</param>
    [Theory]
    [InlineData(LibraryItemKind.SkillGroup)]
    [InlineData(LibraryItemKind.CustomSection)]
    public void AddChild_ParentWith200_AnswersListFull(LibraryItemKind kind)
    {
        UserLibrary library = NewLibrary();
        LibraryItem parent = AddParent(library: library, kind: kind, name: "Tools");
        LibraryItem other = AddParent(library: library, kind: kind, name: "Other");
        LibraryItem[] children = AddChildren(library: library, parent: parent, count: 200);

        LibraryChangeResult result = Add(
                library: library,
                kind: ChildKindOf(parent: kind),
                parentId: parent.Id,
                seed: NewSeed(),
                name: "Git");

        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.ListFull);
        ChildrenOf(library: library, parent: parent).ShouldBe(expected: children);
        AddChild(library: library, parent: other, name: "Git").ParentId.ShouldBe(expected: other.Id);
    }

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _deletedAt = _createdAt.AddDays(days: 1);
    private static readonly Guid _accountId = Guid.CreateVersion7(timestamp: _createdAt);
    private static readonly string?[] _missing = [null, string.Empty, " \t\n"];

    private static UserLibrary NewLibrary()
    {
        return new UserLibrary(accountId: _accountId, profile: null, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static LibraryItemKind ChildKindOf(LibraryItemKind parent)
    {
        return parent is LibraryItemKind.SkillGroup ? LibraryItemKind.Skill : LibraryItemKind.CustomItem;
    }

    private static LibraryItemKind OtherParent(LibraryItemKind kind)
    {
        return kind is LibraryItemKind.SkillGroup ? LibraryItemKind.CustomSection : LibraryItemKind.SkillGroup;
    }

    private static LibraryField NameFieldOf(LibraryItemKind kind)
    {
        return kind is LibraryItemKind.SkillGroup or LibraryItemKind.Skill ? LibraryField.Name : LibraryField.Title;
    }

    private static string NameOf(LibraryItem item)
    {
        return item switch
        {
            SkillGroup group => group.Name,
            Skill skill => skill.Name,
            CustomSection section => section.Title,
            CustomItem customItem => customItem.Title,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(item)),
        };
    }

    private static IReadOnlyList<RuleViolation> ViolationsOfName(LibraryItemKind kind, string? name)
    {
        return kind switch
        {
            LibraryItemKind.SkillGroup => SkillGroupValues.Check(name: name).Violations,
            LibraryItemKind.Skill => SkillValues.Check(name: name).Violations,
            LibraryItemKind.CustomSection => CustomSectionValues.Check(title: name).Violations,
            LibraryItemKind.CustomItem => CheckOfTitle(title: name).Violations,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    private static Checked<CustomItemValues> CheckOfTitle(string? title)
    {
        return CustomItemValues.Check(title: title, subtitle: null, start: null, end: null, runs: null);
    }

    private static Checked<CustomItemValues> CheckOfSubtitle(string? subtitle)
    {
        return CustomItemValues.Check(title: "Volunteer", subtitle: subtitle, start: null, end: null, runs: null);
    }

    private static Checked<CustomItemValues> CheckOfDates(string? start, string? end)
    {
        return CustomItemValues.Check(title: "Volunteer", subtitle: null, start: start, end: end, runs: null);
    }

    private static Checked<CustomItemValues> CheckOfText(IReadOnlyList<TextRun?> runs)
    {
        return CustomItemValues.Check(title: "Volunteer", subtitle: null, start: null, end: null, runs: runs);
    }

    private static TextRun[]? RunsOf(string? text)
    {
        return text is null ? null : [Run(text: text)];
    }

    private static TextRun Run(string text)
    {
        return new TextRun(text: text, isBold: false, link: null);
    }

    private static TextRun LinkRun(char sign, int length)
    {
        return new TextRun(
                text: $"{sign}",
                isBold: false,
                link: "https://example.test/".PadRight(totalWidth: length, paddingChar: sign));
    }

    private static string Signs(int count)
    {
        return new string(c: 'a', count: count);
    }

    /// <summary>Adds an item of one of the four kinds, a child under the parent that is named.</summary>
    private static LibraryChangeResult Add(
            UserLibrary library,
            LibraryItemKind kind,
            Guid? parentId,
            ItemSeed seed,
            string name)
    {
        return kind switch
        {
            LibraryItemKind.SkillGroup => library.Add(
                    seed: seed,
                    values: Accepted(check: SkillGroupValues.Check(name: name))),
            LibraryItemKind.Skill => library.Add(
                    parentId: parentId.ShouldNotBeNull(),
                    seed: seed,
                    values: Accepted(check: SkillValues.Check(name: name))),
            LibraryItemKind.CustomSection => library.Add(
                    seed: seed,
                    values: Accepted(check: CustomSectionValues.Check(title: name))),
            LibraryItemKind.CustomItem => library.Add(
                    parentId: parentId.ShouldNotBeNull(),
                    seed: seed,
                    values: Accepted(check: CheckOfTitle(title: name))),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    private static LibraryItem AddParent(UserLibrary library, LibraryItemKind kind, string name)
    {
        return Add(library: library, kind: kind, parentId: null, seed: NewSeed(), name: name).Item.ShouldNotBeNull();
    }

    private static LibraryItem AddChild(UserLibrary library, LibraryItem parent, string name)
    {
        return Add(
                library: library,
                kind: ChildKindOf(parent: parent.Kind),
                parentId: parent.Id,
                seed: NewSeed(),
                name: name).Item.ShouldNotBeNull();
    }

    private static LibraryItem[] AddChildren(UserLibrary library, LibraryItem parent, int count)
    {
        return
        [
            .. Enumerable.Range(start: 0, count: count)
                    .Select(selector: _ => AddChild(library: library, parent: parent, name: "Git")),
        ];
    }

    private static Job AddJob(UserLibrary library)
    {
        return library.AddJob(
                jobSeed: NewSeed(),
                jobValues: Accepted(check: JobValues.Check(company: "Example Ltd", description: null)),
                roleSeed: NewSeed(),
                roleValues: Accepted(check: RoleValues.Check(
                        title: "Engineer",
                        start: "2020",
                        end: null,
                        location: null))).Item.ShouldBeOfType<Job>();
    }

    private static bool EditName(UserLibrary library, LibraryItem item, string name)
    {
        LibraryChangeResult result = item switch
        {
            SkillGroup => library.Edit(
                    id: item.Id,
                    version: item.Version,
                    values: Accepted(check: SkillGroupValues.Check(name: name))),
            Skill => library.Edit(
                    id: item.Id,
                    version: item.Version,
                    values: Accepted(check: SkillValues.Check(name: name))),
            CustomSection => library.Edit(
                    id: item.Id,
                    version: item.Version,
                    values: Accepted(check: CustomSectionValues.Check(title: name))),
            CustomItem => library.Edit(
                    id: item.Id,
                    version: item.Version,
                    values: Accepted(check: CheckOfTitle(title: name))),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(item)),
        };
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        return result.HasChanged;
    }

    private static IReadOnlyList<LibraryItem> ChildrenOf(UserLibrary library, LibraryItem parent)
    {
        return parent is SkillGroup
                ? library.ListOf<Skill>(parentId: parent.Id)
                : library.ListOf<CustomItem>(parentId: parent.Id);
    }

    private static LibraryChangeOutcome OrderChildren(UserLibrary library, LibraryItem parent, LibraryItem[] children)
    {
        Guid[] ids = [.. children.Select(selector: item => item.Id)];
        LibraryChangeResult result = parent is SkillGroup
                ? library.Order<Skill>(parentId: parent.Id, ids: ids)
                : library.Order<CustomItem>(parentId: parent.Id, ids: ids);
        return result.Outcome;
    }

    private static LibraryChangeOutcome Delete(UserLibrary library, LibraryItem item)
    {
        LibraryChangeResult result = item switch
        {
            SkillGroup => library.Delete<SkillGroup>(id: item.Id, version: item.Version, deletedAt: _deletedAt),
            Skill => library.Delete<Skill>(id: item.Id, version: item.Version, deletedAt: _deletedAt),
            CustomSection => library.Delete<CustomSection>(
                    id: item.Id,
                    version: item.Version,
                    deletedAt: _deletedAt),
            CustomItem => library.Delete<CustomItem>(id: item.Id, version: item.Version, deletedAt: _deletedAt),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(item)),
        };
        return result.Outcome;
    }

    private static RuleViolation Broken(LibraryField field, RuleKind kind, int? limit = null)
    {
        return new RuleViolation(field: field, kind: kind, limit: limit);
    }

    private static T Accepted<T>(Checked<T> check)
            where T : class
    {
        check.Violations.ShouldBeEmpty();
        return check.Values.ShouldNotBeNull();
    }

    private static void ShouldStoreText(TextRun[] runs)
    {
        Accepted(check: CheckOfText(runs: runs)).Text.ShouldNotBeNull().Runs.ShouldBe(expected: runs);
    }

    private static void ShouldBreak(
            Checked<CustomItemValues> check,
            params IReadOnlyList<RuleViolation> violations)
    {
        check.Violations.ShouldBe(expected: violations);
        check.Values.ShouldBeNull();
    }

    private static void ShouldBeNew(LibraryItem item, LibraryItemKind kind, ItemSeed seed, Guid? parentId)
    {
        item.Kind.ShouldBe(expected: kind);
        item.Id.ShouldBe(expected: seed.Id);
        item.CreatedAt.ShouldBe(expected: seed.CreatedAt);
        item.AccountId.ShouldBe(expected: _accountId);
        item.ParentId.ShouldBe(expected: parentId);
        item.Version.ShouldBe(expected: 1);
        item.DeletedAt.ShouldBeNull();
    }
}
