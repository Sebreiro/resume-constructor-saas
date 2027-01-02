using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the committed migration chain: every migration runs down to the empty database and up again, a library
/// that was stored before the newest kinds keeps every row, one that holds the newest kinds stays in use after the way
/// down and after the way up, one that was stored before the resumes keeps every row and every table, a way down over
/// the resumes takes them and leaves the library with the whole log, and the model of the context holds no change that
/// a migration is missing for.
/// </summary>
public sealed class MigrationChainTests
{
    /// <summary>
    /// The chain is migrated down to the empty database, which runs the <c>Down</c> method of every migration,
    /// and up again. After the way down no migration is applied and the status route answers <c>NotReady</c>;
    /// after the way up every migration is applied and the route answers <c>Ready</c> again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_DownAndUpAgain_RoundTrips()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        IMigrator migrator = context.GetService<IMigrator>();
        string[] chain = [.. context.Database.GetMigrations()];

        await migrator.MigrateAsync(
                targetMigration: Migration.InitialDatabase,
                cancellationToken: TestContext.Current.CancellationToken);
        IEnumerable<string> appliedAfterDown = await context.Database.GetAppliedMigrationsAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        string? statusAfterDown = await GetStatusAsync(client: client);
        await migrator.MigrateAsync(cancellationToken: TestContext.Current.CancellationToken);
        IEnumerable<string> appliedAfterUp = await context.Database.GetAppliedMigrationsAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        string? statusAfterUp = await GetStatusAsync(client: client);

