using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of what the change log holds after a change of a library through its port, and after a change of a resume
/// through a context: one change with one entry for each item or row that was touched, and in each entry the whole of
/// it before and after. They read the log with a context of their own, because no port gives it out.
/// </summary>
public sealed class ChangeLogTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ChangeLogTests"/> class.</summary>
    public ChangeLogTests()
    {
        _host = new ResumeApiFactory(testServices: services => services.AddSingleton<TimeProvider>(
                implementationInstance: new TestClock(now: _now)));
    }

    /// <summary>
    /// A new job is stored with its role and with one change, which names the action, the library, the number 1 and
    /// the moment. Its two entries have no state before and every field after.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AddAJob_WritesOneSetWithTwoEntries()
    {
        Guid accountId = await AddAccountAsync();

        Guid jobId = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "José Ltd");

        ChangeSet change = (await ReadChangesAsync(accountId: accountId)).ShouldHaveSingleItem();
        change.Action.ShouldBe(expected: ChangeAction.JobAdded);
        change.Scope.ShouldBe(expected: ChangeScope.Library);
        change.ScopeId.ShouldBe(expected: accountId);
        change.Number.ShouldBe(expected: 1);
        change.CreatedAt.ShouldBe(expected: _now);
        change.Entries.Count.ShouldBe(expected: 2);
        change.Entries.ShouldAllBe(elementPredicate: entry => entry.Before == null);
        EntryOf(change: change, itemId: jobId).After.ShouldBe(
                expected: """{"format":1,"parent_id":null,"position":1,"version":1,"""
                        + "\"created_at\":\"2027-01-02T03:04:05+00:00\",\"language\":null,"
                        + "\"company\":\"José Ltd\",\"job_description\":\"Makes examples\"}");
        change.Entries.Single(predicate: entry => entry.Kind is ChangedItemKind.Role).After.ShouldBe(
                expected: $$"""{"format":1,"parent_id":"{{jobId}}","position":1,"version":1,"""
                        + "\"created_at\":\"2027-01-02T03:04:05+00:00\",\"language\":null,"
                        + "\"role_title\":\"Engineer\",\"role_start\":\"2020\",\"role_end\":\"2021-03\","
                        + "\"role_location\":\"Example City\"}");
        (await ReadRevisionAsync(accountId: accountId)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A spoken language is stored with its name and its level, and a second host on the same database reads both. Its
    /// entry has the number of its kind, no state before, and a state with the level as its number.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_AddASpokenLanguage_IsRecordedAndReadAgain()
    {
        Guid accountId = await AddAccountAsync();
        ItemSeed seed = LibraryFiller.NewSeeds(count: 1)[0];

        await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.SpokenLanguageAdded,
                change: library => library.Add(
                        seed: seed,
                        values: SpokenLanguageValues.Check(name: "Español", level: LanguageLevel.C1)
                                .Values.ShouldNotBeNull()));

        ChangeSet change = (await ReadChangesAsync(accountId: accountId)).ShouldHaveSingleItem();
        change.Action.ShouldBe(expected: ChangeAction.SpokenLanguageAdded);
        ChangeEntry entry = change.Entries.ShouldHaveSingleItem();
        entry.ItemId.ShouldBe(expected: seed.Id);
        ((int)entry.Kind).ShouldBe(expected: 9);
        entry.Before.ShouldBeNull();
        entry.After.ShouldBe(
                expected: """{"format":1,"parent_id":null,"position":1,"version":1,"""
                        + "\"created_at\":\"2027-01-02T03:04:05+00:00\",\"language\":null,"
                        + "\"spoken_language_name\":\"Español\",\"spoken_language_level\":5}");
        await using var second = new ResumeApiFactory(
                databasePath: _host.Services.GetRequiredService<DatabaseFile>().FullPath);
        UserLibrary? read = await second.Services.GetRequiredService<ILibraryStore>().ReadAsync(
                accountId: accountId,
                cancellationToken: Token);
        SpokenLanguage language = read.ShouldNotBeNull().ListOf<SpokenLanguage>(parentId: null)
                .ShouldHaveSingleItem();
        language.Id.ShouldBe(expected: seed.Id);
        language.Name.ShouldBe(expected: "Español");
        language.Level.ShouldBe(expected: LanguageLevel.C1);
    }

    /// <summary>An edit has one entry, with the values and the version before and after.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_EditAJob_HoldsBothStates()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "First Ltd");

        await EditJobAsync(accountId: accountId, jobId: jobId, version: 1, company: "Second Ltd");

        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Number.ShouldBe(expected: 2);
        change.Action.ShouldBe(expected: ChangeAction.JobEdited);
        ChangeEntry entry = change.Entries.ShouldHaveSingleItem();
        entry.ItemId.ShouldBe(expected: jobId);
        Field(state: entry.Before, name: "company").GetString().ShouldBe(expected: "First Ltd");
        Field(state: entry.Before, name: "version").GetInt32().ShouldBe(expected: 1);
        Field(state: entry.After, name: "company").GetString().ShouldBe(expected: "Second Ltd");
        Field(state: entry.After, name: "version").GetInt32().ShouldBe(expected: 2);
    }

    /// <summary>
    /// Another order records the two jobs that changed places and not the third, which kept its place. The versions
    /// stay, because no text changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_MoveAJob_RecordsEachItemWhosePositionChanged()
    {
        Guid accountId = await AddAccountAsync();
        Guid first = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "First Ltd");
        Guid second = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "Second Ltd");
        Guid third = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "Third Ltd");

        await OrderJobsAsync(accountId: accountId, ids: [second, first, third]);

        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Action.ShouldBe(expected: ChangeAction.JobsReordered);
        change.Entries.Select(selector: entry => entry.ItemId).ShouldBe(expected: [first, second], ignoreOrder: true);
        PositionsOf(entry: EntryOf(change: change, itemId: first)).ShouldBe(expected: (1, 2));
        PositionsOf(entry: EntryOf(change: change, itemId: second)).ShouldBe(expected: (2, 1));
        change.Entries.ShouldAllBe(elementPredicate: entry =>
                Field(state: entry.Before, name: "version").GetInt32() == 1
                        && Field(state: entry.After, name: "version").GetInt32() == 1);
    }

    /// <summary>
    /// The deletion of a job has an entry for the job, for each role and for each bullet under it, each with its last
    /// state and none after. The rows stay, marked with the moment of the change.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_DeleteAJob_RecordsEverythingUnderIt()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        LibraryChangeResult? result = await Store.ChangeAsync(
                accountId: accountId,
                action: ChangeAction.JobDeleted,
                change: (library, now) => library.Delete<Job>(id: filled.JobIds[0], version: 1, deletedAt: now),
                cancellationToken: Token);

        result.ShouldNotBeNull().Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        Guid[] deleted = [filled.JobIds[0], .. filled.RoleIds.Take(count: 2), .. filled.BulletIds];
        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Entries.Select(selector: entry => entry.ItemId).ShouldBe(expected: deleted, ignoreOrder: true);
        change.Entries.ShouldAllBe(elementPredicate: entry => entry.Before != null && entry.After == null);
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        LibraryItem[] marked = await context.Set<LibraryItem>()
                .IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])
                .Where(predicate: item => item.DeletedAt != null)
                .ToArrayAsync(cancellationToken: Token);
        marked.Select(selector: item => item.Id).ShouldBe(expected: deleted, ignoreOrder: true);
        marked.ShouldAllBe(elementPredicate: item => item.DeletedAt == _now);
    }

    /// <summary>
    /// A change that asks for what is stored already is done, writes no record and raises no number: the same values
    /// of a job, and the same order of the jobs.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_TheSameValues_WritesNothingAndAnswersDone()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "First Ltd");

        LibraryChangeResult edit = await EditJobAsync(
                accountId: accountId,
                jobId: jobId,
                version: 1,
                company: "First Ltd");
        LibraryChangeResult order = await OrderJobsAsync(accountId: accountId, ids: [jobId]);

        edit.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        edit.Item.ShouldNotBeNull().Version.ShouldBe(expected: 1);
        order.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        _ = (await ReadChangesAsync(accountId: accountId)).ShouldHaveSingleItem();
        (await ReadRevisionAsync(accountId: accountId)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A change that an empty library has nothing for leaves no row at all, not even the counter of the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_NothingInAnEmptyLibrary_MakesNoCounter()
    {
        Guid accountId = await AddAccountAsync();

        LibraryChangeResult order = await OrderJobsAsync(accountId: accountId, ids: []);

        order.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        (await ReadRevisionAsync(accountId: accountId)).ShouldBeNull();
    }

    /// <summary>A refused change writes no record and raises no number, whatever the reason is.</summary>
    /// <param name="outcome">The reason.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(LibraryChangeOutcome.NotFound)]
    [InlineData(LibraryChangeOutcome.VersionChanged)]
    [InlineData(LibraryChangeOutcome.LastRole)]
    [InlineData(LibraryChangeOutcome.OrderChanged)]
    [InlineData(LibraryChangeOutcome.ListFull)]
    [InlineData(LibraryChangeOutcome.LibraryFull)]
    public async Task Change_RefusedByTheLibrary_WritesNothing(LibraryChangeOutcome outcome)
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);
        int changes = await MakeRoomFullAsync(accountId: accountId, outcome: outcome);
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 2);

        LibraryChangeResult result = await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobEdited,
                change: library => outcome switch
                {
                    LibraryChangeOutcome.NotFound => library.Edit(
                            id: seeds[0].Id,
                            version: 1,
                            values: LibraryFiller.JobOf(company: "Other Ltd")),
                    LibraryChangeOutcome.VersionChanged => library.Edit(
                            id: filled.JobIds[0],
                            version: 2,
                            values: LibraryFiller.JobOf(company: "Other Ltd")),
                    LibraryChangeOutcome.LastRole => library.Delete<Role>(
                            id: filled.RoleIds[2],
                            version: 1,
                            deletedAt: _now),
                    LibraryChangeOutcome.OrderChanged => library.Order<Job>(parentId: null, ids: [filled.JobIds[1]]),
                    _ => LibraryFiller.AddJob(library: library, job: seeds[0], role: seeds[1], company: "One Ltd"),
                });

        result.Outcome.ShouldBe(expected: outcome);
        (await ReadChangesAsync(accountId: accountId)).Length.ShouldBe(expected: changes);
        (await ReadRevisionAsync(accountId: accountId)).ShouldBe(expected: changes);
    }

    /// <summary>
    /// A new resume with one ticked item is stored with one change of its own scope, which names the action, the resume
    /// and the number 1. Its two entries have no state before. The one of the tick has an empty place, and no state
    /// holds a text of the library. The library gets no change from it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_ResumeWithOneTick_WritesOneSetInTheScopeOfTheResume()
    {
        Guid accountId = await AddAccountAsync();
        Guid jobId = await LibraryFiller.AddJobAsync(factory: _host, accountId: accountId, company: "First Ltd");
        Resume resume = ResumeFiller.NewResume(accountId: accountId, name: "Jefe José");
        ResumeItem tick = ResumeFiller.NewItem(resume: resume, itemId: jobId);
        tick.Show(isShown: true);

        await ResumeFiller.AddAsync(factory: _host, resume: resume, rows: tick);

        ChangeSet change = (await ReadChangesAsync(accountId: accountId))
                .Where(predicate: set => set.Scope is not ChangeScope.Library).ShouldHaveSingleItem();
        ((int)change.Scope).ShouldBe(expected: 2);
        change.ScopeId.ShouldBe(expected: resume.Id);
        change.Number.ShouldBe(expected: 1);
        ((int)change.Action).ShouldBe(expected: 1010);
        change.Entries.Select(selector: entry => ((int)entry.Kind, entry.ItemId, entry.Before, entry.After)).ShouldBe(
                expected:
                [
                    (101, resume.Id, null, """{"format":1,"name":"Jefe José","version":1,"""
                            + "\"created_at\":\"2027-01-02T03:04:05+00:00\"}"),
                    (102, tick.Id, null, $$"""{"format":1,"resume_id":"{{resume.Id}}","item_id":"{{jobId}}","""
                            + "\"is_shown\":true,\"position\":null}"),
                ],
                ignoreOrder: true);
        (await ReadRevisionOfAsync(accountId: accountId, resumeId: resume.Id)).ShouldBe(expected: 1);
        (await ReadRevisionAsync(accountId: accountId)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A state of every kind holds the value of every column of its table, by the name of the column. Only the four
    /// columns are left out that the entry holds itself, or that say that there is no state. So a column that is added
    /// later cannot be forgotten.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_EveryKind_HoldsEveryStoredField()
    {
        Guid accountId = await AddAccountAsync();
        await LibraryFiller.FillAsync(factory: _host, accountId: accountId);
        ChangeSet change = (await ReadChangesAsync(accountId: accountId)).ShouldHaveSingleItem();
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        object[] rows =
        [
            .. await context.Set<LibraryItem>().ToArrayAsync(cancellationToken: Token),
            await context.Set<Profile>().SingleAsync(cancellationToken: Token),
        ];

        change.Entries.Count.ShouldBe(expected: rows.Length);
        change.Entries.Select(selector: entry => entry.Kind).Distinct().Order()
                .ShouldBe(expected: _kindsOfALibrary);
        foreach (object row in rows)
        {
            Guid itemId = row is LibraryItem item ? item.Id : accountId;
            Dictionary<string, string> state = FieldsOf(state: EntryOf(change: change, itemId: itemId).After);

            state.Remove(key: "format", value: out string? format).ShouldBeTrue();
            format.ShouldBe(expected: "1");
            ((int)EntryOf(change: change, itemId: itemId).Kind).ShouldBe(
                    expected: row is LibraryItem { Kind: LibraryItemKind kind } ? (int)kind : 100);
            state.ShouldBe(expected: ColumnsOf(context: context, row: row), ignoreOrder: true);
        }
    }

    /// <summary>
    /// A state of each of the three kinds of a resume holds the value of every column of its table, by the name of the
    /// column, also of a tick and a place that are missing. Together with the kinds of a library these are all kinds,
    /// so a kind that is added later belongs to one of the two tests.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_EveryKindOfAResume_HoldsEveryStoredField()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled library = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        ResumeFiller.Filled filled = await ResumeFiller.FillAsync(factory: _host, library: library);

        ChangeSet change = (await ReadChangesOfAsync(accountId: accountId, resumeId: filled.ResumeId))
                .ShouldHaveSingleItem();
        Dictionary<Guid, Dictionary<string, string>> stored = await ReadStoredResumeAsync(accountId: accountId);
        change.Entries.Count.ShouldBe(expected: 1 + ResumeFiller.ItemRows + ResumeFiller.SectionRows);
        change.Entries.Select(selector: entry => entry.ItemId).ShouldBe(expected: stored.Keys, ignoreOrder: true);
        change.Entries.Select(selector: entry => entry.Kind).Distinct().Order()
                .ShouldBe(expected: Enum.GetValues<ChangedItemKind>().Except(second: _kindsOfALibrary));
        foreach (ChangeEntry entry in change.Entries)
        {
            entry.Before.ShouldBeNull();
            Field(state: entry.After, name: "format").GetInt32().ShouldBe(expected: 1);
            StoredFieldsOf(state: entry.After).ShouldBe(expected: stored[entry.ItemId], ignoreOrder: true);
        }
    }

    /// <summary>
    /// The state before a change of a resume is the row as it was stored before, in every column, for a resume that
    /// gets another name, an item that is left out and a section that moves. A resume that is deleted has no state
    /// after, and its rows are not touched and have no entry. Each change has the next number of the resume.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_BeforeAChangeOfAResume_IsTheRowAsItWasStored()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled library = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);
        ResumeFiller.Filled filled = await ResumeFiller.FillAsync(factory: _host, library: library);
        Dictionary<Guid, Dictionary<string, string>> before = await ReadStoredResumeAsync(accountId: accountId);

        await ChangeResumeAsync(
                accountId: accountId,
                resumeId: filled.ResumeId,
                action: ChangeAction.ResumeRenamed,
                change: async context =>
                {
                    Resume resume = await context.Set<Resume>().SingleAsync(cancellationToken: Token);
                    resume.Rename(values: ResumeNameValues.Check(name: "Other name").Values.ShouldNotBeNull());
                    ResumeItem[] items = await context.Set<ResumeItem>().ToArrayAsync(cancellationToken: Token);
                    items.Single(predicate: row => row.ItemId == filled.ShownItemId).Show(isShown: false);
                    ResumeSection[] sections = await context.Set<ResumeSection>()
                            .ToArrayAsync(cancellationToken: Token);
                    sections.Single(predicate: row => row.Section is FixedSection.Skills).MoveTo(position: 7);
                });
        Dictionary<Guid, Dictionary<string, string>> after = await ReadStoredResumeAsync(accountId: accountId);
        await ChangeResumeAsync(
                accountId: accountId,
                resumeId: filled.ResumeId,
                action: ChangeAction.ResumeDeleted,
                change: async context => (await context.Set<Resume>().SingleAsync(cancellationToken: Token))
                        .MarkDeleted(deletedAt: _now));

        ChangeSet[] changes = await ReadChangesOfAsync(accountId: accountId, resumeId: filled.ResumeId);
        changes.Select(selector: change => change.Number).ShouldBe(expected: [1, 2, 3]);
        changes[1].Entries.Select(selector: entry => entry.Kind).ShouldBe(
                expected: [ChangedItemKind.Resume, ChangedItemKind.ResumeItem, ChangedItemKind.ResumeSection],
                ignoreOrder: true);
        foreach (ChangeEntry entry in changes[1].Entries)
        {
            StoredFieldsOf(state: entry.Before).ShouldBe(expected: before[entry.ItemId], ignoreOrder: true);
            StoredFieldsOf(state: entry.After).ShouldBe(expected: after[entry.ItemId], ignoreOrder: true);
        }

        ChangeEntry deletion = changes[2].Entries.ShouldHaveSingleItem();
        deletion.ItemId.ShouldBe(expected: filled.ResumeId);
        StoredFieldsOf(state: deletion.Before).ShouldBe(expected: after[filled.ResumeId], ignoreOrder: true);
        deletion.After.ShouldBeNull();
    }

    /// <summary>
    /// The state before an edit is the row as it was stored before, in every column, for the profile and for an item of
    /// every kind. Every value that a user can edit gets another one here, so a state that holds a new value in the
    /// place of the old one is found.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_BeforeAnEditOfEveryKind_IsTheRowAsItWasStored()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);
        Dictionary<Guid, Dictionary<string, string>> before = await ReadStoredAsync(accountId: accountId);

        await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobEdited,
                change: library => EditOneOfEveryKind(library: library, filled: filled));

        Dictionary<Guid, Dictionary<string, string>> after = await ReadStoredAsync(accountId: accountId);
        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Entries.Select(selector: entry => entry.Kind).ShouldBe(
                expected: _kindsOfALibrary,
                ignoreOrder: true);
        foreach (ChangeEntry entry in change.Entries)
        {
            StoredFieldsOf(state: entry.Before).ShouldBe(expected: before[entry.ItemId], ignoreOrder: true);
            StoredFieldsOf(state: entry.After).ShouldBe(expected: after[entry.ItemId], ignoreOrder: true);
            before[entry.ItemId].Intersect(second: after[entry.ItemId]).Select(selector: column => column.Key)
                    .Except(second: _columnsNoEditChanges, comparer: StringComparer.Ordinal)
                    .ShouldBeEmpty();
        }
    }

    /// <summary>
    /// The state before a deletion is the row as it was stored before, in every column, for every kind of the work
    /// history and for everything that is deleted with it: a contact, a bullet, a role with a bullet, and a job with a
    /// role.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_BeforeADeletionInTheWorkHistory_IsTheRowAsItWasStored()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        await ShouldRecordTheDeletionAsync<Contact>(
                accountId: accountId,
                action: ChangeAction.ContactDeleted,
                id: filled.ContactIds[1],
                deleted: [filled.ContactIds[1]]);
        await ShouldRecordTheDeletionAsync<Bullet>(
                accountId: accountId,
                action: ChangeAction.BulletDeleted,
                id: filled.BulletIds[0],
                deleted: [filled.BulletIds[0]]);
        await ShouldRecordTheDeletionAsync<Role>(
                accountId: accountId,
                action: ChangeAction.RoleDeleted,
                id: filled.RoleIds[0],
                deleted: [filled.RoleIds[0], filled.BulletIds[1]]);
        await ShouldRecordTheDeletionAsync<Job>(
                accountId: accountId,
                action: ChangeAction.JobDeleted,
                id: filled.JobIds[0],
                deleted: [filled.JobIds[0], filled.RoleIds[1]]);
    }

    /// <summary>
    /// The state before a deletion is the row as it was stored before, in every column, for one item of each kind of
    /// the sections that has nothing under it: a summary, an education entry, a spoken language, a project, a
    /// certification, a skill and a custom item. The first item of each list is deleted, which has a value in every
    /// field.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_BeforeADeletionInTheSections_IsTheRowAsItWasStored()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        await ShouldRecordTheDeletionAsync<Summary>(
                accountId: accountId,
                action: ChangeAction.SummaryDeleted,
                id: filled.SummaryIds[0],
                deleted: [filled.SummaryIds[0]]);
        await ShouldRecordTheDeletionAsync<Education>(
                accountId: accountId,
                action: ChangeAction.EducationDeleted,
                id: filled.EducationIds[0],
                deleted: [filled.EducationIds[0]]);
        await ShouldRecordTheDeletionAsync<SpokenLanguage>(
                accountId: accountId,
                action: ChangeAction.SpokenLanguageDeleted,
                id: filled.SpokenLanguageIds[0],
                deleted: [filled.SpokenLanguageIds[0]]);
        await ShouldRecordTheDeletionAsync<Project>(
                accountId: accountId,
                action: ChangeAction.ProjectDeleted,
                id: filled.ProjectIds[0],
                deleted: [filled.ProjectIds[0]]);
        await ShouldRecordTheDeletionAsync<Certification>(
                accountId: accountId,
                action: ChangeAction.CertificationDeleted,
                id: filled.CertificationIds[0],
                deleted: [filled.CertificationIds[0]]);
        await ShouldRecordTheDeletionAsync<Skill>(
                accountId: accountId,
                action: ChangeAction.SkillDeleted,
                id: filled.SkillIds[0],
                deleted: [filled.SkillIds[0]]);
        await ShouldRecordTheDeletionAsync<CustomItem>(
                accountId: accountId,
                action: ChangeAction.CustomItemDeleted,
                id: filled.CustomItemIds[0],
                deleted: [filled.CustomItemIds[0]]);
    }

    /// <summary>
    /// The deletion of a skill group records the group and its two skills in one change, and the deletion of a custom
    /// section the section and its two items. Each entry holds the row as it was stored before.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task State_BeforeADeletionOfAGroupAndASection_HoldsWhatStandsUnderThem()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        await ShouldRecordTheDeletionAsync<SkillGroup>(
                accountId: accountId,
                action: ChangeAction.SkillGroupDeleted,
                id: filled.SkillGroupIds[0],
                deleted: [filled.SkillGroupIds[0], .. filled.SkillIds]);
        await ShouldRecordTheDeletionAsync<CustomSection>(
                accountId: accountId,
                action: ChangeAction.CustomSectionDeleted,
                id: filled.CustomSectionIds[0],
                deleted: [filled.CustomSectionIds[0], .. filled.CustomItemIds]);
    }

    /// <summary>
    /// Another order of each list of the sections is one change with an entry for both items, whose states are the rows
    /// before and after and differ in the position only. The library is then read in the new order.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_TurnEachListOfTheSections_IsRecordedAndReadAgain()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);

        await ShouldRecordTheTurnAsync<Summary>(
                accountId: accountId,
                action: ChangeAction.SummariesReordered,
                parentId: null,
                ids: filled.SummaryIds);
        await ShouldRecordTheTurnAsync<SkillGroup>(
                accountId: accountId,
                action: ChangeAction.SkillGroupsReordered,
                parentId: null,
                ids: filled.SkillGroupIds);
        await ShouldRecordTheTurnAsync<Skill>(
                accountId: accountId,
                action: ChangeAction.SkillsReordered,
                parentId: filled.SkillGroupIds[0],
                ids: filled.SkillIds);
        await ShouldRecordTheTurnAsync<Education>(
                accountId: accountId,
                action: ChangeAction.EducationReordered,
                parentId: null,
                ids: filled.EducationIds);
        await ShouldRecordTheTurnAsync<SpokenLanguage>(
                accountId: accountId,
                action: ChangeAction.SpokenLanguagesReordered,
                parentId: null,
                ids: filled.SpokenLanguageIds);
        await ShouldRecordTheTurnAsync<Project>(
                accountId: accountId,
                action: ChangeAction.ProjectsReordered,
                parentId: null,
                ids: filled.ProjectIds);
        await ShouldRecordTheTurnAsync<Certification>(
                accountId: accountId,
                action: ChangeAction.CertificationsReordered,
                parentId: null,
                ids: filled.CertificationIds);
        await ShouldRecordTheTurnAsync<CustomSection>(
                accountId: accountId,
                action: ChangeAction.CustomSectionsReordered,
                parentId: null,
                ids: filled.CustomSectionIds);
        await ShouldRecordTheTurnAsync<CustomItem>(
                accountId: accountId,
                action: ChangeAction.CustomItemsReordered,
                parentId: filled.CustomSectionIds[0],
                ids: filled.CustomItemIds);
    }

    /// <summary>An item keeps its id after an edit and a move, and the library is read in its new order.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Change_ItemKeepsItsId_AfterAnEditAndAMove()
    {
        Guid accountId = await AddAccountAsync();
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: _host, accountId: accountId);
        Guid moved = filled.JobIds[1];

        await EditJobAsync(accountId: accountId, jobId: moved, version: 1, company: "Edited Ltd");
        await OrderJobsAsync(accountId: accountId, ids: [moved, filled.JobIds[0]]);

        UserLibrary? read = await Store.ReadAsync(accountId: accountId, cancellationToken: Token);
        UserLibrary library = read.ShouldNotBeNull();
        IReadOnlyList<Job> jobs = library.ListOf<Job>(parentId: null);
        jobs.Select(selector: job => job.Id).ShouldBe(expected: [moved, filled.JobIds[0]]);
        jobs[0].Company.ShouldBe(expected: "Edited Ltd");
        library.ListOf<Role>(parentId: moved).ShouldHaveSingleItem().Id.ShouldBe(expected: filled.RoleIds[2]);
        library.ListOf<Bullet>(parentId: filled.RoleIds[0]).Select(selector: bullet => bullet.Id)
                .ShouldBe(expected: filled.BulletIds);
        library.Profile.ShouldNotBeNull().FullName.ShouldBe(expected: "Ada Example");
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private static readonly DateTimeOffset _now = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            offset: TimeSpan.Zero);

    /// <summary>
    /// The columns that a state leaves out: the entry has the owner, the kind and the id, and a row that is marked as
    /// deleted has no state.
    /// </summary>
    private static readonly string[] _columnsOutsideAState = ["account_id", "kind", "id", "deleted_at"];

    /// <summary>The kinds that a change of a library can hold. Every other kind is a row of a resume.</summary>
    private static readonly ChangedItemKind[] _kindsOfALibrary =
    [
        .. Enum.GetValues<ChangedItemKind>().Where(predicate: kind => kind < ChangedItemKind.Resume),
    ];

    /// <summary>The columns of a row that stay as they are when a user edits it.</summary>
    private static readonly string[] _columnsNoEditChanges = ["parent_id", "position", "created_at", "language"];

    private readonly ResumeApiFactory _host;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private ILibraryStore Store
    {
        get { return _host.Services.GetRequiredService<ILibraryStore>(); }
    }

    private static ChangeEntry EntryOf(ChangeSet change, Guid itemId)
    {
        return change.Entries.Where(predicate: entry => entry.ItemId == itemId).ShouldHaveSingleItem();
    }

    private static JsonElement Field(string? state, string name)
    {
        return JsonElement.Parse(json: state.ShouldNotBeNull()).GetProperty(propertyName: name);
    }

    private static (int Before, int After) PositionsOf(ChangeEntry entry)
    {
        return (
                Field(state: entry.Before, name: "position").GetInt32(),
                Field(state: entry.After, name: "position").GetInt32());
    }

    private static Dictionary<string, string> FieldsOf(string? state)
    {
        return JsonElement.Parse(json: state.ShouldNotBeNull()).EnumerateObject().ToDictionary(
                keySelector: field => field.Name,
                elementSelector: field => field.Value.ValueKind is JsonValueKind.String
                        ? field.Value.GetString().ShouldNotBeNull()
                        : field.Value.GetRawText(),
                comparer: StringComparer.Ordinal);
    }

    /// <summary>Reads the fields of a state that are columns of the row, so without the number of its format.</summary>
    private static Dictionary<string, string> StoredFieldsOf(string? state)
    {
        Dictionary<string, string> fields = FieldsOf(state: state);
        fields.Remove(key: "format").ShouldBeTrue();
        return fields;
    }

    /// <summary>Edits one item of every kind and the profile, and gives each of their fields another value.</summary>
    private static LibraryChangeResult EditOneOfEveryKind(UserLibrary library, LibraryFiller.Filled filled)
    {
        LibraryChangeResult[] results =
        [
            library.SaveProfile(
                    version: 1,
                    values: ProfileValues.Check(fullName: "Ada Byron", location: "Example City")
                            .Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.ContactIds[1],
                    version: 1,
                    values: ContactValues.Check(type: ContactType.Phone, value: "+00 555 0100", label: null)
                            .Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.JobIds[0],
                    version: 1,
                    values: JobValues.Check(company: "Other Ltd", description: "Sells examples")
                            .Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.RoleIds[0],
                    version: 1,
                    values: RoleValues.Check(title: "Architect", start: "2019-02", end: null, location: "Madrid")
                            .Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.BulletIds[0],
                    version: 1,
                    values: BulletValues.Check(runs: [new TextRun(text: "Rewrote it", isBold: true, link: null)])
                            .Values.ShouldNotBeNull()),
            .. EditOneOfEveryFlatKind(library: library, filled: filled),
            .. EditOneOfEveryGroupedKind(library: library, filled: filled),
        ];
        results.ShouldAllBe(elementPredicate: result => result.HasChanged);
        return results[^1];
    }

    /// <summary>
    /// Edits the first summary, education entry, spoken language, project and certification. Each had a value in every
    /// field, and every field gets another one or none.
    /// </summary>
    private static LibraryChangeResult[] EditOneOfEveryFlatKind(UserLibrary library, LibraryFiller.Filled filled)
    {
        return
        [
            library.Edit(
                    id: filled.SummaryIds[0],
                    version: 1,
                    values: SummaryValues.Check(runs: NewRuns(), label: null).Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.EducationIds[0],
                    version: 1,
                    values: EducationValues.Check(
                            qualification: "Degree in Joinery",
                            institution: "Other Polytechnic",
                            location: "Granada",
                            start: "2010",
                            end: null,
                            runs: null).Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.SpokenLanguageIds[0],
                    version: 1,
                    values: SpokenLanguageValues.Check(name: "Galician", level: LanguageLevel.B1)
                            .Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.ProjectIds[0],
                    version: 1,
                    values: ProjectValues.Check(
                            name: "Boat shed",
                            link: null,
                            start: null,
                            end: "2023",
                            runs: NewRuns()).Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.CertificationIds[0],
                    version: 1,
                    values: CertificationValues.Check(
                            name: "Safe climbing",
                            issuer: "Other Guild",
                            issued: null,
                            expires: "2026-05",
                            link: "https://example.test/climbing").Values.ShouldNotBeNull()),
        ];
    }

    /// <summary>Does the same for the first skill group, skill, custom section and custom item.</summary>
    private static LibraryChangeResult[] EditOneOfEveryGroupedKind(UserLibrary library, LibraryFiller.Filled filled)
    {
        return
        [
            library.Edit(
                    id: filled.SkillGroupIds[0],
                    version: 1,
                    values: SkillGroupValues.Check(name: "Machines").Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.SkillIds[0],
                    version: 1,
                    values: SkillValues.Check(name: "Band saw").Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.CustomSectionIds[0],
                    version: 1,
                    values: CustomSectionValues.Check(title: "Clubs").Values.ShouldNotBeNull()),
            library.Edit(
                    id: filled.CustomItemIds[0],
                    version: 1,
                    values: CustomItemValues.Check(
                            title: "Chess evening host",
                            subtitle: null,
                            start: "2017-03",
                            end: null,
                            runs: NewRuns()).Values.ShouldNotBeNull()),
        ];
    }

    private static TextRun[] NewRuns()
    {
        return [new TextRun(text: "Written again", isBold: false, link: null)];
    }

    /// <summary>Reads the columns of a row with their stored values, without the ones a state leaves out.</summary>
    private static Dictionary<string, string> ColumnsOf(ResumeDbContext context, object row)
    {
        return context.Entry(entity: row).Properties
                .Where(predicate: property => !_columnsOutsideAState.Contains(
                        value: property.Metadata.GetColumnName(),
                        comparer: StringComparer.Ordinal))
                .ToDictionary(
                        keySelector: property => property.Metadata.GetColumnName(),
                        elementSelector: property => TextOf(property: property.Metadata, value: property.CurrentValue),
                        comparer: StringComparer.Ordinal);
    }

    private static string TextOf(IProperty property, object? value)
    {
        return value switch
        {
            null => "null",
            bool flag => flag ? "true" : "false",
            DateTimeOffset moment => moment.ToString(
                    format: "yyyy-MM-ddTHH:mm:sszzz",
                    formatProvider: CultureInfo.InvariantCulture),
            Enum number => number.ToString(format: "D"),
            _ => Convert.ToString(
                    value: property.GetTypeMapping().Converter?.ConvertToProvider(arg: value) ?? value,
                    provider: CultureInfo.InvariantCulture).ShouldNotBeNull(),
        };
    }

    private async Task<Guid> AddAccountAsync()
    {
        return await TestAccounts.AddStoredAsync(factory: _host, email: "ada.lovelace@example.test");
    }

    private async Task<ResumeDbContext> OpenAsync(Guid accountId)
    {
        return await _host.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: Token);
    }

    private async Task<ChangeSet[]> ReadChangesAsync(Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        return await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: change => change.Entries)
                .OrderBy(keySelector: change => change.Number)
                .ToArrayAsync(cancellationToken: Token);
    }

    private async Task<ChangeSet[]> ReadChangesOfAsync(Guid accountId, Guid resumeId)
    {
        return
        [
            .. (await ReadChangesAsync(accountId: accountId)).Where(predicate: change =>
                    change.Scope is ChangeScope.Resume && change.ScopeId == resumeId),
        ];
    }

    /// <summary>Changes rows of a resume in one context, as one change of its scope.</summary>
    private async Task ChangeResumeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<ResumeDbContext, Task> change)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        await context.Set<ResumeRevision>().LoadAsync(cancellationToken: Token);
        await change(context);
        await ResumeFiller.SaveAsync(context: context, resumeId: resumeId, action: action);
    }

    /// <summary>Reads the columns of the only resume of an account and of its rows, by their ids.</summary>
    private async Task<Dictionary<Guid, Dictionary<string, string>>> ReadStoredResumeAsync(Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        Resume resume = await context.Set<Resume>().SingleAsync(cancellationToken: Token);
        ResumeItem[] items = await context.Set<ResumeItem>().ToArrayAsync(cancellationToken: Token);
        ResumeSection[] sections = await context.Set<ResumeSection>().ToArrayAsync(cancellationToken: Token);
        (Guid Id, object Row)[] rows =
        [
            (resume.Id, resume),
            .. items.Select(selector: row => (row.Id, (object)row)),
            .. sections.Select(selector: row => (row.Id, (object)row)),
        ];
        return rows.ToDictionary(
                keySelector: entry => entry.Id,
                elementSelector: entry => ColumnsOf(context: context, row: entry.Row));
    }

    /// <summary>Reads the columns of every item and of the profile, by the id that an entry gives the row.</summary>
    private async Task<Dictionary<Guid, Dictionary<string, string>>> ReadStoredAsync(Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        LibraryItem[] items = await context.Set<LibraryItem>().ToArrayAsync(cancellationToken: Token);
        Profile profile = await context.Set<Profile>().SingleAsync(cancellationToken: Token);
        Dictionary<Guid, Dictionary<string, string>> stored = items.ToDictionary(
                keySelector: item => item.Id,
                elementSelector: item => ColumnsOf(context: context, row: item));
        stored.Add(key: accountId, value: ColumnsOf(context: context, row: profile));
        return stored;
    }

    /// <summary>
    /// Deletes an item and expects one entry for each row that goes with it, with the row as it was stored before and
    /// with no state after.
    /// </summary>
    private async Task ShouldRecordTheDeletionAsync<TItem>(
            Guid accountId,
            ChangeAction action,
            Guid id,
            Guid[] deleted)
            where TItem : LibraryItem
    {
        Dictionary<Guid, Dictionary<string, string>> before = await ReadStoredAsync(accountId: accountId);

        LibraryChangeResult result = await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: action,
                change: library => library.Delete<TItem>(id: id, version: 1, deletedAt: _now));

        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Action.ShouldBe(expected: action);
        change.Entries.Select(selector: entry => entry.ItemId).ShouldBe(expected: deleted, ignoreOrder: true);
        foreach (ChangeEntry entry in change.Entries)
        {
            StoredFieldsOf(state: entry.Before).ShouldBe(expected: before[entry.ItemId], ignoreOrder: true);
            entry.After.ShouldBeNull();
        }
    }

    /// <summary>Turns a list of two items round, and expects an entry for each and the new order.</summary>
    private async Task ShouldRecordTheTurnAsync<TItem>(
            Guid accountId,
            ChangeAction action,
            Guid? parentId,
            IReadOnlyList<Guid> ids)
            where TItem : LibraryItem
    {
        Dictionary<Guid, Dictionary<string, string>> before = await ReadStoredAsync(accountId: accountId);
        Guid[] turned = [ids[1], ids[0]];

        LibraryChangeResult result = await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: action,
                change: library => library.Order<TItem>(parentId: parentId, ids: turned));

        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        Dictionary<Guid, Dictionary<string, string>> after = await ReadStoredAsync(accountId: accountId);
        ChangeSet change = (await ReadChangesAsync(accountId: accountId))[^1];
        change.Action.ShouldBe(expected: action);
        change.Entries.Select(selector: entry => entry.ItemId).ShouldBe(expected: ids, ignoreOrder: true);
        PositionsOf(entry: EntryOf(change: change, itemId: ids[0])).ShouldBe(expected: (1, 2));
        PositionsOf(entry: EntryOf(change: change, itemId: ids[1])).ShouldBe(expected: (2, 1));
        foreach (ChangeEntry entry in change.Entries)
        {
            StoredFieldsOf(state: entry.Before).ShouldBe(expected: before[entry.ItemId], ignoreOrder: true);
            StoredFieldsOf(state: entry.After).ShouldBe(expected: after[entry.ItemId], ignoreOrder: true);
            before[entry.ItemId].Except(second: after[entry.ItemId]).Select(selector: column => column.Key)
                    .ShouldBe(expected: ["position"]);
        }

        UserLibrary? read = await Store.ReadAsync(accountId: accountId, cancellationToken: Token);
        read.ShouldNotBeNull().ListOf<TItem>(parentId: parentId).Select(selector: item => item.Id)
                .ShouldBe(expected: turned);
    }

    private async Task<int?> ReadRevisionAsync(Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        LibraryCounter? counter = await context.Set<LibraryCounter>()
                .SingleOrDefaultAsync(cancellationToken: Token);
        return counter?.Revision;
    }

    private async Task<int> ReadRevisionOfAsync(Guid accountId, Guid resumeId)
    {
        await using ResumeDbContext context = await OpenAsync(accountId: accountId);
        ResumeRevision counter = await context.Set<ResumeRevision>()
                .SingleAsync(predicate: row => row.ResumeId == resumeId, cancellationToken: Token);
        return counter.Revision;
    }

    private async Task<LibraryChangeResult> EditJobAsync(Guid accountId, Guid jobId, int version, string company)
    {
        return await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobEdited,
                change: library => library.Edit(
                        id: jobId,
                        version: version,
                        values: LibraryFiller.JobOf(company: company)));
    }

    private async Task<LibraryChangeResult> OrderJobsAsync(Guid accountId, Guid[] ids)
    {
        return await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobsReordered,
                change: library => library.Order<Job>(parentId: null, ids: ids));
    }

    /// <summary>
    /// Fills the list of the jobs, or the library with bullets, when the refusal needs it, and tells how many changes
    /// the library has.
    /// </summary>
    private async Task<int> MakeRoomFullAsync(Guid accountId, LibraryChangeOutcome outcome)
    {
        if (outcome is not (LibraryChangeOutcome.ListFull or LibraryChangeOutcome.LibraryFull))
        {
            return 1;
        }

        int rolesOfAJob = outcome is LibraryChangeOutcome.ListFull ? 1 : 19;
        ItemSeed[][] parts = [.. LibraryFiller.NewSeeds(count: 2000).Chunk(size: rolesOfAJob + 1)];
        await LibraryFiller.ChangeAsync(
                factory: _host,
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: library => FillWithJobs(library: library, parts: parts));
        return 2;
    }

    /// <summary>Adds jobs of one size for as long as the library takes them, and gives the last one it took.</summary>
    private static LibraryChangeResult FillWithJobs(UserLibrary library, ItemSeed[][] parts)
    {
        LibraryChangeResult? last = null;
        foreach (ItemSeed[] part in parts)
        {
            LibraryChangeResult result = LibraryFiller.AddJob(
                    library: library,
                    job: part[0],
                    role: part[1],
                    company: "Full Ltd");
            if (!result.HasChanged)
            {
                break;
            }

            last = result;
            foreach (ItemSeed seed in part.Skip(count: 2))
            {
                library.Add(
                        parentId: part[0].Id,
                        seed: seed,
                        values: RoleValues.Check(title: "Lead", start: "2020", end: null, location: null)
                                .Values.ShouldNotBeNull());
            }
        }

        return last.ShouldNotBeNull();
    }
}
