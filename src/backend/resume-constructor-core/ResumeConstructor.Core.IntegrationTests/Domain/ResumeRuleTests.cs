using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the rules of a resume, called directly: its name, what each change does, and every refusal, which leaves
/// the resume as it was.
/// </summary>
public sealed class ResumeRuleTests
{
    /// <summary>The numbers of the fixed sections are stored, so none of them ever changes.</summary>
    [Fact]
    public void FixedSection_StoredNumbers_AreThePinnedOnes()
    {
        Enum.GetValues<FixedSection>()
                .Select(selector: section => $"{(int)section} {section}")
                .ShouldBe(expected:
                [
                    "0 Unknown",
                    "1 Summaries",
                    "2 WorkExperience",
                    "3 Education",
                    "4 Skills",
                    "5 Languages",
                    "6 Projects",
                    "7 Certifications",
                ]);
    }

    /// <summary>The bounds are 200 resumes, names of 200 signs, 500 ticks, 200 items and 207 sections.</summary>
    [Fact]
    public void ResumeLimits_All_AreTheSettledOnes()
    {
        int[] bounds =
        [
            ResumeLimits.MaxResumes,
            ResumeLimits.MaxNameLength,
            ResumeLimits.MaxItemsInTick,
            ResumeLimits.MaxItemsInOrder,
            ResumeLimits.MaxSectionsInOrder,
        ];

        bounds.ShouldBe(expected: [200, 200, 500, 200, 207]);
        ResumeLimits.MaxSectionsInOrder.ShouldBe(expected: _fixedSections.Length + LibraryLimits.MaxItemsInList);
    }

    /// <summary>
    /// A row names its item or its section by an id or a number, and has no field for a text, a date or a name.
    /// </summary>
    [Fact]
    public void Rows_TheirFields_HoldNothingOfTheLibraryButTheId()
    {
        NamesOfFields<ResumeItem>()
                .ShouldBe(expected: ["AccountId", "Id", "IsShown", "ItemId", "Position", "ResumeId"]);
        NamesOfFields<ResumeSection>().ShouldBe(expected: ["AccountId", "Id", "Position", "ResumeId", "Section"]);
    }

    /// <summary>A name is stored on one line without the blanks around it.</summary>
    [Fact]
    public void CheckName_BlanksAroundIt_GivesTheCleanName()
    {
        NameOf(name: "  Backend roles ").Name.ShouldBe(expected: "Backend roles");
    }

    /// <summary>A name that is missing, empty or blank breaks the rule of a required field.</summary>
    /// <param name="name">The name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CheckName_NoName_IsRequired(string? name)
    {
        Checked<ResumeNameValues> check = ResumeNameValues.Check(name: name);

        check.IsAccepted.ShouldBeFalse();
        RuleViolation violation = check.Violations.ShouldHaveSingleItem();
        violation.Field.ShouldBe(expected: LibraryField.Name);
        violation.Kind.ShouldBe(expected: RuleKind.Required);
    }

    /// <summary>A name has at most 200 signs, counted after the blanks around it are gone.</summary>
    [Fact]
    public void CheckName_201Signs_IsTooLong()
    {
        string longest = "a".PadRight(totalWidth: 200, paddingChar: 'a');

        NameOf(name: $"  {longest}  ").Name.ShouldBe(expected: longest);
        RuleViolation violation = ResumeNameValues.Check(name: longest + "a").Violations.ShouldHaveSingleItem();
        violation.Field.ShouldBe(expected: LibraryField.Name);
        violation.Kind.ShouldBe(expected: RuleKind.TooLong);
        violation.Limit.ShouldBe(expected: 200);
    }

    /// <summary>A new resume has its name and version 1 and says nothing about any item and any section.</summary>
    [Fact]
    public void Create_RoomForOne_SaysNothingAboutAnyItem()
    {
        ItemSeed seed = NewSeed();

        ResumeChangeResult result = UserResume.Create(
                accountId: _accountId,
                seed: seed,
                values: NameOf(name: "Backend roles"),
                liveResumes: 199);

        ShouldBeDone(result: result, hasChanged: true);
        UserResume made = result.Resume.ShouldNotBeNull();
        made.Resume.AccountId.ShouldBe(expected: _accountId);
        made.Resume.Id.ShouldBe(expected: seed.Id);
        made.Resume.Name.ShouldBe(expected: "Backend roles");
        made.Resume.Version.ShouldBe(expected: 1);
        made.Resume.CreatedAt.ShouldBe(expected: seed.CreatedAt);
        made.Resume.DeletedAt.ShouldBeNull();
        made.Items.ShouldBeEmpty();
        made.Sections.ShouldBeEmpty();
        made.AddedItems.ShouldBeEmpty();
        made.AddedSections.ShouldBeEmpty();
    }

