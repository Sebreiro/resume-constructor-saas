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
