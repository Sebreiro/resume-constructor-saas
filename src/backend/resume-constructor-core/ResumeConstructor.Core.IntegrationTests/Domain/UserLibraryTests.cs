using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the changes of a library, called directly: what each change does, and every refusal, which leaves the
/// library as it was.
/// </summary>
public sealed class UserLibraryTests
{
    /// <summary>
    /// Gets the number and the name of every kind, with the names of its four actions: added, edited, deleted and
    /// reordered.
    /// </summary>
    public static TheoryData<int, string, string[]> KindsWithTheirActions
    {
        get
        {
            return new TheoryData<int, string, string[]>
            {
                { 1, "Contact", ["ContactAdded", "ContactEdited", "ContactDeleted", "ContactsReordered"] },
                { 2, "Job", ["JobAdded", "JobEdited", "JobDeleted", "JobsReordered"] },
                { 3, "Role", ["RoleAdded", "RoleEdited", "RoleDeleted", "RolesReordered"] },
                { 4, "Bullet", ["BulletAdded", "BulletEdited", "BulletDeleted", "BulletsReordered"] },
                { 5, "Summary", ["SummaryAdded", "SummaryEdited", "SummaryDeleted", "SummariesReordered"] },
                {
                    6,
                    "SkillGroup",
                    ["SkillGroupAdded", "SkillGroupEdited", "SkillGroupDeleted", "SkillGroupsReordered"]
                },
                { 7, "Skill", ["SkillAdded", "SkillEdited", "SkillDeleted", "SkillsReordered"] },
                { 8, "Education", ["EducationAdded", "EducationEdited", "EducationDeleted", "EducationReordered"] },
                {
                    9,
                    "SpokenLanguage",
                    ["SpokenLanguageAdded", "SpokenLanguageEdited", "SpokenLanguageDeleted", "SpokenLanguagesReordered"]
                },
                { 10, "Project", ["ProjectAdded", "ProjectEdited", "ProjectDeleted", "ProjectsReordered"] },
                {
                    11,
                    "Certification",
                    ["CertificationAdded", "CertificationEdited", "CertificationDeleted", "CertificationsReordered"]
                },
                {
                    12,
                    "CustomSection",
                    ["CustomSectionAdded", "CustomSectionEdited", "CustomSectionDeleted", "CustomSectionsReordered"]
                },
                {
                    13,
                    "CustomItem",
                    ["CustomItemAdded", "CustomItemEdited", "CustomItemDeleted", "CustomItemsReordered"]
                },
            };
        }
    }

    /// <summary>
    /// Gets the number and the name of every action on a resume. They belong to no kind of library item.
    /// </summary>
    public static TheoryData<int, string> ActionsOfResumes
    {
        get
        {
            return new TheoryData<int, string>
            {
                { 1010, "ResumeCreated" },
                { 1011, "ResumeRenamed" },
                { 1012, "ResumeDeleted" },
                { 1020, "ResumeItemsTicked" },
                { 1021, "ResumeItemsLeftOut" },
                { 1022, "ResumeItemsOrdered" },
                { 1030, "ResumeSectionsOrdered" },
            };
        }
    }

    /// <summary>
    /// The number of each kind and of its four actions is stored in the rows and in the history of changes, so it
    /// never changes: an action has ten times the number of its kind, plus 0 to 3.
    /// </summary>
    /// <param name="number">The number of the kind.</param>
    /// <param name="kind">The name of the kind.</param>
    /// <param name="actions">The names of its actions, in the order of their numbers.</param>
    [Theory]
    [MemberData(nameof(KindsWithTheirActions))]
    public void KindAndActions_StoredNumber_NamesTheSame(int number, string kind, string[] actions)
    {
        ((LibraryItemKind)number).ToString().ShouldBe(expected: kind);
        Enumerable.Range(start: number * 10, count: 4)
                .Select(selector: action => ((ChangeAction)action).ToString())
                .ShouldBe(expected: actions);
    }

    /// <summary>The number of each action on a resume is stored in the history, so it never changes.</summary>
    /// <param name="number">The number of the action.</param>
    /// <param name="action">The name of the action.</param>
    [Theory]
    [MemberData(nameof(ActionsOfResumes))]
    public void ActionsOfResumes_StoredNumber_NamesTheSame(int number, string action)
    {
        ((ChangeAction)number).ToString().ShouldBe(expected: action);
    }

    /// <summary>There is no other kind and no other action than the pinned ones and the save of the profile.</summary>
    [Fact]
    public void KindAndActions_All_AreThePinnedOnes()
    {
        int[] kinds = [.. Enum.GetValues<LibraryItemKind>().Select(selector: kind => (int)kind)];
        int[] actions = [.. Enum.GetValues<ChangeAction>().Select(selector: action => (int)action)];

        ((int)ChangeAction.ProfileSaved).ShouldBe(expected: 1);
        kinds.ShouldBe(expected: Enumerable.Range(start: 1, count: 13));
        actions.ShouldBe(expected:
        [
            1,
            .. kinds.SelectMany(selector: kind => Enumerable.Range(start: kind * 10, count: 4)),
            .. ActionsOfResumes.Select(selector: row => row.Data.Item1),
        ]);
    }