    /// <summary>An account has at most 200 resumes that are not deleted.</summary>
    [Fact]
    public void Create_200Resumes_AnswersListFull()
    {
        ResumeChangeResult result = UserResume.Create(
                accountId: _accountId,
                seed: NewSeed(),
                values: NameOf(name: "Backend roles"),
                liveResumes: 200);

        ShouldBeRefused(result: result, outcome: ResumeChangeOutcome.ListFull);
        result.Resume.ShouldBeNull();
    }

    /// <summary>Two resumes may have one name, and they stay two.</summary>
    [Fact]
    public void Create_ANameThatIsTaken_MakesASecondResume()
    {
        Resume first = NewResume();
        Resume second = NewResume();

        second.Name.ShouldBe(expected: first.Name);
        second.Id.ShouldNotBe(expected: first.Id);
    }

    /// <summary>A resume takes no resume of another account and no deleted one.</summary>
    [Fact]
    public void Constructor_AnotherAccountOrDeletedResume_Throws()
    {
        Resume resume = NewResume();

        Should.Throw<ArgumentException>(actual: () => Load(resume: resume, accountId: NewId()));
        resume.MarkDeleted(deletedAt: _deletedAt);
        Should.Throw<ArgumentException>(actual: () => Load(resume: resume));
    }

    /// <summary>A resume takes no row of another resume or another account, and no two rows about one.</summary>
    [Fact]
    public void Constructor_RowsThatAreNotItsOwn_Throws()
    {
        Resume resume = NewResume();
        Resume other = NewResume();
        Resume foreign = NewResume(accountId: NewId(), id: resume.Id);
        ResumeItem item = RowAbout(resume: resume, itemId: _bullet);
        ResumeSection section = PlaceOf(resume: resume, section: FixedSection.Skills);

        ShouldThrow(items: [RowAbout(resume: other, itemId: _bullet)], sections: []);
        ShouldThrow(items: [RowAbout(resume: foreign, itemId: _bullet)], sections: []);
        ShouldThrow(items: [item, RowAbout(resume: resume, itemId: _bullet)], sections: []);
        ShouldThrow(items: [], sections: [PlaceOf(resume: other, section: FixedSection.Skills)]);
        ShouldThrow(items: [], sections: [PlaceOf(resume: foreign, section: FixedSection.Skills)]);
        ShouldThrow(items: [], sections: [section, PlaceOf(resume: resume, section: FixedSection.Skills)]);
        Load(resume: resume, items: [item], sections: [section]).AddedItems.ShouldBeEmpty();

        void ShouldThrow(ResumeItem[] items, ResumeSection[] sections)
        {
            Should.Throw<ArgumentException>(
                    actual: () => Load(resume: resume, items: items, sections: sections));
        }
    }

    /// <summary>The first tick of an item makes its row, which has no place.</summary>
    [Fact]
    public void ShowItems_AnItemWithoutARow_MakesOneRowWithoutAPlace()
    {
        UserResume resume = Load(resume: NewResume());
        Guid rowId = NewId();

        ResumeChangeResult result = resume.ShowItems(isShown: true, itemIds: [_job], rowIds: [rowId]);

        ShouldBeDone(result: result, hasChanged: true);
        result.Resume.ShouldBeSameAs(expected: resume);
        ResumeItem row = resume.Items.ShouldHaveSingleItem();
        row.Id.ShouldBe(expected: rowId);
        row.AccountId.ShouldBe(expected: _accountId);
        row.ResumeId.ShouldBe(expected: resume.Resume.Id);
        row.ItemId.ShouldBe(expected: _job);
        row.IsShown.ShouldBe(expected: true);
        row.Position.ShouldBeNull();
        resume.AddedItems.ShouldBe(expected: [row]);
        resume.Sections.ShouldBeEmpty();
        resume.Resume.Version.ShouldBe(expected: 1);
    }