        chain.ShouldNotBeEmpty();
        appliedAfterDown.ShouldBeEmpty();
        statusAfterDown.ShouldBe(expected: "NotReady");
        appliedAfterUp.ShouldBe(expected: chain);
        statusAfterUp.ShouldBe(expected: "Ready");
    }

    /// <summary>
    /// The context that the <c>dotnet ef</c> commands get from the design-time factory reports no pending model
    /// change: the committed migrations hold the whole model, so a forgotten migration fails this test.
    /// </summary>
    [Fact]
    public void CreateDbContext_AtDesignTime_HasNoPendingModelChanges()
    {
        var factory = new DesignTimeContextFactory();

        using ResumeDbContext context = factory.CreateDbContext(args: []);

        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    /// <summary>
    /// A library that was stored before the migration <c>LibrarySections</c> goes through it, back and through it
    /// again, and keeps every row with every value: the ids, positions, versions and texts, a deleted item, the
    /// counter, the changes and their entries. The table of the items keeps its key, both foreign keys and its index,
    /// gets columns that may be empty and have no default, and no other table changes. The library then takes items of
    /// new kinds. No log entry of any level holds what the user typed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_LibraryStoredBeforeTheSections_KeepsEveryRowAndKey()
    {
        using var logs = new EveryLogEntry();
        await using var factory = new ResumeApiFactory(testServices: services => services
                .AddSingleton<ILoggerProvider>(implementationInstance: logs)
                .PostConfigure<LoggerFilterOptions>(configureOptions: options => options.Rules.Add(
                        item: new LoggerFilterRule(
                                providerName: typeof(EveryLogEntry).FullName,
                                categoryName: null,
                                logLevel: LogLevel.Trace,
                                filter: null))));
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: "ada.lovelace@example.test");
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        IMigrator migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(targetMigration: BeforeTheSections, cancellationToken: Token);
        await StoreTheFirstKindsAsync(factory: factory, accountId: accountId);
        IReadOnlyList<string> rows = await ReadTheFirstKindsAsync(factory: factory, accountId: accountId);
        IReadOnlyDictionary<string, string> schema = await ReadSchemaAsync(factory: factory);
        rows.Count.ShouldBe(expected: 24);

        await migrator.MigrateAsync(targetMigration: Sections, cancellationToken: Token);
        await ShouldHoldAtTheSectionsAsync(factory: factory, accountId: accountId, rows: rows);
        ShouldOnlyHaveNewColumns(schema: await ReadSchemaAsync(factory: factory), before: schema);

        await migrator.MigrateAsync(targetMigration: BeforeTheSections, cancellationToken: Token);
        (await ReadTheFirstKindsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        LinesOf(schema: await ReadSchemaAsync(factory: factory)).ShouldBe(
                expected: LinesOf(schema: schema),
                ignoreOrder: true);

        await migrator.MigrateAsync(targetMigration: Sections, cancellationToken: Token);
        await ShouldHoldAtTheSectionsAsync(factory: factory, accountId: accountId, rows: rows);
        ShouldOnlyHaveNewColumns(schema: await ReadSchemaAsync(factory: factory), before: schema);
        (await AddASkillAsync(factory: factory, accountId: accountId)).Outcome.ShouldBe(
                expected: LibraryChangeOutcome.Done);
        logs.Entries.ShouldContain(elementPredicate: entry => entry.Text.Contains(
                value: RebuiltTable,
                comparisonType: StringComparison.Ordinal));
        EveryLogEntry.ShouldHoldNone(
                entries: logs.Entries,
                secrets:
                [
                    .. _typedTexts.Select(selector: text => new LoggedSecret(name: "a typed text", value: text)),
                ]);
    }

    /// <summary>
    /// A library that holds items of every kind, also deleted ones, goes down to the migration before
    /// <c>LibrarySections</c> and up again. On the way down the items of the later kinds go, children and deleted ones
    /// too, so the build from before them loads the library and changes it. Every older item stays, and so does the
    /// whole log of the changes, which the earlier build reads too. After the way up this build loads the library and
    /// changes it as well.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_DownWithEveryKindStored_LeavesALibraryThatBothBuildsUse()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: "ada.lovelace@example.test");
        await StoreEveryKindAsync(factory: factory, accountId: accountId);
        IReadOnlyList<string> rows = await ReadTheFirstKindsAsync(factory: factory, accountId: accountId);
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        IMigrator migrator = context.GetService<IMigrator>();
        OwnedContexts earlier = EarlierBuild.ContextsOf(factory: factory);

        await migrator.MigrateAsync(targetMigration: BeforeTheSections, cancellationToken: Token);
        (await ReadTheFirstKindsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        (await ReadItemsAndLogAsync(contexts: earlier, accountId: accountId)).ShouldBe(
                expected: rows.Where(predicate: IsItemOrLog),
                ignoreOrder: true);
        (await AddAJobAsync(contexts: earlier, accountId: accountId)).Outcome.ShouldBe(
                expected: LibraryChangeOutcome.Done);

        rows = await ReadTheFirstKindsAsync(factory: factory, accountId: accountId);
        await migrator.MigrateAsync(cancellationToken: Token);
        await ShouldHoldAsync(factory: factory, accountId: accountId, rows: rows);
        (await AddASkillAsync(factory: factory, accountId: accountId)).Outcome.ShouldBe(
                expected: LibraryChangeOutcome.Done);
    }

    /// <summary>
    /// A library with every kind of item, its changes and deleted items, stored before the migration <c>Resumes</c>,
    /// goes through it, back and through it again, and keeps every row with every value: the ids, positions, versions
    /// and texts, the counter, the changes and their entries. The migration adds its four tables, which are empty,
    /// with three indexes, and the statement of no older table or index changes. The way back takes exactly these away.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_LibraryStoredBeforeTheResumes_KeepsEveryRowAndTable()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: "ada.lovelace@example.test");
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        IMigrator migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(targetMigration: Sections, cancellationToken: Token);
        await StoreEveryKindAsync(factory: factory, accountId: accountId);
        IReadOnlyList<string> rows = await ReadLibraryAndLogAsync(factory: factory, accountId: accountId);
        IReadOnlyDictionary<string, string> schema = await ReadSchemaAsync(factory: factory);

        await migrator.MigrateAsync(targetMigration: Resumes, cancellationToken: Token);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        (await CountResumeRowsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: [0, 0, 0, 0]);
        ShouldOnlyHaveTheResumes(schema: await ReadSchemaAsync(factory: factory), before: schema);

        await migrator.MigrateAsync(targetMigration: Sections, cancellationToken: Token);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        (await ReadSchemaAsync(factory: factory)).ShouldBe(expected: schema, ignoreOrder: true);

        await migrator.MigrateAsync(targetMigration: Resumes, cancellationToken: Token);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        ShouldOnlyHaveTheResumes(schema: await ReadSchemaAsync(factory: factory), before: schema);
    }

    /// <summary>
    /// An account with a resume goes down to the migration before <c>Resumes</c> and up again. The resume is gone with
    /// its rows and its counter. The library is the same, and so is the whole log: the change of the resume, which is
    /// in the scope 2, is still there with its entries, because the log has no key to a resume.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_DownAndUpWithAResume_LosesTheResumeAndKeepsItsChanges()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: "ada.lovelace@example.test");
        LibraryFiller.Filled library = await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        ResumeFiller.Filled filled = await ResumeFiller.FillAsync(factory: factory, library: library);
        IReadOnlyList<string> rows = await ReadLibraryAndLogAsync(factory: factory, accountId: accountId);
        int[] resumeRows = await CountResumeRowsAsync(factory: factory, accountId: accountId);
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        IMigrator migrator = context.GetService<IMigrator>();

        await migrator.MigrateAsync(targetMigration: Sections, cancellationToken: Token);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        await migrator.MigrateAsync(targetMigration: Resumes, cancellationToken: Token);

        resumeRows.ShouldBe(expected: [1, ResumeFiller.ItemRows, ResumeFiller.SectionRows, 1]);
        (await CountResumeRowsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: [0, 0, 0, 0]);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        ChangeSet change = await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: set => set.Entries)
                .SingleAsync(predicate: set => set.Scope == ChangeScope.Resume, cancellationToken: Token);
        change.ScopeId.ShouldBe(expected: filled.ResumeId);
        change.Entries.Count.ShouldBe(expected: 1 + ResumeFiller.ItemRows + ResumeFiller.SectionRows);
    }

    private const string BeforeTheSections = "20270101110349_Library";
    private const string Sections = "20270102010609_LibrarySections";
    private const string Resumes = "20270102110435_Resumes";
    private const string ItemTable = "library_item";

    /// <summary>The table into which the way down copies every row, so the log shows that it ran.</summary>
    private const string RebuiltTable = "ef_temp_library_item";

    /// <summary>Texts of the library that the test stores, from before and from after its edits.</summary>
    private static readonly string[] _typedTexts =
    [
        "Ada Byron",
        "First Ltd",
        "José Ltd",
        "Built \"it\"",
        "Rewrote it",
        "https://example.test/it",
        "Lathe",
    ];

    /// <summary>The tables and the indexes that the migration <c>Resumes</c> makes.</summary>
    private static readonly string[] _madeForTheResumes =
    [
        "resume",
        "resume_item",
        "resume_section",
        "resume_revision",
        "ix_resume_item_account_id_item_id",
        "ix_resume_item_account_id_resume_id_item_id",
        "ix_resume_section_account_id_resume_id_section",
    ];

    private static readonly DateTimeOffset _changedAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task<ResumeDbContext> OpenAsync(ResumeApiFactory factory, Guid accountId)
    {
        return await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: Token);
    }

    private static async Task SaveAsync(ResumeDbContext context, ChangeAction action)
    {
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Library,
                scopeId: context.OwnerId.ShouldNotBeNull(),
                action: action,
                changedAt: _changedAt));
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    /// <summary>
    /// Stores a library as it was before the sections: a profile, two contacts, a job, a role and a bullet, each with
    /// one edit, and a third contact that is deleted. The port of the library reads every kind at once and so needs the
    /// newest columns. One context that only adds and changes rows needs none of them.
    /// </summary>
    private static async Task StoreTheFirstKindsAsync(ResumeApiFactory factory, Guid accountId)
    {
        var library = new UserLibrary(accountId: accountId, profile: null, items: []);
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 6);
        library.SaveProfile(version: null, values: ProfileOf(fullName: "Ada Example"));
        library.Add(seed: seeds[0], values: ContactOf(value: "https://example.test/1"));
        library.Add(seed: seeds[1], values: ContactOf(value: "https://example.test/2"));
        library.Add(seed: seeds[2], values: ContactOf(value: "https://example.test/3"));
        LibraryFiller.AddJob(library: library, job: seeds[3], role: seeds[4], company: "First Ltd");
        library.Add(parentId: seeds[4].Id, seed: seeds[5], values: BulletOf(text: "Built \"it\""));
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        context.Add(entity: new LibraryCounter(accountId: accountId));
        context.Add(entity: library.Profile.ShouldNotBeNull());
        context.AddRange(entities: library.AddedItems);
        await SaveAsync(context: context, action: ChangeAction.BulletAdded);

        LibraryChangeResult[] edits =
        [
            library.SaveProfile(version: 1, values: ProfileOf(fullName: "Ada Byron")),
            library.Edit(id: seeds[0].Id, version: 1, values: ContactOf(value: "https://example.test/4")),
            library.Edit(id: seeds[1].Id, version: 1, values: ContactOf(value: "https://example.test/5")),
            library.Edit(id: seeds[3].Id, version: 1, values: LibraryFiller.JobOf(company: "José Ltd")),
            library.Edit(
                    id: seeds[4].Id,
                    version: 1,
                    values: RoleValues.Check(title: "Lead", start: "2019-02", end: null, location: null)
                            .Values.ShouldNotBeNull()),
            library.Edit(id: seeds[5].Id, version: 1, values: BulletOf(text: "Rewrote it")),
            library.Delete<Contact>(id: seeds[2].Id, version: 1, deletedAt: _changedAt),
        ];
        edits.ShouldAllBe(elementPredicate: edit => edit.HasChanged);
        await SaveAsync(context: context, action: ChangeAction.JobEdited);
    }

    /// <summary>
    /// Stores a library with every kind of item and deletes some of them: a summary, a skill of a group that stays, and
    /// a custom section with both of its items.
    /// </summary>
    private static async Task StoreEveryKindAsync(ResumeApiFactory factory, Guid accountId)
    {
        LibraryFiller.Filled filled = await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.CustomSectionDeleted,
                change: library =>
                {
                    library.Delete<Summary>(id: filled.SummaryIds[0], version: 1, deletedAt: _changedAt);
                    library.Delete<Skill>(id: filled.SkillIds[0], version: 1, deletedAt: _changedAt);
                    return library.Delete<CustomSection>(
                            id: filled.CustomSectionIds[0],
                            version: 1,
                            deletedAt: _changedAt);
                });
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        LibraryItem[] items = await context.Set<LibraryItem>()
                .IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])
                .ToArrayAsync(cancellationToken: Token);
        items.Select(selector: item => item.Kind).Distinct().ShouldBe(
                expected: Enum.GetValues<LibraryItemKind>(),
                ignoreOrder: true);
        items.Count(predicate: item => item.DeletedAt is not null).ShouldBe(expected: 5);
    }

    private static async Task<LibraryChangeResult> AddAJobAsync(OwnedContexts contexts, Guid accountId)
    {
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 2);
        var store = new LibraryStore(
                contexts: contexts,
                clock: TimeProvider.System,
                logger: NullLogger<LibraryStore>.Instance);
        LibraryChangeResult? result = await store.ChangeAsync(
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: (library, _) => LibraryFiller.AddJob(
                        library: library,
                        job: seeds[0],
                        role: seeds[1],
                        company: "Third Ltd"),
                cancellationToken: Token);
        return result.ShouldNotBeNull();
    }

    private static ProfileValues ProfileOf(string fullName)
    {
        return ProfileValues.Check(fullName: fullName, location: "Madrid").Values.ShouldNotBeNull();
    }

    private static ContactValues ContactOf(string value)
    {
        return ContactValues.Check(type: ContactType.Other, value: value, label: "Site").Values.ShouldNotBeNull();
    }

    private static BulletValues BulletOf(string text)
    {
        return BulletValues.Check(runs: [new TextRun(text: text, isBold: true, link: "https://example.test/it")])
                .Values.ShouldNotBeNull();
    }

    /// <summary>
    /// Reads the rows that <see cref="StoredLibraryRows"/> reads, in its form, kind by kind. So it needs the columns of
    /// these kinds only, and reads the same from a database before and after the newest kinds.
    /// </summary>
    private static async Task<IReadOnlyList<string>> ReadTheFirstKindsAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        return
        [
            .. await LinesOfAsync<LibraryCounter>(context: context),
            .. await LinesOfAsync<Profile>(context: context),
            .. await LinesOfAsync<Contact>(context: context),
            .. await LinesOfAsync<Job>(context: context),
            .. await LinesOfAsync<Role>(context: context),
            .. await LinesOfAsync<Bullet>(context: context),
            .. await LinesOfAsync<ChangeSet>(context: context),
            .. await LinesOfAsync<ChangeEntry>(context: context),
        ];
    }

    /// <summary>Reads every item at once, as the store does, and also the deleted ones, with the whole log.</summary>
    private static async Task<IReadOnlyList<string>> ReadItemsAndLogAsync(OwnedContexts contexts, Guid accountId)
    {
        await using ResumeDbContext context = await contexts.OpenAsync(accountId: accountId, cancellationToken: Token);
        return
        [
            .. await LinesOfAsync<LibraryItem>(context: context),
            .. await LinesOfAsync<ChangeSet>(context: context),
            .. await LinesOfAsync<ChangeEntry>(context: context),
        ];
    }

    /// <summary>
    /// Reads every row of the library of an account with the whole log. It asks for no table of a resume, so it reads
    /// the same before and after the migration <c>Resumes</c>.
    /// </summary>
    private static async Task<IReadOnlyList<string>> ReadLibraryAndLogAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        return
        [
            .. await LinesOfAsync<LibraryCounter>(context: context),
            .. await LinesOfAsync<Profile>(context: context),
            .. await ReadItemsAndLogAsync(
                    contexts: factory.Services.GetRequiredService<OwnedContexts>(),
                    accountId: accountId),
        ];
    }

    /// <summary>Counts the resumes of an account, also the deleted ones, their rows and their counters.</summary>
    private static async Task<int[]> CountResumeRowsAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        return
        [
            await context.Set<Resume>()
                    .IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])
                    .CountAsync(cancellationToken: Token),
            await context.Set<ResumeItem>().CountAsync(cancellationToken: Token),
            await context.Set<ResumeSection>().CountAsync(cancellationToken: Token),
            await context.Set<ResumeRevision>().CountAsync(cancellationToken: Token),
        ];
    }

    private static bool IsItemOrLog(string line)
    {
        return line.StartsWith(value: $"{ItemTable}:", comparisonType: StringComparison.Ordinal)
                || line.StartsWith(value: "change_", comparisonType: StringComparison.Ordinal);
    }

    private static async Task<string[]> LinesOfAsync<TEntity>(ResumeDbContext context)
            where TEntity : class, IOwnedEntity
    {
        TEntity[] rows = await context.Set<TEntity>()
                .IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])
                .ToArrayAsync(cancellationToken: Token);
        return [.. rows.Select(selector: row => LineOf(row: context.Entry(entity: row)))];
    }

    private static string LineOf(EntityEntry row)
    {
        IEnumerable<string> columns = row.Properties.Select(selector: property =>
        {
            object? stored = property.CurrentValue is null
                    ? null
                    : property.Metadata.GetTypeMapping().Converter?.ConvertToProvider(arg: property.CurrentValue)
                            ?? property.CurrentValue;
            return string.Create(
                    provider: CultureInfo.InvariantCulture,
                    handler: $"{property.Metadata.GetColumnName()}={stored}");
        });
        return $"{row.Metadata.GetTableName()}: {string.Join(separator: "; ", values: columns)}";
    }

    /// <summary>Reads every table and every index of the database with the statement that made it.</summary>
    private static async Task<IReadOnlyDictionary<string, string>> ReadSchemaAsync(ResumeApiFactory factory)
    {
        await using var context = new SchemaContext(file: factory.Services.GetRequiredService<DatabaseFile>());
        return await context.Set<SchemaObject>()
                .Where(predicate: entry => entry.Statement != null)
                .ToDictionaryAsync(
                        keySelector: entry => entry.Name,
                        elementSelector: entry => entry.Statement.ShouldNotBeNull(),
                        comparer: StringComparer.Ordinal,
                        cancellationToken: Token);
    }

    private static IEnumerable<string> LinesOf(IEnumerable<KeyValuePair<string, string>> schema)
    {
        return schema.SelectMany(selector: entry => PartsOf(statement: entry.Value)
                .Select(selector: part => $"{entry.Key}: {part}"));
    }

    private static IEnumerable<string> PartsOf(string statement)
    {
        return statement.Split(separator: '\n').Select(selector: line => line.Trim().TrimEnd(trimChar: ','));
    }

    private static void ShouldOnlyHaveNewColumns(
            IReadOnlyDictionary<string, string> schema,
            IReadOnlyDictionary<string, string> before)
    {
        string items = schema[ItemTable];
        string itemsBefore = before[ItemTable];

        PartsOf(statement: itemsBefore).ShouldAllBe(elementPredicate: part =>
                items.Contains(value: part, comparisonType: StringComparison.Ordinal));
        items.Split(separator: "NOT NULL").Length.ShouldBe(expected: itemsBefore.Split(separator: "NOT NULL").Length);
        items.ShouldNotContain(expected: "DEFAULT", caseSensitivity: Case.Insensitive);
        schema.Where(predicate: entry => !IsItemTable(entry: entry)).ShouldBe(
                expected: before.Where(predicate: entry => !IsItemTable(entry: entry)),
                ignoreOrder: true);
    }

    private static void ShouldOnlyHaveTheResumes(
            IReadOnlyDictionary<string, string> schema,
            IReadOnlyDictionary<string, string> before)
    {
        schema.Keys.Except(second: before.Keys, comparer: StringComparer.Ordinal).ShouldBe(
                expected: _madeForTheResumes,
                ignoreOrder: true);
        schema.Where(predicate: entry => before.ContainsKey(key: entry.Key)).ShouldBe(
                expected: before,
                ignoreOrder: true);
    }

    private static bool IsItemTable(KeyValuePair<string, string> entry)
    {
        return string.Equals(a: entry.Key, b: ItemTable, comparisonType: StringComparison.Ordinal);
    }

    private static async Task ShouldHoldAsync(ResumeApiFactory factory, Guid accountId, IReadOnlyList<string> rows)
    {
        (await ReadTheFirstKindsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBe(
                expected: rows,
                ignoreOrder: true);
    }

    /// <summary>
    /// The same proof for a database at the migration <c>LibrarySections</c>, which has no table of a resume yet.
    /// </summary>
    private static async Task ShouldHoldAtTheSectionsAsync(
            ResumeApiFactory factory,
            Guid accountId,
            IReadOnlyList<string> rows)
    {
        (await ReadTheFirstKindsAsync(factory: factory, accountId: accountId)).ShouldBe(expected: rows);
        (await ReadLibraryAndLogAsync(factory: factory, accountId: accountId)).ShouldBe(
                expected: rows,
                ignoreOrder: true);
    }

    private static async Task<LibraryChangeResult> AddASkillAsync(ResumeApiFactory factory, Guid accountId)
    {
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: 2);
        return await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.SkillAdded,
                change: library =>
                {
                    library.Add(
                            seed: seeds[0],
                            values: SkillGroupValues.Check(name: "Tools").Values.ShouldNotBeNull());
                    return library.Add(
                            parentId: seeds[0].Id,
                            seed: seeds[1],
                            values: SkillValues.Check(name: "Lathe").Values.ShouldNotBeNull());
                });
    }

    private static async Task<string?> GetStatusAsync(HttpClient client)
    {
        string body = await client.GetStringAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json: body);
        return document.RootElement.GetProperty(propertyName: "status").GetString();
    }

    /// <summary>A table or an index, as the database engine lists it in its own table <c>sqlite_master</c>.</summary>
    private sealed class SchemaObject
    {
        public string Name { get; private set; } = string.Empty;

        /// <summary>The statement that made it, or nothing for an index that the engine made for a key.</summary>
        public string? Statement { get; private set; }
    }

    private sealed class SchemaContext : DbContext
    {
        public SchemaContext(DatabaseFile file)
        {
            _file = file;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            DatabaseProvider.Configure(builder: optionsBuilder, file: _file);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SchemaObject>(buildAction: entry =>
            {
                entry.HasNoKey().ToView(name: "sqlite_master");
                entry.Property(propertyExpression: row => row.Name).HasColumnName(name: "name");
                entry.Property(propertyExpression: row => row.Statement).HasColumnName(name: "sql");
            });
        }

        private readonly DatabaseFile _file;
    }
}