    /// <summary>A new job is the last of the jobs, and its first role is the only one under it.</summary>
    [Fact]
    public void AddJob_WithItsFirstRole_HoldsBothAtTheEndOfTheirLists()
    {
        UserLibrary library = NewLibrary();
        Job first = AddJob(library: library, company: "First Ltd");
        ItemSeed jobSeed = NewSeed();
        ItemSeed roleSeed = NewSeed();

        LibraryChangeResult result = library.AddJob(
                jobSeed: jobSeed,
                jobValues: JobOf(company: "Second Ltd"),
                roleSeed: roleSeed,
                roleValues: RoleOf(title: "Engineer"));

        ShouldBeDone(result: result, hasChanged: true);
        Job job = result.Item.ShouldBeOfType<Job>();
        library.ListOf<Job>(parentId: null).ShouldBe(expected: [first, job]);
        Role role = library.ListOf<Role>(parentId: job.Id).ShouldHaveSingleItem();
        ShouldBeNew(item: job, kind: LibraryItemKind.Job, seed: jobSeed, parentId: null);
        ShouldBeNew(item: role, kind: LibraryItemKind.Role, seed: roleSeed, parentId: job.Id);
        job.Position.ShouldBeGreaterThan(expected: first.Position);
        job.Company.ShouldBe(expected: "Second Ltd");
        job.Description.ShouldBe(expected: "Makes things");
        role.Title.ShouldBe(expected: "Engineer");
        role.Start.ToString().ShouldBe(expected: "2020-01");
        role.End.ShouldNotBeNull().ToString().ShouldBe(expected: "2021");
        role.Location.ShouldBe(expected: "Madrid");
        result.Library.ShouldBeSameAs(expected: library);
        library.AddedItems.TakeLast(count: 2).ShouldBe(expected: [job, role]);
    }

    /// <summary>A library names the items that a change added, and not the ones it was loaded with.</summary>
    [Fact]
    public void AddedItems_LoadedLibrary_HoldsOnlyTheNewOnes()
    {
        UserLibrary earlier = NewLibrary();
        Job job = AddJob(library: earlier);
        var library = new UserLibrary(accountId: _accountId, profile: null, items: earlier.AddedItems);

        LibraryChangeResult result = library.Add(
                parentId: job.Id,
                seed: NewSeed(),
                values: RoleOf(title: "Lead"));

        ShouldBeDone(result: result, hasChanged: true);
        library.AddedItems.ShouldBe(expected: [result.Item.ShouldNotBeNull()]);
        library.ListOf<Role>(parentId: job.Id).Count.ShouldBe(expected: 2);
    }

    /// <summary>An id is used once: a second item with the id of another one cannot be made.</summary>
    [Fact]
    public void AddRole_IdThatTheLibraryHolds_Throws()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        var seed = new ItemSeed(id: job.Id, createdAt: _createdAt);

        Should.Throw<ArgumentException>(
                actual: () => library.Add(parentId: job.Id, seed: seed, values: RoleOf(title: "Lead")));

