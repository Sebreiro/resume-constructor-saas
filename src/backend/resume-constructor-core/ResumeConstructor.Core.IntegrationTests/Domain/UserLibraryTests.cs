using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the changes of a library, called directly: what each change does, and every refusal, which leaves the
/// library as it was.
/// </summary>
public sealed class UserLibraryTests
{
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
        var library = new UserLibrary(accountId: _accountId, items: earlier.AddedItems);

        LibraryChangeResult result = library.AddRole(
                jobId: job.Id,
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
                actual: () => library.AddRole(jobId: job.Id, seed: seed, values: RoleOf(title: "Lead")));

        library.ListOf<Role>(parentId: job.Id).Count.ShouldBe(expected: 1);
    }

    /// <summary>A library takes no item of another account and no deleted one.</summary>
    [Fact]
    public void Constructor_ItemOfAnotherAccountOrDeletedItem_Throws()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);

        Should.Throw<ArgumentException>(
                actual: () => new UserLibrary(accountId: Guid.CreateVersion7(timestamp: _createdAt), items: [job]));
        library.Delete<Job>(id: job.Id, version: job.Version, deletedAt: _deletedAt);
        Should.Throw<ArgumentException>(actual: () => new UserLibrary(accountId: _accountId, items: [job]));
    }

    /// <summary>An edit keeps the id and the place and raises the version by one.</summary>
    [Fact]
    public void EditJob_OtherValues_KeepsTheIdAndRaisesTheVersion()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library);
        Guid id = job.Id;
        int position = job.Position;

        LibraryChangeResult result = library.EditJob(id: id, version: 1, values: JobOf(company: "Other Ltd"));

        ShouldBeDone(result: result, hasChanged: true);
        result.Item.ShouldBeSameAs(expected: job);
        job.Company.ShouldBe(expected: "Other Ltd");
        job.Id.ShouldBe(expected: id);
        job.Position.ShouldBe(expected: position);
        job.Version.ShouldBe(expected: 2);
    }

    /// <summary>Each field of a job counts as a change, also when an optional one is taken away.</summary>
    [Fact]
    public void EditJob_OnlyTheDescription_RaisesTheVersion()
    {
        UserLibrary library = NewLibrary();
        Job job = AddJob(library: library, company: "First Ltd");

        LibraryChangeResult result = library.EditJob(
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

        LibraryChangeResult result = library.EditJob(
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
        library.EditJob(id: job.Id, version: 1, values: JobOf(company: "Second Ltd"));

        LibraryChangeResult result = library.EditJob(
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
                result: library.EditJob(id: NewSeed().Id, version: 1, values: JobOf(company: "Other Ltd")),
                outcome: LibraryChangeOutcome.NotFound);
        ShouldBeRefused(
                result: library.EditJob(id: role.Id, version: 1, values: JobOf(company: "Other Ltd")),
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

        LibraryChangeResult result = library.EditRole(
                id: role.Id,
                version: 1,
                values: RoleValues.Check(title: title, start: start, end: end, location: location)
                        .Values.ShouldNotBeNull());

        ShouldBeDone(result: result, hasChanged: version > 1);
        role.Version.ShouldBe(expected: version);
        role.Title.ShouldBe(expected: title);
        role.Start.ToString().ShouldBe(expected: start);
        role.End?.ToString().ShouldBe(expected: end);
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
        var library = new UserLibrary(accountId: _accountId, items: jobs);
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
        return new UserLibrary(accountId: _accountId, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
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
        return library.AddRole(jobId: job.Id, seed: NewSeed(), values: RoleOf(title: "Lead"))
                .Item.ShouldBeOfType<Role>();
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