    /// <summary>The word a resume has is done and changes nothing, and its opposite goes into the same row.</summary>
    [Fact]
    public void ShowItems_ASecondTime_KeepsTheOneRow()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: true, itemIds: [_job]);
        ResumeItem row = resume.Items.ShouldHaveSingleItem();

        ShouldBeDone(result: Show(resume: resume, isShown: true, itemIds: [_job]), hasChanged: false);
        row.IsShown.ShouldBe(expected: true);
        ShouldBeDone(result: Show(resume: resume, isShown: false, itemIds: [_job]), hasChanged: true);
        row.IsShown.ShouldBe(expected: false);
        ShouldBeDone(result: Show(resume: resume, isShown: false, itemIds: [_job]), hasChanged: false);
        resume.Items.ShouldBe(expected: [row]);
        resume.Resume.Version.ShouldBe(expected: 1);
    }

    /// <summary>An item that is named twice in one tick gets one row.</summary>
    [Fact]
    public void ShowItems_AnItemNamedTwice_MakesOneRow()
    {
        UserResume resume = Load(resume: NewResume());

        ShouldBeDone(result: Show(resume: resume, isShown: true, itemIds: [_job, _job]), hasChanged: true);

        resume.Items.ShouldHaveSingleItem().ItemId.ShouldBe(expected: _job);
    }

    /// <summary>Leaving out an item the resume had no word on is a word too: it is stored as false.</summary>
    [Fact]
    public void ShowItems_LeftOutWithoutARow_StoresTheWord()
    {
        UserResume resume = Load(resume: NewResume());

        ShouldBeDone(result: Show(resume: resume, isShown: false, itemIds: [_job]), hasChanged: true);

        resume.Items.ShouldHaveSingleItem().IsShown.ShouldBe(expected: false);
    }

    /// <summary>
    /// A bullet is put in although its role and its job have no word: the tick is stored as it was sent, for the
    /// bullet only.
    /// </summary>
    [Fact]
    public void ShowItems_ChildUnderAParentWithoutAWord_StoresOnlyTheChild()
    {
        UserResume resume = Load(resume: NewResume());

        ShouldBeDone(result: Show(resume: resume, isShown: true, itemIds: [_bullet]), hasChanged: true);

        ResumeItem row = resume.Items.ShouldHaveSingleItem();
        row.ItemId.ShouldBe(expected: _bullet);
        row.IsShown.ShouldBe(expected: true);
    }

    /// <summary>One id that the library does not have refuses the whole tick, also for the ids before it.</summary>
    [Fact]
    public void ShowItems_OneUnknownId_ChangesNothing()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: false, itemIds: [_job]);
        string[] before = StateOf(resume: resume);

        ResumeChangeResult result = Show(resume: resume, isShown: true, itemIds: [_job, _bullet, NewId()]);

        ShouldBeRefused(result: result, outcome: ResumeChangeOutcome.NotFound);
        result.Resume.ShouldBeSameAs(expected: resume);
        StateOf(resume: resume).ShouldBe(expected: before);
    }

    /// <summary>A row about an item that was deleted stays as it is, and the item cannot be named any more.</summary>
    [Fact]
    public void ShowItems_AnItemDeletedAfterItsTick_KeepsTheRowAndAnswersNotFound()
    {
        Resume stored = NewResume();
        ResumeItem row = RowAbout(resume: stored, itemId: NewId());
        row.Show(isShown: true);
        UserResume resume = Load(resume: stored, items: [row]);

        ShouldBeRefused(
                result: Show(resume: resume, isShown: false, itemIds: [row.ItemId]),
                outcome: ResumeChangeOutcome.NotFound);

        resume.Items.ShouldBe(expected: [row]);
        row.IsShown.ShouldBe(expected: true);
    }

    /// <summary>A change without an id for each row it can make is a fault of the caller and changes nothing.</summary>
    [Fact]
    public void ShowItems_TooFewRowIds_Throws()
    {
        UserResume resume = Load(resume: NewResume());

        Should.Throw<ArgumentException>(
                actual: () => resume.ShowItems(isShown: true, itemIds: [_job, _bullet], rowIds: [NewId()]));

        resume.Items.ShouldBeEmpty();
    }

    /// <summary>
    /// An order gives every item of the list its place from 1 on, also one without a row, and leaves every word as it
    /// was: an item that only got a place has none.
    /// </summary>
    [Fact]
    public void OrderItems_RolesOfAJob_GetPlacesAndKeepTheirWords()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: true, itemIds: [_role]);
        Show(resume: resume, isShown: false, itemIds: [_secondRole]);

        ResumeChangeResult result = Order(resume: resume, itemIds: [_thirdRole, _role, _secondRole]);

        ShouldBeDone(result: result, hasChanged: true);
        resume.Items.Count.ShouldBe(expected: 3);
        ShouldSay(resume: resume, itemId: _thirdRole, isShown: null, position: 1);
        ShouldSay(resume: resume, itemId: _role, isShown: true, position: 2);
        ShouldSay(resume: resume, itemId: _secondRole, isShown: false, position: 3);
        resume.AddedItems.Count.ShouldBe(expected: 3);
        resume.Sections.ShouldBeEmpty();
        resume.Resume.Version.ShouldBe(expected: 1);
    }

    /// <summary>The order a list has in the resume changes nothing, also for a list of one item.</summary>
    [Fact]
    public void OrderItems_TheSameOrderAgain_ChangesNothing()
    {
        UserResume resume = Load(resume: NewResume());

        ShouldBeDone(result: Order(resume: resume, itemIds: [_secondRole, _role, _thirdRole]), hasChanged: true);
        ShouldBeDone(result: Order(resume: resume, itemIds: [_secondRole, _role, _thirdRole]), hasChanged: false);
        ShouldBeDone(result: Order(resume: resume, itemIds: [_bullet]), hasChanged: true);
        ShouldBeDone(result: Order(resume: resume, itemIds: [_bullet]), hasChanged: false);
        ShouldSay(resume: resume, itemId: _bullet, isShown: null, position: 1);
        resume.Items.Count.ShouldBe(expected: 4);
    }

    /// <summary>Another order moves the rows that are there and makes none.</summary>
    [Fact]
    public void OrderItems_AnotherOrder_MovesTheSameRows()
    {
        UserResume resume = Load(resume: NewResume());
        Order(resume: resume, itemIds: [_role, _secondRole, _thirdRole]);
        Guid[] rows = [.. resume.Items.Select(selector: row => row.Id)];

        ShouldBeDone(result: Order(resume: resume, itemIds: [_secondRole, _role, _thirdRole]), hasChanged: true);

        resume.Items.Select(selector: row => row.Id).ShouldBe(expected: rows, ignoreOrder: true);
        ShouldSay(resume: resume, itemId: _secondRole, isShown: null, position: 1);
        ShouldSay(resume: resume, itemId: _role, isShown: null, position: 2);
        ShouldSay(resume: resume, itemId: _thirdRole, isShown: null, position: 3);
    }

    /// <summary>Every kind but the own sections is a list that can be ordered, under a parent or without one.</summary>
    /// <param name="kind">The kind of the items.</param>
    /// <param name="hasParent">Whether the items stand under another one.</param>
    [Theory]
    [InlineData(LibraryItemKind.Contact, false)]
    [InlineData(LibraryItemKind.Job, false)]
    [InlineData(LibraryItemKind.Role, true)]
    [InlineData(LibraryItemKind.Bullet, true)]
    [InlineData(LibraryItemKind.Summary, false)]
    [InlineData(LibraryItemKind.SkillGroup, false)]
    [InlineData(LibraryItemKind.Skill, true)]
    [InlineData(LibraryItemKind.Education, false)]
    [InlineData(LibraryItemKind.SpokenLanguage, false)]
    [InlineData(LibraryItemKind.Project, false)]
    [InlineData(LibraryItemKind.Certification, false)]
    [InlineData(LibraryItemKind.CustomItem, true)]
    public void OrderItems_AWholeListOfAKind_IsDone(LibraryItemKind kind, bool hasParent)
    {
        Guid? parentId = hasParent ? NewId() : null;
        Guid[] ids = NewIds(count: 2);
        UserResume resume = Load(
                resume: NewResume(),
                outline: [.. ids.Select(selector: id => new OutlineItem(id: id, kind: kind, parentId: parentId))]);

        ShouldBeDone(result: Order(resume: resume, itemIds: [ids[1], ids[0]]), hasChanged: true);

        ShouldSay(resume: resume, itemId: ids[1], isShown: null, position: 1);
        ShouldSay(resume: resume, itemId: ids[0], isShown: null, position: 2);
    }

    /// <summary>
    /// An item that was deleted in the library is no part of its list any more, and its row keeps its word and place.
    /// </summary>
    [Fact]
    public void OrderItems_ARowOfADeletedItem_StaysAsItWas()
    {
        Resume stored = NewResume();
        ResumeItem deleted = RowAbout(resume: stored, itemId: NewId());
        deleted.Show(isShown: true);
        deleted.MoveTo(position: 2);
        UserResume resume = Load(resume: stored, items: [deleted]);

        ShouldBeDone(result: Order(resume: resume, itemIds: [_thirdRole, _role, _secondRole]), hasChanged: true);

        deleted.IsShown.ShouldBe(expected: true);
        deleted.Position.ShouldBe(expected: 2);
    }

    /// <summary>
    /// The seven fixed sections and the own ones get places of one sequence: a fixed one in a row of its own, an own
    /// one in the row about the item, whose word stays.
    /// </summary>
    [Fact]
    public void OrderSections_FixedAndOwnOnesMixed_CountInOneSequence()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: true, itemIds: [_own]);

        ResumeChangeResult result = OrderSections(resume: resume, places: MixedOrder());

        ShouldBeDone(result: result, hasChanged: true);
        resume.Sections.OrderBy(keySelector: row => row.Position)
                .Select(selector: row => $"{row.Position} {row.Section}")
                .ShouldBe(expected:
                [
                    "1 Skills",
                    "3 WorkExperience",
                    "4 Summaries",
                    "5 Education",
                    "6 Languages",
                    "7 Projects",
                    "9 Certifications",
                ]);
        resume.Items.Count.ShouldBe(expected: 2);
        ShouldSay(resume: resume, itemId: _secondOwn, isShown: null, position: 2);
        ShouldSay(resume: resume, itemId: _own, isShown: true, position: 8);
        resume.Sections.ShouldAllBe(elementPredicate: row =>
                row.AccountId == _accountId && row.ResumeId == resume.Resume.Id);
        resume.AddedSections.ShouldBe(expected: resume.Sections, ignoreOrder: true);
        resume.Resume.Version.ShouldBe(expected: 1);
    }

    /// <summary>The order the sections have changes nothing, and another one moves the rows that are there.</summary>
    [Fact]
    public void OrderSections_ASecondTime_MovesTheSameRows()
    {
        UserResume resume = Load(resume: NewResume());
        OrderSections(resume: resume, places: MixedOrder());
        Guid[] rows = [.. resume.Sections.Select(selector: row => row.Id)];
        SectionPlace[] reversed = [.. MixedOrder().Reverse()];

        ShouldBeDone(result: OrderSections(resume: resume, places: MixedOrder()), hasChanged: false);
        ShouldBeDone(result: OrderSections(resume: resume, places: reversed), hasChanged: true);

        resume.Sections.Select(selector: row => row.Id).ShouldBe(expected: rows, ignoreOrder: true);
        resume.Items.Count.ShouldBe(expected: 2);
        resume.Sections.Single(predicate: row => row.Section is FixedSection.Certifications)
                .Position.ShouldBe(expected: 1);
        ShouldSay(resume: resume, itemId: _own, isShown: null, position: 2);
    }

    /// <summary>
    /// A library with 200 own sections has 207 to order. A section that is named twice, fixed or own, is refused,
    /// beside all others and in place of another one.
    /// </summary>
    [Fact]
    public void OrderSections_207Sections_NamesEachOnce()
    {
        Guid[] own = NewIds(count: LibraryLimits.MaxItemsInList);
        UserResume resume = Load(
                resume: NewResume(),
                outline:
                [
                    .. own.Select(selector: id => new OutlineItem(
                            id: id,
                            kind: LibraryItemKind.CustomSection,
                            parentId: null)),
                ]);
        SectionPlace[] all = [.. _fixedSections.Select(selector: Fixed), .. own.Select(selector: Own)];
        SectionPlace[][] refused =
        [
            [.. all, Fixed(section: FixedSection.Skills)],
            [.. all, Own(itemId: own[0])],
            [.. all[1..], Fixed(section: FixedSection.Skills)],
            [.. all[..^1], Own(itemId: own[0])],
        ];

        all.Length.ShouldBe(expected: ResumeLimits.MaxSectionsInOrder);
        foreach (SectionPlace[] places in refused)
        {
            ShouldBeRefused(
                    result: OrderSections(resume: resume, places: places),
                    outcome: ResumeChangeOutcome.OrderChanged);
        }

        ShouldBeDone(result: OrderSections(resume: resume, places: all), hasChanged: true);
        resume.Sections.Select(selector: row => row.Position)
                .Concat(second: resume.Items.Select(selector: row => row.Position))
                .Order()
                .ShouldBe(expected: Enumerable.Range(start: 1, count: 207).Select(selector: place => (int?)place));
    }

    /// <summary>An entry of an order of the sections names a section that exists.</summary>
    /// <param name="section">A value that is no section.</param>
    [Theory]
    [InlineData(FixedSection.Unknown)]
    [InlineData((FixedSection)8)]
    public void SectionPlace_NoSection_Throws(FixedSection section)
    {
        Should.Throw<ArgumentOutOfRangeException>(actual: () => SectionPlace.OfFixed(section: section));
    }

    /// <summary>An order without an id for each row it can make is a fault of the caller and changes nothing.</summary>
    [Fact]
    public void Orders_TooFewRowIds_Throw()
    {
        UserResume resume = Load(resume: NewResume());

        Should.Throw<ArgumentException>(actual: () => resume.OrderItems(itemIds: [_bullet], rowIds: []));
        Should.Throw<ArgumentException>(
                actual: () => resume.OrderSections(places: MixedOrder(), rowIds: NewIds(count: 8)));

        resume.Items.ShouldBeEmpty();
        resume.Sections.ShouldBeEmpty();
    }

    /// <summary>Another name raises the version by one, and the stored one changes nothing.</summary>
    [Fact]
    public void Rename_StoredVersion_RaisesItOnlyForAnotherName()
    {
        UserResume resume = Load(resume: NewResume());

        ShouldBeDone(
                result: resume.Rename(version: 1, values: NameOf(name: " Backend  roles ")),
                hasChanged: false);
        resume.Resume.Version.ShouldBe(expected: 1);
        ShouldBeDone(result: resume.Rename(version: 1, values: NameOf(name: "Tech lead")), hasChanged: true);
        resume.Resume.Name.ShouldBe(expected: "Tech lead");
        resume.Resume.Version.ShouldBe(expected: 2);
    }

    /// <summary>A change of a version the user did not see is refused, also a rename to the stored name.</summary>
    /// <param name="version">The version of the change; the resume has version 2.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(0)]
    public void RenameAndDelete_AnotherVersion_AnswerVersionChanged(int version)
    {
        UserResume resume = Load(resume: NewResume());
        resume.Rename(version: 1, values: NameOf(name: "Tech lead"));

        ResumeChangeResult[] results =
        [
            resume.Rename(version: version, values: NameOf(name: "Architect")),
            resume.Rename(version: version, values: NameOf(name: "Tech lead")),
            resume.Delete(version: version, deletedAt: _deletedAt),
        ];

        results.ShouldAllBe(elementPredicate: result => result.Outcome == ResumeChangeOutcome.VersionChanged);
        resume.Resume.Name.ShouldBe(expected: "Tech lead");
        resume.Resume.Version.ShouldBe(expected: 2);
        resume.Resume.DeletedAt.ShouldBeNull();
    }

    /// <summary>A deletion marks the resume once and keeps its rows and its version.</summary>
    [Fact]
    public void Delete_StoredVersion_MarksTheResumeOnce()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: true, itemIds: [_job]);

        ShouldBeDone(result: resume.Delete(version: 1, deletedAt: _deletedAt), hasChanged: true);
        ShouldBeRefused(
                result: resume.Delete(version: 1, deletedAt: _deletedAt.AddDays(days: 1)),
                outcome: ResumeChangeOutcome.NotFound);
        ShouldBeRefused(
                result: resume.Rename(version: 1, values: NameOf(name: "Architect")),
                outcome: ResumeChangeOutcome.NotFound);

        resume.Resume.DeletedAt.ShouldBe(expected: _deletedAt);
        resume.Resume.Version.ShouldBe(expected: 1);
        resume.Items.Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Every refusal leaves the name, the version and every row as they were. An id that is not what it has to be is
    /// found before an order that is not whole, so an order with both faults is not found.
    /// </summary>
    [Fact]
    public void Changes_EveryRefusal_LeavesTheResumeAsItWas()
    {
        UserResume resume = Load(resume: NewResume());
        Show(resume: resume, isShown: true, itemIds: [_role, _own]);
        Order(resume: resume, itemIds: [_role, _secondRole, _thirdRole]);
        OrderSections(resume: resume, places: MixedOrder());
        string[] before = StateOf(resume: resume);
        SectionPlace[] all = MixedOrder();
        SectionPlace unknown = Own(itemId: NewId());
        SectionPlace[][] ordersOfNotAllSections =
        [
            [],
            all[1..],
            [all[0], .. all[2..]],
            [.. all, all[0]],
            [.. all, all[1]],
        ];
        SectionPlace[][] ordersOfNoSection =
        [
            [.. all, unknown],
            [all[0], unknown, .. all[2..]],
            [.. all, Own(itemId: _job)],
        ];

        ShouldBeRefusedWith(
                outcome: ResumeChangeOutcome.NotFound,
                results:
                [
                    Show(resume: resume, isShown: false, itemIds: [_role, NewId()]),
                    .. _ordersOfNoItem.Select(selector: ids => Order(resume: resume, itemIds: ids)),
                    .. ordersOfNoSection.Select(selector: places => OrderSections(resume: resume, places: places)),
                ]);
        ShouldBeRefusedWith(
                outcome: ResumeChangeOutcome.OrderChanged,
                results:
                [
                    .. _ordersOfNoWholeList.Select(selector: ids => Order(resume: resume, itemIds: ids)),
                    .. ordersOfNotAllSections.Select(selector: places => OrderSections(resume: resume, places: places)),
                ]);
        ShouldBeRefusedWith(
                outcome: ResumeChangeOutcome.VersionChanged,
                results:
                [
                    resume.Rename(version: 2, values: NameOf(name: "Architect")),
                    resume.Delete(version: 2, deletedAt: _deletedAt),
                ]);

        void ShouldBeRefusedWith(ResumeChangeOutcome outcome, ResumeChangeResult[] results)
        {
            results.ShouldAllBe(elementPredicate: result => result.Outcome == outcome && !result.HasChanged);
            StateOf(resume: resume).ShouldBe(expected: before);
        }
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
    private static readonly Guid _accountId = NewId();
    private static readonly Guid _job = NewId();
    private static readonly Guid _role = NewId();
    private static readonly Guid _bullet = NewId();
    private static readonly Guid _secondRole = NewId();
    private static readonly Guid _thirdRole = NewId();
    private static readonly Guid _otherJob = NewId();
    private static readonly Guid _otherRole = NewId();
    private static readonly Guid _own = NewId();
    private static readonly Guid _secondOwn = NewId();

    private static readonly FixedSection[] _fixedSections =
    [
        FixedSection.Summaries,
        FixedSection.WorkExperience,
        FixedSection.Education,
        FixedSection.Skills,
        FixedSection.Languages,
        FixedSection.Projects,
        FixedSection.Certifications,
    ];

    private static readonly OutlineItem[] _outline =
    [
        new(id: _job, kind: LibraryItemKind.Job, parentId: null),
        new(id: _role, kind: LibraryItemKind.Role, parentId: _job),
        new(id: _bullet, kind: LibraryItemKind.Bullet, parentId: _role),
        new(id: _secondRole, kind: LibraryItemKind.Role, parentId: _job),
        new(id: _thirdRole, kind: LibraryItemKind.Role, parentId: _job),
        new(id: _otherJob, kind: LibraryItemKind.Job, parentId: null),
        new(id: _otherRole, kind: LibraryItemKind.Role, parentId: _otherJob),
        new(id: _own, kind: LibraryItemKind.CustomSection, parentId: null),
        new(id: _secondOwn, kind: LibraryItemKind.CustomSection, parentId: null),
    ];

    private static readonly Guid[][] _ordersOfNoWholeList =
    [
        [],
        [_thirdRole, _role],
        [_thirdRole, _role, _role],
        [_thirdRole, _secondRole, _role, _role],
        [_thirdRole, _secondRole, _role, _otherRole],
        [_thirdRole, _secondRole, _role, _job],
    ];

    private static readonly Guid[][] _ordersOfNoItem =
    [
        [_thirdRole, _secondRole, _role, NewId()],
        [NewId(), _role],
        [_own],
        [_secondOwn, _own],
        [_thirdRole, _secondRole, _role, _own],
    ];

    private static Guid NewId()
    {
        return Guid.CreateVersion7(timestamp: _createdAt);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: NewId(), createdAt: _createdAt);
    }

    private static ResumeNameValues NameOf(string name)
    {
        return ResumeNameValues.Check(name: name).Values.ShouldNotBeNull();
    }

    private static Resume NewResume(Guid? accountId = null, Guid? id = null)
    {
        return new Resume(
                seed: new ItemSeed(id: id ?? NewId(), createdAt: _createdAt),
                accountId: accountId ?? _accountId,
                values: NameOf(name: "Backend roles"));
    }

    private static ResumeItem RowAbout(Resume resume, Guid itemId)
    {
        return new ResumeItem(id: NewId(), resume: resume, itemId: itemId);
    }

    private static ResumeSection PlaceOf(Resume resume, FixedSection section)
    {
        return new ResumeSection(id: NewId(), resume: resume, section: section);
    }

    private static UserResume Load(
            Resume resume,
            ResumeItem[]? items = null,
            ResumeSection[]? sections = null,
            OutlineItem[]? outline = null,
            Guid? accountId = null)
    {
        return new UserResume(
                accountId: accountId ?? _accountId,
                resume: resume,
                items: items ?? [],
                sections: sections ?? [],
                outline: outline ?? _outline);
    }

    private static Guid[] NewIds(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: _ => NewId())];
    }

    private static ResumeChangeResult Show(UserResume resume, bool isShown, Guid[] itemIds)
    {
        return resume.ShowItems(isShown: isShown, itemIds: itemIds, rowIds: NewIds(count: itemIds.Length));
    }

    private static ResumeChangeResult Order(UserResume resume, Guid[] itemIds)
    {
        return resume.OrderItems(itemIds: itemIds, rowIds: NewIds(count: itemIds.Length));
    }

    private static ResumeChangeResult OrderSections(UserResume resume, SectionPlace[] places)
    {
        return resume.OrderSections(places: places, rowIds: NewIds(count: places.Length));
    }

    private static SectionPlace Fixed(FixedSection section)
    {
        return SectionPlace.OfFixed(section: section);
    }

    private static SectionPlace Own(Guid itemId)
    {
        return SectionPlace.OfOwn(itemId: itemId);
    }

    /// <summary>Gives every section of the outline once, the own ones between the fixed ones.</summary>
    private static SectionPlace[] MixedOrder()
    {
        return
        [
            Fixed(section: FixedSection.Skills),
            Own(itemId: _secondOwn),
            Fixed(section: FixedSection.WorkExperience),
            Fixed(section: FixedSection.Summaries),
            Fixed(section: FixedSection.Education),
            Fixed(section: FixedSection.Languages),
            Fixed(section: FixedSection.Projects),
            Own(itemId: _own),
            Fixed(section: FixedSection.Certifications),
        ];
    }

    private static void ShouldSay(UserResume resume, Guid itemId, bool? isShown, int? position)
    {
        ResumeItem row = resume.Items.Single(predicate: item => item.ItemId == itemId);
        row.IsShown.ShouldBe(expected: isShown);
        row.Position.ShouldBe(expected: position);
    }

    private static string[] NamesOfFields<TRow>()
    {
        return
        [
            .. typeof(TRow).GetProperties()
                    .Select(selector: property => property.Name)
                    .Order(comparer: StringComparer.Ordinal),
        ];
    }

    /// <summary>Writes down everything a resume holds, so that two moments of it can be compared.</summary>
    private static string[] StateOf(UserResume resume)
    {
        IEnumerable<string> items = resume.Items
                .Select(selector: row => $"item {row.Id} {row.ItemId} {row.IsShown} {row.Position}");
        IEnumerable<string> sections = resume.Sections
                .Select(selector: row => $"section {row.Id} {row.Section} {row.Position}");
        return
        [
            $"{resume.Resume.Name} {resume.Resume.Version} {resume.Resume.DeletedAt}",
            .. items.Concat(second: sections).Order(comparer: StringComparer.Ordinal),
        ];
    }

    private static void ShouldBeDone(ResumeChangeResult result, bool hasChanged)
    {
        result.Outcome.ShouldBe(expected: ResumeChangeOutcome.Done);
        result.HasChanged.ShouldBe(expected: hasChanged);
    }

    private static void ShouldBeRefused(ResumeChangeResult result, ResumeChangeOutcome outcome)
    {
        result.Outcome.ShouldBe(expected: outcome);
        result.HasChanged.ShouldBeFalse();
    }
}