        library.ListOf<Role>(parentId: job.Id).Count.ShouldBe(expected: 1);
    }

    /// <summary>A library takes no profile of another account.</summary>
    [Fact]
    public void Constructor_ProfileOfAnotherAccount_Throws()
    {
        UserLibrary library = NewLibrary();
        library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));

        Should.Throw<ArgumentException>(
                actual: () => new UserLibrary(accountId: NewSeed().Id, profile: library.Profile, items: []));
    }

    /// <summary>A library takes no item of another account and no deleted one.</summary>
    [Fact]
    public void Constructor_ItemOfAnotherAccountOrDeletedItem_Throws()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);

        Should.Throw<ArgumentException>(
                actual: () => new UserLibrary(accountId: NewSeed().Id, profile: null, items: [job]));
        library.Delete<Job>(id: job.Id, version: job.Version, deletedAt: _deletedAt);
        Should.Throw<ArgumentException>(
                actual: () => new UserLibrary(accountId: _accountId, profile: null, items: [job]));
    }

    /// <summary>An edit keeps the id and the place and raises the version by one.</summary>
    [Fact]
    public void EditJob_OtherValues_KeepsTheIdAndRaisesTheVersion()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Guid id = job.Id;
        int position = job.Position;

        LibraryChangeResult result = library.Edit(id: id, version: 1, values: JobOf(company: "Other Ltd"));

        ShouldBeDone(result: result, hasChanged: true);
        result.Item.ShouldBeSameAs(expected: job);
        job.Company.ShouldBe(expected: "Other Ltd");
        job.Id.ShouldBe(expected: id);
        job.Position.ShouldBe(expected: position);
        job.Version.ShouldBe(expected: 2);
    }

    /// <summary>An edit of a job leaves its roles as they are.</summary>
    [Fact]
    public void EditJob_OtherValues_LeavesItsRoles()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Role role = library.ListOf<Role>(parentId: job.Id)[0];

        library.Edit(id: job.Id, version: 1, values: JobOf(company: "Other Ltd"));

        library.ListOf<Role>(parentId: job.Id).ShouldBe(expected: [role]);
        role.Version.ShouldBe(expected: 1);
        role.Title.ShouldBe(expected: "Engineer");
    }

    /// <summary>Each field of a job counts as a change, also when an optional one is taken away.</summary>
    [Fact]
    public void EditJob_OnlyTheDescription_RaisesTheVersion()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library, company: "First Ltd");

        LibraryChangeResult result = library.Edit(
                id: job.Id,
                version: 1,
                values: JobValues.Check(company: "First Ltd", description: null).Values.ShouldNotBeNull());

        ShouldBeDone(result: result, hasChanged: true);
        job.Description.ShouldBeNull();
        job.Version.ShouldBe(expected: 2);
    }

    /// <summary>The values a job already has change nothing, and the answer says so.</summary>
    [Fact]
    public void EditJob_TheSameValues_ChangesNothing()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library, company: "First Ltd");

        LibraryChangeResult result = library.Edit(
                id: job.Id,
                version: 1,
                values: JobOf(company: "  First   Ltd "));

        ShouldBeDone(result: result, hasChanged: false);
        result.Item.ShouldBeSameAs(expected: job);
        job.Version.ShouldBe(expected: 1);
    }

    /// <summary>An edit of a version the user did not see changes nothing.</summary>
    /// <param name="version">The version of the edit; the job has version 2.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(0)]
    public void EditJob_AnotherVersion_AnswersVersionChanged(int version)
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        library.Edit(id: job.Id, version: 1, values: JobOf(company: "Second Ltd"));

        LibraryChangeResult result = library.Edit(
                id: job.Id,
                version: version,
                values: JobOf(company: "Third Ltd"));

        ShouldBeRefused(result: result, outcome: LibraryChangeOutcome.VersionChanged);
        job.Company.ShouldBe(expected: "Second Ltd");
        job.Version.ShouldBe(expected: 2);
    }

    /// <summary>An id that no item has, or an item of another kind, is not found.</summary>
    [Fact]
    public void EditJob_UnknownId_AnswersNotFound()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Role role = library.ListOf<Role>(parentId: job.Id)[0];

        ShouldBeRefused(
                result: library.Edit(id: NewSeed().Id, version: 1, values: JobOf(company: "Other Ltd")),
                outcome: LibraryChangeOutcome.NotFound);
        ShouldBeRefused(
                result: library.Edit(id: role.Id, version: 1, values: JobOf(company: "Other Ltd")),
                outcome: LibraryChangeOutcome.NotFound);
    }

    /// <summary>Every field of a role counts as a change, and the values it has do not.</summary>
    /// <param name="title">The title.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end, or nothing.</param>
    /// <param name="location">The location, or nothing.</param>
    /// <param name="version">The version after the edit.</param>
    [Theory]
    [InlineData("Engineer", "2020-01", "2021", "Madrid", 1)]
    [InlineData("Lead", "2020-01", "2021", "Madrid", 2)]
    [InlineData("Engineer", "2020", "2021", "Madrid", 2)]
    [InlineData("Engineer", "2020-01", null, "Madrid", 2)]
    [InlineData("Engineer", "2020-01", "2021", null, 2)]
    public void EditRole_Values_RaiseTheVersionOnlyWhenOneDiffers(
            string title,
            string start,
            string? end,
            string? location,
            int version)
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Role role = library.ListOf<Role>(parentId: job.Id)[0];

        LibraryChangeResult result = library.Edit(
                id: role.Id,
                version: 1,
                values: RoleValues.Check(title: title, start: start, end: end, location: location)
                        .Values.ShouldNotBeNull());

        ShouldBeDone(result: result, hasChanged: version > 1);
        role.Version.ShouldBe(expected: version);
        role.Title.ShouldBe(expected: title);
        role.Start.ToString().ShouldBe(expected: start);
        (role.End?.ToString()).ShouldBe(expected: end);
        role.Location.ShouldBe(expected: location);
    }

    /// <summary>
    /// A new order moves only the items whose place changed, and no id and no version changes with it.
    /// </summary>
    [Fact]
    public void OrderJobs_NewOrder_KeepsIdsAndVersionsAndMovesOnlyTheChangedOnes()
    {
        UserLibrary library = NewLibrary();
        Job[] jobs = [.. Enumerable.Range(start: 0, count: 4).Select(selector: _ => AddJob(library: library))];
        Guid[] ids = [.. jobs.Select(selector: job => job.Id)];
        int[] positions = [.. jobs.Select(selector: job => job.Position)];

        LibraryChangeResult result = library.Order<Job>(parentId: null, ids: [ids[0], ids[2], ids[1], ids[3]]);

        ShouldBeDone(result: result, hasChanged: true);
        result.Item.ShouldBeNull();
        library.ListOf<Job>(parentId: null).ShouldBe(expected: [jobs[0], jobs[2], jobs[1], jobs[3]]);
        jobs.Select(selector: job => job.Position)
                .ShouldBe(expected: [positions[0], positions[2], positions[1], positions[3]]);
        jobs.Select(selector: job => job.Id).ShouldBe(expected: ids);
        jobs.ShouldAllBe(elementPredicate: job => job.Version == 1);
    }

    /// <summary>The order the list already has changes nothing.</summary>
    [Fact]
    public void OrderJobs_TheSameOrder_ChangesNothing()
    {
        UserLibrary library = NewLibrary();
        Job[] jobs = [AddJob(library: library), AddJob(library: library)];

        LibraryChangeResult result = library.Order<Job>(parentId: null, ids: [jobs[0].Id, jobs[1].Id]);

        ShouldBeDone(result: result, hasChanged: false);
    }

    /// <summary>Two items that share a position can still be put into either order.</summary>
    [Fact]
    public void OrderJobs_TwoWithOnePosition_TakeTheNewOrder()
    {
        Job[] jobs = [JobAt(position: 3), JobAt(position: 3), JobAt(position: 4)];
        var library = new UserLibrary(accountId: _accountId, profile: null, items: jobs);
        Guid[] reversed = [.. library.ListOf<Job>(parentId: null).Reverse().Select(selector: job => job.Id)];

        library.Order<Job>(parentId: null, ids: reversed).Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);

        library.ListOf<Job>(parentId: null).Select(selector: job => job.Id).ShouldBe(expected: reversed);
    }

    /// <summary>
    /// An order that leaves out an item of the list, also by naming another one twice, changes nothing.
    /// </summary>
    [Fact]
    public void OrderJobs_OneLeftOut_AnswersOrderChanged()
    {
        UserLibrary library = NewLibrary();
        Job[] jobs = [AddJob(library: library), AddJob(library: library), AddJob(library: library)];

        ShouldBeRefused(
                result: library.Order<Job>(parentId: null, ids: [jobs[2].Id, jobs[0].Id]),
                outcome: LibraryChangeOutcome.OrderChanged);
        ShouldBeRefused(
                result: library.Order<Job>(parentId: null, ids: [jobs[2].Id, jobs[0].Id, jobs[0].Id]),
                outcome: LibraryChangeOutcome.OrderChanged);
        ShouldBeRefused(
                result: library.Order<Job>(parentId: null, ids: []),
                outcome: LibraryChangeOutcome.OrderChanged);
        library.ListOf<Job>(parentId: null).ShouldBe(expected: jobs);
    }

    /// <summary>
    /// An id that is unknown, deleted, of another kind or of another list is not found, also when an item is left
    /// out as well.
    /// </summary>
    [Fact]
    public void OrderJobs_AnIdOfAnotherList_AnswersNotFound()
    {
        UserLibrary library = NewLibrary();
        Job first = AddJob(library: library);
        Job second = AddJob(library: library);
        Role roleOfFirst = library.ListOf<Role>(parentId: first.Id)[0];
        Role roleOfSecond = library.ListOf<Role>(parentId: second.Id)[0];
        Job deleted = AddJob(library: library);
        library.Delete<Job>(id: deleted.Id, version: 1, deletedAt: _deletedAt);

        LibraryChangeResult[] results =
        [
            library.Order<Job>(parentId: null, ids: [second.Id, first.Id, NewSeed().Id]),
            library.Order<Job>(parentId: null, ids: [second.Id, first.Id, deleted.Id]),
            library.Order<Job>(parentId: null, ids: [second.Id, roleOfFirst.Id]),
            library.Order<Role>(parentId: first.Id, ids: [roleOfSecond.Id]),
            library.Order<Role>(parentId: null, ids: [roleOfFirst.Id]),
            library.Order<Role>(parentId: deleted.Id, ids: []),
        ];

        results.ShouldAllBe(elementPredicate: result => result.Outcome == LibraryChangeOutcome.NotFound);
        library.ListOf<Job>(parentId: null).ShouldBe(expected: [first, second]);
    }

    /// <summary>
    /// A deleted job takes its roles with it: all are marked with one moment, and no version is raised.
    /// </summary>
    [Fact]
    public void DeleteJob_WithRoles_MarksAllWithOneMoment()
    {
        UserLibrary library = NewLibrary();
        Job kept = AddJob(library: library);
        Job job = AddJob(library: library);
        AddRole(library: library, job: job);
        IReadOnlyList<Role> roles = library.ListOf<Role>(parentId: job.Id);

        LibraryChangeResult result = library.Delete<Job>(id: job.Id, version: 1, deletedAt: _deletedAt);

        ShouldBeDone(result: result, hasChanged: true);
        result.Item.ShouldBeSameAs(expected: job);
        LibraryItem[] deleted = [job, .. roles];
        deleted.Length.ShouldBe(expected: 3);
        deleted.ShouldAllBe(elementPredicate: item => item.DeletedAt == _deletedAt && item.Version == 1);
        library.ListOf<Job>(parentId: null).ShouldBe(expected: [kept]);
        library.ListOf<Role>(parentId: job.Id).ShouldBeEmpty();
        library.ListOf<Role>(parentId: kept.Id).ShouldHaveSingleItem().DeletedAt.ShouldBeNull();
        kept.DeletedAt.ShouldBeNull();
    }

    /// <summary>A deletion of a version the user did not see, and of an item that is gone, changes nothing.</summary>
    [Fact]
    public void DeleteJob_AnotherVersionOrDeletedBefore_IsRefused()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);

        ShouldBeRefused(
                result: library.Delete<Job>(id: job.Id, version: 2, deletedAt: _deletedAt),
                outcome: LibraryChangeOutcome.VersionChanged);
        job.DeletedAt.ShouldBeNull();
        library.Delete<Job>(id: job.Id, version: 1, deletedAt: _deletedAt);
        ShouldBeRefused(
                result: library.Delete<Job>(id: job.Id, version: 1, deletedAt: _createdAt),
                outcome: LibraryChangeOutcome.NotFound);
        job.DeletedAt.ShouldBe(expected: _deletedAt);
    }

    /// <summary>The only role of a job is not deleted alone.</summary>
    [Fact]
    public void DeleteRole_TheLastOne_AnswersLastRole()
    {
        UserLibrary library = NewLibrary();
        AddJob(library: library);
        Job job = AddJob(library: library);
        Role role = library.ListOf<Role>(parentId: job.Id)[0];

        LibraryChangeResult result = library.Delete<Role>(id: role.Id, version: 1, deletedAt: _deletedAt);

        ShouldBeRefused(result: result, outcome: LibraryChangeOutcome.LastRole);
        role.DeletedAt.ShouldBeNull();
        library.ListOf<Role>(parentId: job.Id).ShouldBe(expected: [role]);
    }

    /// <summary>One of two roles is deleted, and the job and the other role stay.</summary>
    [Fact]
    public void DeleteRole_OneOfTwo_IsDone()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Role first = library.ListOf<Role>(parentId: job.Id)[0];
        Role second = AddRole(library: library, job: job);

        LibraryChangeResult result = library.Delete<Role>(id: first.Id, version: 1, deletedAt: _deletedAt);

        ShouldBeDone(result: result, hasChanged: true);
        first.DeletedAt.ShouldBe(expected: _deletedAt);
        library.ListOf<Role>(parentId: job.Id).ShouldBe(expected: [second]);
        job.DeletedAt.ShouldBeNull();
    }

    /// <summary>The first save names no version and makes the profile.</summary>
    [Fact]
    public void SaveProfile_FirstSaveWithoutAVersion_MakesIt()
    {
        UserLibrary library = NewLibrary();
        library.Profile.ShouldBeNull();

        LibraryChangeResult result = library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));

        ShouldBeDone(result: result, hasChanged: true);
        Profile profile = library.Profile.ShouldNotBeNull();
        profile.AccountId.ShouldBe(expected: _accountId);
        profile.FullName.ShouldBe(expected: "Ada Example");
        profile.Location.ShouldBe(expected: "Madrid");
        profile.Version.ShouldBe(expected: 1);
        profile.Language.ShouldBeNull();
        library.AddedItems.ShouldBeEmpty();
    }

    /// <summary>A profile that was made meanwhile is not written over by a first save.</summary>
    [Fact]
    public void SaveProfile_WithoutAVersionWhenOneExists_AnswersVersionChanged()
    {
        UserLibrary library = NewLibrary();
        library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));

        LibraryChangeResult result = library.SaveProfile(version: null, values: ProfileOf(fullName: "Bob Example"));

        ShouldBeRefused(result: result, outcome: LibraryChangeOutcome.VersionChanged);
        library.Profile.ShouldNotBeNull().FullName.ShouldBe(expected: "Ada Example");
        library.Profile.Version.ShouldBe(expected: 1);
    }

    /// <summary>A save that names a version makes no profile.</summary>
    [Fact]
    public void SaveProfile_WithAVersionWhenNoneExists_AnswersVersionChanged()
    {
        UserLibrary library = NewLibrary();

        LibraryChangeResult result = library.SaveProfile(version: 1, values: ProfileOf(fullName: "Ada Example"));

        ShouldBeRefused(result: result, outcome: LibraryChangeOutcome.VersionChanged);
        library.Profile.ShouldBeNull();
    }

    /// <summary>A save with the stored version changes the profile once, and the old version is refused then.</summary>
    [Fact]
    public void SaveProfile_OtherValues_RaisesTheVersion()
    {
        UserLibrary library = NewLibrary();
        library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));

        LibraryChangeResult result = library.SaveProfile(
                version: 1,
                values: ProfileValues.Check(fullName: "Ada Example", location: null).Values.ShouldNotBeNull());

        ShouldBeDone(result: result, hasChanged: true);
        library.Profile.ShouldNotBeNull().Location.ShouldBeNull();
        library.Profile.Version.ShouldBe(expected: 2);
        ShouldBeRefused(
                result: library.SaveProfile(version: 1, values: ProfileOf(fullName: "Bob Example")),
                outcome: LibraryChangeOutcome.VersionChanged);
    }

    /// <summary>The values a profile already has change nothing, and the answer says so.</summary>
    [Fact]
    public void SaveProfile_TheSameValues_ChangesNothing()
    {
        UserLibrary library = NewLibrary();
        library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));

        LibraryChangeResult result = library.SaveProfile(version: 1, values: ProfileOf(fullName: " Ada  Example"));

        ShouldBeDone(result: result, hasChanged: false);
        library.Profile.ShouldNotBeNull().Version.ShouldBe(expected: 1);
    }

    /// <summary>A contact is added at the end, and every field of it counts as a change.</summary>
    [Fact]
    public void EditContact_Values_RaiseTheVersionOnlyWhenOneDiffers()
    {
        UserLibrary library = NewLibrary();
        Contact phone = AddContact(library: library);
        ItemSeed seed = NewSeed();
        Contact link = library.Add(seed: seed, values: OtherLink(path: "a", label: "Blog"))
                .Item.ShouldBeOfType<Contact>();

        ShouldBeNew(item: link, kind: LibraryItemKind.Contact, seed: seed, parentId: null);
        library.ListOf<Contact>(parentId: null).ShouldBe(expected: [phone, link]);
        EditContact(library: library, contact: link, values: OtherLink(path: "a", label: "Blog")).ShouldBe(expected: 1);
        EditContact(library: library, contact: link, values: OtherLink(path: "b", label: "Blog")).ShouldBe(expected: 2);
        EditContact(library: library, contact: link, values: OtherLink(path: "b", label: "Page")).ShouldBe(expected: 3);
        EditContact(library: library, contact: link, values: PhoneOf(number: "+34 600 000 000")).ShouldBe(expected: 4);
        link.Type.ShouldBe(expected: ContactType.Phone);
        link.Value.ShouldBe(expected: "+34 600 000 000");
        link.Label.ShouldBeNull();
    }

    /// <summary>A bullet is added at the end of a role; only another text or another mark changes it.</summary>
    [Fact]
    public void EditBullet_Text_RaisesTheVersionOnlyWhenItDiffers()
    {
        UserLibrary library = NewLibrary();
        Role role = library.ListOf<Role>(parentId: AddJob(library: library).Id)[0];
        Bullet first = AddBullet(library: library, role: role);
        ItemSeed seed = NewSeed();
        Bullet bullet = library.Add(parentId: role.Id, seed: seed, values: BulletOf(text: "Led a team", isBold: false))
                .Item.ShouldBeOfType<Bullet>();

        ShouldBeNew(item: bullet, kind: LibraryItemKind.Bullet, seed: seed, parentId: role.Id);
        library.ListOf<Bullet>(parentId: role.Id).ShouldBe(expected: [first, bullet]);
        ShouldBeDone(
                result: library.Edit(
                        id: bullet.Id,
                        version: 1,
                        values: BulletOf(text: " Led  a team ", isBold: false)),
                hasChanged: false);
        ShouldBeDone(
                result: library.Edit(id: bullet.Id, version: 1, values: BulletOf(text: "Led a team", isBold: true)),
                hasChanged: true);
        bullet.Version.ShouldBe(expected: 2);
        bullet.Text.ShouldBe(expected: BulletOf(text: "Led a team", isBold: true).Text);
    }

    /// <summary>A bullet stands under a role only.</summary>
    [Fact]
    public void AddBullet_UnderAJob_AnswersNotFound()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Contact contact = AddContact(library: library);

        ShouldBeRefused(
                result: library.Add(parentId: job.Id, seed: NewSeed(), values: BulletOf(text: "x", isBold: false)),
                outcome: LibraryChangeOutcome.NotFound);
        ShouldBeRefused(
                result: library.Add(parentId: contact.Id, seed: NewSeed(), values: BulletOf(text: "x", isBold: false)),
                outcome: LibraryChangeOutcome.NotFound);
    }

    /// <summary>
    /// A parent of another kind, and one that no item is, is not found before the room is counted: a full library gives
    /// the same answer as one with room.
    /// </summary>
    /// <param name="parent">What the id of the parent names.</param>
    [Theory]
    [InlineData("a job")]
    [InlineData("a contact")]
    [InlineData("nothing")]
    public void AddBullet_WrongParentInAFullLibrary_AnswersNotFound(string parent)
    {
        UserLibrary library = LibraryWithBullets(count: 1997);
        Contact contact = AddContact(library: library);
        Guid parentId = parent switch
        {
            "a job" => library.ListOf<Job>(parentId: null)[0].Id,
            "a contact" => contact.Id,
            _ => NewSeed().Id,
        };

        ShouldBeRefused(
                result: library.Add(parentId: parentId, seed: NewSeed(), values: BulletOf(text: "x", isBold: false)),
                outcome: LibraryChangeOutcome.NotFound);
        library.ListOf<Bullet>(parentId: parentId).ShouldBeEmpty();
    }

    /// <summary>A role stands under a job only.</summary>
    [Fact]
    public void AddRole_UnderARole_AnswersNotFound()
    {
        UserLibrary library = NewLibrary();
        Role role = library.ListOf<Role>(parentId: AddJob(library: library).Id)[0];

        ShouldBeRefused(
                result: library.Add(parentId: role.Id, seed: NewSeed(), values: RoleOf(title: "Lead")),
                outcome: LibraryChangeOutcome.NotFound);
    }

    /// <summary>Nothing is added under an item that was deleted.</summary>
    [Fact]
    public void AddRole_UnderADeletedJob_AnswersNotFound()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Role role = library.ListOf<Role>(parentId: job.Id)[0];
        library.Delete<Job>(id: job.Id, version: 1, deletedAt: _deletedAt);

        ShouldBeRefused(
                result: library.Add(parentId: job.Id, seed: NewSeed(), values: RoleOf(title: "Lead")),
                outcome: LibraryChangeOutcome.NotFound);
        ShouldBeRefused(
                result: library.Add(parentId: role.Id, seed: NewSeed(), values: BulletOf(text: "x", isBold: false)),
                outcome: LibraryChangeOutcome.NotFound);
    }

    /// <summary>A deleted job takes its bullets with it, two levels down, and another job keeps its own.</summary>
    [Fact]
    public void DeleteJob_WithBullets_MarksThemWithTheSameMoment()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Bullet bullet = AddBullet(library: library, role: library.ListOf<Role>(parentId: job.Id)[0]);
        Bullet kept = AddBullet(
                library: library,
                role: library.ListOf<Role>(parentId: AddJob(library: library).Id)[0]);

        library.Delete<Job>(id: job.Id, version: 1, deletedAt: _deletedAt);

        bullet.DeletedAt.ShouldBe(expected: _deletedAt);
        kept.DeletedAt.ShouldBeNull();
    }

    /// <summary>A list takes 200 items and no more, whatever room the library has.</summary>
    [Fact]
    public void AddContact_ListWith200Items_AnswersListFull()
    {
        UserLibrary library = NewLibrary();
        AddContacts(library: library, count: 200);

        ShouldBeRefused(
                result: library.Add(seed: NewSeed(), values: PhoneOf(number: "1")),
                outcome: LibraryChangeOutcome.ListFull);
        library.ListOf<Contact>(parentId: null).Count.ShouldBe(expected: 200);
    }

    /// <summary>A library takes 2000 items and no more, also when the list has room.</summary>
    [Fact]
    public void AddContact_LibraryWith2000Items_AnswersLibraryFull()
    {
        UserLibrary library = LibraryWithBullets(count: 1997);
        AddContact(library: library);

        ShouldBeRefused(
                result: library.Add(seed: NewSeed(), values: PhoneOf(number: "1")),
                outcome: LibraryChangeOutcome.LibraryFull);
    }

    /// <summary>The roles of one job are a list of their own, which takes 200 and no more.</summary>
    [Fact]
    public void AddRole_JobWith200Roles_AnswersListFull()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Job other = AddJob(library: library);
        for (int index = 1; index < 200; index++)
        {
            AddRole(library: library, job: job);
        }

        ShouldBeRefused(
                result: library.Add(parentId: job.Id, seed: NewSeed(), values: RoleOf(title: "Lead")),
                outcome: LibraryChangeOutcome.ListFull);
        library.ListOf<Role>(parentId: job.Id).Count.ShouldBe(expected: 200);
        AddRole(library: library, job: other).ParentId.ShouldBe(expected: other.Id);
    }

    /// <summary>An item under a parent counts for the library too, which takes 2000 and no more.</summary>
    [Fact]
    public void AddRole_LibraryWith2000Items_AnswersLibraryFull()
    {
        UserLibrary library = LibraryWithBullets(count: 1997);
        Job job = library.ListOf<Job>(parentId: null)[0];
        AddRole(library: library, job: job);

        ShouldBeRefused(
                result: library.Add(parentId: job.Id, seed: NewSeed(), values: RoleOf(title: "Lead")),
                outcome: LibraryChangeOutcome.LibraryFull);
    }

    /// <summary>A job with its first role needs room for two items.</summary>
    [Fact]
    public void AddJob_RoomForOneItemOnly_AnswersLibraryFull()
    {
        UserLibrary library = LibraryWithBullets(count: 1997);

        LibraryChangeResult result = library.AddJob(
                jobSeed: NewSeed(),
                jobValues: JobOf(company: "Other Ltd"),
                roleSeed: NewSeed(),
                roleValues: RoleOf(title: "Lead"));

        ShouldBeRefused(result: result, outcome: LibraryChangeOutcome.LibraryFull);
        library.ListOf<Job>(parentId: null).Count.ShouldBe(expected: 1);
    }

    /// <summary>A deleted item is not counted.</summary>
    [Fact]
    public void AddContact_AfterADeletionInAFullList_IsDone()
    {
        UserLibrary library = NewLibrary();
        AddContacts(library: library, count: 200);
        Contact first = library.ListOf<Contact>(parentId: null)[0];
        library.Delete<Contact>(id: first.Id, version: 1, deletedAt: _deletedAt);

        ShouldBeDone(
                result: library.Add(seed: NewSeed(), values: PhoneOf(number: "1")),
                hasChanged: true);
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

    private static UserLibrary NewLibrary()
    {
        return new UserLibrary(accountId: _accountId, profile: null, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static ProfileValues ProfileOf(string fullName)
    {
        return ProfileValues.Check(fullName: fullName, location: "Madrid").Values.ShouldNotBeNull();
    }

    private static ContactValues PhoneOf(string number)
    {
        return ContactValues.Check(type: ContactType.Phone, value: number, label: null).Values.ShouldNotBeNull();
    }

    private static ContactValues OtherLink(string path, string label)
    {
        return ContactValues.Check(type: ContactType.Other, value: $"https://example.test/{path}", label: label)
                .Values.ShouldNotBeNull();
    }

    private static BulletValues BulletOf(string text, bool isBold)
    {
        return BulletValues.Check(runs: [new TextRun(text: text, isBold: isBold, link: null)])
                .Values.ShouldNotBeNull();
    }

    private static JobValues JobOf(string company)
    {
        return JobValues.Check(company: company, description: "Makes things").Values.ShouldNotBeNull();
    }

    private static RoleValues RoleOf(string title)
    {
        return RoleValues.Check(title: title, start: "2020-01", end: "2021", location: "Madrid")
                .Values.ShouldNotBeNull();
    }

    private static Job JobAt(int position)
    {
        return new Job(
                seed: NewSeed(),
                accountId: _accountId,
                position: position,
                values: JobOf(company: "Any Ltd"));
    }

    private static Job AddJob(UserLibrary library, string company = "Example Ltd")
    {
        return library.AddJob(
                jobSeed: NewSeed(),
                jobValues: JobOf(company: company),
                roleSeed: NewSeed(),
                roleValues: RoleOf(title: "Engineer")).Item.ShouldBeOfType<Job>();
    }

    private static Role AddRole(UserLibrary library, Job job)
    {
        return library.Add(parentId: job.Id, seed: NewSeed(), values: RoleOf(title: "Lead"))
                .Item.ShouldBeOfType<Role>();
    }

    private static Contact AddContact(UserLibrary library)
    {
        return library.Add(seed: NewSeed(), values: PhoneOf(number: "+34 600 000 001"))
                .Item.ShouldBeOfType<Contact>();
    }

    private static void AddContacts(UserLibrary library, int count)
    {
        for (int index = 0; index < count; index++)
        {
            AddContact(library: library);
        }
    }

    private static int EditContact(UserLibrary library, Contact contact, ContactValues values)
    {
        library.Edit(id: contact.Id, version: contact.Version, values: values)
                .Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        return contact.Version;
    }

    private static Bullet AddBullet(UserLibrary library, Role role)
    {
        return library.Add(parentId: role.Id, seed: NewSeed(), values: BulletOf(text: "Built it", isBold: false))
                .Item.ShouldBeOfType<Bullet>();
    }

    private static UserLibrary LibraryWithBullets(int count)
    {
        Job job = JobAt(position: 1);
        var role = new Role(seed: NewSeed(), job: job, position: 1, values: RoleOf(title: "Engineer"));
        IEnumerable<Bullet> bullets = Enumerable.Range(start: 1, count: count).Select(selector: position => new Bullet(
                seed: NewSeed(),
                role: role,
                position: position,
                values: BulletOf(text: "Built it", isBold: false)));
        return new UserLibrary(accountId: _accountId, profile: null, items: [job, role, .. bullets]);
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
        item.Language.ShouldBeNull();
    }

    private static void ShouldBeDone(LibraryChangeResult result, bool hasChanged)
    {
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        result.HasChanged.ShouldBe(expected: hasChanged);
    }

    private static void ShouldBeRefused(LibraryChangeResult result, LibraryChangeOutcome outcome)
    {
        result.Outcome.ShouldBe(expected: outcome);
        result.HasChanged.ShouldBeFalse();
        result.Item.ShouldBeNull();
    }
}
