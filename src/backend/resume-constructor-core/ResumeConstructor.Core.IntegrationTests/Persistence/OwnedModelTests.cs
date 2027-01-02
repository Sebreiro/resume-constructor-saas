using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// The check over the whole model of the host: every table is either one of user data, with its owner, its keys and
/// its filter, or on a short list with a reason. So a later table cannot forget what keeps the data of one account
/// from another. Small models with one mistake each prove that the check finds it. The tables of a resume name rows of
/// other tables, so the database itself is asked here whether it refuses what their keys forbid.
/// </summary>
public sealed class OwnedModelTests
{
    /// <summary>
    /// Every table of the model belongs to an entity that names its owner, or it is on the list of exceptions, where
    /// each entry has a sentence as its reason. The nine tables of a library and its resumes are among the owned ones.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_EveryTable_IsOwnedOrOnTheListWithAReason()
    {
        await using var factory = new ResumeApiFactory();
        IModel model = ModelOf(factory: factory);

        string[] owned = [.. TablesOf(model: model, isOwned: true)];
        string[] notOwned = [.. TablesOf(model: model, isOwned: false)];

        _userTables.ShouldBeSubsetOf(expected: owned, comparer: StringComparer.Ordinal);
        notOwned.ShouldBe(expected: OwnedModelCheck.Exceptions.Keys, ignoreOrder: true);
        OwnedModelCheck.Exceptions.Values.ShouldAllBe(elementPredicate: reason =>
                reason.Length > ShortestReason && reason.EndsWith(value: '.'));
    }

    /// <summary>
    /// The list of exceptions holds the six tables of the accounts, the e-mail queue and the key ring. Each of them
    /// exists, and none is a table of the library, of a resume or of their change log.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_ListOfExceptions_NamesOnlyTablesThatExistAndNoTableOfALibrary()
    {
        await using var factory = new ResumeApiFactory();
        IModel model = ModelOf(factory: factory);

        string[] exceptions = [.. OwnedModelCheck.Exceptions.Keys];

        exceptions.Length.ShouldBe(expected: 6);
        exceptions.ShouldBeSubsetOf(
                expected: TablesOf(model: model, isOwned: false),
                comparer: StringComparer.Ordinal);
        exceptions.Intersect(second: TablesOf(model: model, isOwned: true), comparer: StringComparer.Ordinal)
                .ShouldBeEmpty();
        exceptions.Intersect(second: _userTables, comparer: StringComparer.Ordinal).ShouldBeEmpty();
    }

    /// <summary>
    /// The check finds nothing in the model of the host. So every owned table has the column <c>account_id</c>, which
    /// is never empty; a foreign key to <c>account</c> that deletes its rows with the account; a primary key and
    /// foreign keys that start with the owner, which delete nothing by themselves; and the filter <c>owner</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_OwnedTable_HasAColumnAKeyAndTheFilter()
    {
        await using var factory = new ResumeApiFactory();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: ModelOf(factory: factory));

        findings.ShouldBeEmpty();
    }

    /// <summary>
    /// Every owned table is recorded by the change log, so each class that it stores has a writer of its state, or it
    /// is on the second list, where each of the four entries has a sentence as its reason. So a later kind of item
    /// and a later table cannot be stored without a record.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_OwnedTable_IsRecordedOrOnTheSecondList()
    {
        await using var factory = new ResumeApiFactory();
        IEntityType[] stored =
        [
            .. ModelOf(factory: factory).GetEntityTypes().Where(predicate: entity =>
                    IsOwned(entity: entity) && !entity.ClrType.IsAbstract),
        ];

        string[] recorded = [.. TablesOf(entities: stored.Where(predicate: IsRecorded))];
        string[] notRecorded = [.. TablesOf(entities: stored.Where(predicate: entity => !IsRecorded(entity: entity)))];

        recorded.ShouldBe(
                expected: ["library_item", "profile", "resume", "resume_item", "resume_section"],
                ignoreOrder: true);
        notRecorded.ShouldBe(expected: OwnedModelCheck.NotRecorded.Keys, ignoreOrder: true);
        OwnedModelCheck.NotRecorded.Count.ShouldBe(expected: 4);
        OwnedModelCheck.NotRecorded.Values.ShouldAllBe(elementPredicate: reason =>
                reason.Length > ShortestReason && reason.EndsWith(value: '.'));
    }

    /// <summary>
    /// The filter of every owned table compares the owner of a row with the property of the context that holds its
    /// owner. The model is shared by every context, so a filter that held the id itself would show the data of one
    /// account to all others.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_FilterOfAnOwnedTable_ReadsTheOwnerOfTheContext()
    {
        await using var factory = new ResumeApiFactory();
        IEntityType[] roots =
        [
            .. ModelOf(factory: factory).GetEntityTypes().Where(predicate: entity =>
                    entity.BaseType is null && IsOwned(entity: entity)),
        ];

        roots.Length.ShouldBeGreaterThanOrEqualTo(expected: _userTables.Length);
        foreach (IEntityType root in roots)
        {
            LambdaExpression filter = root.FindDeclaredQueryFilter(filterKey: OwnerFilter.Name)
                    .ShouldNotBeNull().Expression.ShouldNotBeNull();
            BinaryExpression comparison = filter.Body.ShouldBeAssignableTo<BinaryExpression>().ShouldNotBeNull();
            MemberExpression rowOwner = comparison.Left.ShouldBeAssignableTo<UnaryExpression>().ShouldNotBeNull()
                    .Operand.ShouldBeAssignableTo<MemberExpression>().ShouldNotBeNull();
            MemberExpression contextOwner = comparison.Right.ShouldBeAssignableTo<MemberExpression>()
                    .ShouldNotBeNull();

            comparison.NodeType.ShouldBe(expected: ExpressionType.Equal);
            rowOwner.Member.Name.ShouldBe(expected: nameof(IOwnedEntity.AccountId));
            rowOwner.Expression.ShouldBe(expected: filter.Parameters.ShouldHaveSingleItem());
            contextOwner.Member.DeclaringType.ShouldBe(expected: typeof(ResumeDbContext));
            contextOwner.Member.Name.ShouldBe(expected: nameof(ResumeDbContext.OwnerId));
        }
    }

    /// <summary>
    /// A table of user data without the owner column is found, whether its entity names no owner at all or its
    /// mapping leaves the column out.
    /// </summary>
    [Fact]
    public void Check_SampleWithoutTheOwnerColumn_FindsIt()
    {
        using var context = new SampleWithoutOwnerContext();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: context.Model);

        findings.ShouldBe(
                expected:
                [
                    "forgotten_note: has no owner and is not on the list of exceptions",
                    "unmapped_note: has no column account_id that is never empty",
                ],
                ignoreOrder: true);
    }

    /// <summary>A table of user data that has everything but the filter is found, and for nothing else.</summary>
    [Fact]
    public void Check_SampleWithoutTheFilter_FindsIt()
    {
        using var context = new SampleWithoutFilterContext();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: context.Model);

        findings.ShouldBe(expected: ["open_note: has no filter owner"]);
    }

    /// <summary>
    /// A foreign key between two owned rows with the delete rule <c>Restrict</c> is found, and nothing else is: with
    /// it the database refuses to delete the account.
    /// </summary>
    [Fact]
    public void Check_SampleWithRestrict_FindsIt()
    {
        using var context = new SampleWithRestrictContext();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: context.Model);

        findings.ShouldBe(expected: ["note: has a delete rule on the foreign key to note"]);
    }

    /// <summary>
    /// A table of user data whose keys leave the owner out is found: the primary key, the foreign key to its parent,
    /// and the foreign key to the account, which is missing.
    /// </summary>
    [Fact]
    public void Check_SampleWithKeysWithoutTheOwner_FindsIt()
    {
        using var context = new SampleWithLooseKeysContext();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: context.Model);

        findings.ShouldBe(
                expected:
                [
                    "note: has a primary key that does not start with the owner",
                    "note: has no foreign key to account that deletes its rows",
                    "note: has a foreign key to note that does not start with the owner",
                ],
                ignoreOrder: true);
    }

    /// <summary>
    /// A kind of an owned entity that is stored in a second table is found: the key to the account and the filter are
    /// only on the first one, and the key that EF Core adds between the two deletes rows by itself.
    /// </summary>
    [Fact]
    public void Check_SampleWithASecondTable_FindsIt()
    {
        using var context = new SampleWithSecondTableContext();

        IReadOnlyList<string> findings = OwnedModelCheck.Find(model: context.Model);

        findings.ShouldBe(
                expected:
                [
                    "long_note: is a second table of one entity, and the filter is only on the first",
                    "long_note: has a delete rule on the foreign key to note",
                ],
                ignoreOrder: true);
    }

    /// <summary>
    /// The database refuses a second row about the same item, and about the same fixed section, in one resume. The same
    /// item and the same sections in two resumes of one account are stored twice.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_SecondRowAboutOneThingInAResume_IsRefusedByTheDatabase()
    {
        await using var factory = new ResumeApiFactory();
        LibraryFiller.Filled library = await AddLibraryAsync(factory: factory, email: Email);
        ResumeFiller.Filled first = await ResumeFiller.FillAsync(factory: factory, library: library);
        ResumeFiller.Filled second = await ResumeFiller.FillAsync(factory: factory, library: library, name: "Other");
        Resume resume = ResumeWith(accountId: library.LibraryId, id: first.ResumeId);

        DbUpdateException secondItem = await ShouldBeRefusedAsync(
                factory: factory,
                row: ResumeFiller.NewItem(resume: resume, itemId: first.ShownItemId));
        DbUpdateException secondSection = await ShouldBeRefusedAsync(
                factory: factory,
                row: ResumeFiller.NewSection(resume: resume, section: FixedSection.Skills, position: 9));

        DatabaseProvider.IsKeyTaken(error: secondItem).ShouldBeTrue();
        DatabaseProvider.IsKeyTaken(error: secondSection).ShouldBeTrue();
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: library.LibraryId);
        ResumeItem[] items = await context.Set<ResumeItem>().ToArrayAsync(cancellationToken: Token);
        items.Length.ShouldBe(expected: 2 * ResumeFiller.ItemRows);
        items.Where(predicate: row => row.ItemId == first.ShownItemId).Select(selector: row => row.ResumeId)
                .ShouldBe(expected: [first.ResumeId, second.ResumeId], ignoreOrder: true);
        (await context.Set<ResumeSection>().CountAsync(cancellationToken: Token)).ShouldBe(
                expected: 2 * ResumeFiller.SectionRows);
    }

    /// <summary>
    /// The database refuses a row of a resume that names an item of another account, and every row that names a resume
    /// of another account: one about an item, one about a section and a counter. The same row with the own ids is
    /// stored. Each row has the right owner, so no check on the owner sees the mistake.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_RowOfAResumeThatNamesAnotherAccount_IsRefusedByTheDatabase()
    {
        await using var factory = new ResumeApiFactory();
        LibraryFiller.Filled own = await AddLibraryAsync(factory: factory, email: Email);
        LibraryFiller.Filled foreign = await AddLibraryAsync(factory: factory, email: OtherEmail);
        ResumeFiller.Filled ownResume = await ResumeFiller.FillAsync(factory: factory, library: own);
        ResumeFiller.Filled foreignResume = await ResumeFiller.FillAsync(factory: factory, library: foreign);
        Resume resume = ResumeWith(accountId: own.LibraryId, id: ownResume.ResumeId);
        Resume stolen = ResumeWith(accountId: own.LibraryId, id: foreignResume.ResumeId);
        object[] refused =
        [
            ResumeFiller.NewItem(resume: resume, itemId: foreign.JobIds[1]),
            ResumeFiller.NewItem(resume: stolen, itemId: own.JobIds[1]),
            ResumeFiller.NewSection(resume: stolen, section: FixedSection.Projects, position: 1),
            new ResumeRevision(accountId: own.LibraryId, resumeId: foreignResume.ResumeId),
        ];
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: own.LibraryId);

        foreach (object row in refused)
        {
            DbUpdateException error = await ShouldBeRefusedAsync(factory: factory, row: row);
            DatabaseProvider.IsNamedRowMissing(error: error).ShouldBeTrue(customMessage: row.GetType().Name);
        }

        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: own.LibraryId)).ShouldBe(expected: before);
        await AddUnguardedAsync(
                factory: factory,
                row: ResumeFiller.NewItem(resume: resume, itemId: own.JobIds[1]));
    }

    /// <summary>
    /// A query of an account gives its own resumes that are not deleted, with their rows, and nothing of another
    /// account, by no set and by no key. A resume that is marked as deleted stays stored with its rows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Read_ResumesOfTwoAccounts_GivesOnlyTheOwnOnesThatExist()
    {
        await using var factory = new ResumeApiFactory();
        LibraryFiller.Filled own = await AddLibraryAsync(factory: factory, email: Email);
        LibraryFiller.Filled foreign = await AddLibraryAsync(factory: factory, email: OtherEmail);
        ResumeFiller.Filled live = await ResumeFiller.FillAsync(factory: factory, library: own);
        ResumeFiller.Filled deleted = await ResumeFiller.FillAsync(factory: factory, library: own, name: "Old one");
        ResumeFiller.Filled other = await ResumeFiller.FillAsync(factory: factory, library: foreign);
        await DeleteResumeAsync(factory: factory, accountId: own.LibraryId, resumeId: deleted.ResumeId);
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own.LibraryId);
        IQueryable<Resume> resumes = context.Set<Resume>();

        (await IdsOfAsync(resumes: resumes)).ShouldBe(expected: [live.ResumeId]);
        (await IdsOfAsync(resumes: resumes.IgnoreQueryFilters(filterKeys: [LibraryItemMapping.DeletedFilterName])))
                .ShouldBe(expected: [live.ResumeId, deleted.ResumeId], ignoreOrder: true);
        (await context.FindAsync<Resume>(keyValues: [own.LibraryId, deleted.ResumeId], cancellationToken: Token))
                .ShouldBeNull();
        (await context.FindAsync<Resume>(keyValues: [foreign.LibraryId, other.ResumeId], cancellationToken: Token))
                .ShouldBeNull();
        Guid[] named =
        [
            .. await context.Set<ResumeItem>().Select(selector: row => row.ResumeId)
                    .ToArrayAsync(cancellationToken: Token),
            .. await context.Set<ResumeSection>().Select(selector: row => row.ResumeId)
                    .ToArrayAsync(cancellationToken: Token),
            .. await context.Set<ResumeRevision>().Select(selector: row => row.ResumeId)
                    .ToArrayAsync(cancellationToken: Token),
        ];
        named.Length.ShouldBe(expected: 2 * (ResumeFiller.ItemRows + ResumeFiller.SectionRows + 1));
        named.Distinct().ShouldBe(expected: [live.ResumeId, deleted.ResumeId], ignoreOrder: true);
    }

    private const int ShortestReason = 20;
    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";

    private static readonly string[] _userTables =
    [
        "library",
        "profile",
        "library_item",
        "resume",
        "resume_item",
        "resume_section",
        "resume_revision",
        "change_set",
        "change_entry",
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task<LibraryFiller.Filled> AddLibraryAsync(ResumeApiFactory factory, string email)
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: email);
        return await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
    }

    private static async Task<ResumeDbContext> OpenAsync(ResumeApiFactory factory, Guid accountId)
    {
        return await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: Token);
    }

    /// <summary>Makes a resume with a given id, which is never stored: its rows take the two ids from it.</summary>
    private static Resume ResumeWith(Guid accountId, Guid id)
    {
        return new Resume(
                seed: new ItemSeed(id: id, createdAt: DateTimeOffset.UnixEpoch),
                accountId: accountId,
                values: ResumeNameValues.Check(name: ResumeFiller.Name).Values.ShouldNotBeNull());
    }

    private static async Task DeleteResumeAsync(ResumeApiFactory factory, Guid accountId, Guid resumeId)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        await context.Set<ResumeRevision>().LoadAsync(cancellationToken: Token);
        Resume resume = await context.Set<Resume>()
                .SingleAsync(predicate: row => row.Id == resumeId, cancellationToken: Token);
        resume.MarkDeleted(deletedAt: resume.CreatedAt);
        await ResumeFiller.SaveAsync(context: context, resumeId: resumeId, action: ChangeAction.ResumeDeleted);
    }

    private static async Task<Guid[]> IdsOfAsync(IQueryable<Resume> resumes)
    {
        return await resumes.Select(selector: resume => resume.Id).ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<DbUpdateException> ShouldBeRefusedAsync(ResumeApiFactory factory, object row)
    {
        return await Should.ThrowAsync<DbUpdateException>(
                actual: () => AddUnguardedAsync(factory: factory, row: row));
    }

    /// <summary>Saves a row with the mapping of the product and without the guards of its context.</summary>
    private static async Task AddUnguardedAsync(ResumeApiFactory factory, object row)
    {
        await using var context = new UnguardedContext(file: factory.Services.GetRequiredService<DatabaseFile>());
        context.Add(entity: row);
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    private static IModel ModelOf(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        using ResumeDbContext context = contexts.CreateDbContext();
        return context.Model;
    }

    private static IEnumerable<string> TablesOf(IModel model, bool isOwned)
    {
        return TablesOf(entities: model.GetEntityTypes()
                .Where(predicate: entity => IsOwned(entity: entity) == isOwned));
    }

    private static IEnumerable<string> TablesOf(IEnumerable<IEntityType> entities)
    {
        return entities
                .Select(selector: entity => entity.GetTableName() ?? entity.DisplayName())
                .Distinct(comparer: StringComparer.Ordinal);
    }

    private static bool IsRecorded(IEntityType entity)
    {
        return StateWriters.Find(rowType: entity.ClrType) is not null;
    }

    private static bool IsOwned(IEntityType entity)
    {
        return typeof(IOwnedEntity).IsAssignableFrom(c: entity.ClrType);
    }

    private static void ConfigureSample(DbContextOptionsBuilder optionsBuilder)
    {
        DatabaseProvider.Configure(builder: optionsBuilder, file: new DatabaseFile(fullPath: "never-opened.db"));
    }

    private static EntityTypeBuilder<Note> MapNote(ModelBuilder modelBuilder)
    {
        EntityTypeBuilder<Note> note = modelBuilder.Entity<Note>();
        note.ToTable(name: "note");
        note.Property(propertyExpression: row => row.AccountId).HasColumnName(name: "account_id");
        note.HasQueryFilter(filterKey: OwnerFilter.Name, filter: row => row.AccountId == Guid.Empty);
        return note;
    }

    private static void MapOwnerKeys(ModelBuilder modelBuilder, EntityTypeBuilder<Note> note)
    {
        modelBuilder.Entity<Owner>().ToTable(name: "account");
        note.HasKey(keyExpression: row => new { row.AccountId, row.Id });
        note.HasOne<Owner>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => row.AccountId)
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
    }

    /// <summary>The mapping of the product alone, so only the database can refuse a row.</summary>
    private sealed class UnguardedContext : DbContext
    {
        public UnguardedContext(DatabaseFile file)
        {
            _file = file;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            DatabaseProvider.Configure(builder: optionsBuilder, file: _file);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(assembly: typeof(ResumeDbContext).Assembly);
        }

        private readonly DatabaseFile _file;
    }

    private sealed class Owner
    {
        public Guid Id { get; private set; }
    }

    private class Note : IOwnedEntity
    {
        public Guid Id { get; private set; }

        public Guid AccountId { get; private set; }

        public Guid? ParentId { get; private set; }
    }

    private sealed class LongNote : Note;

    private sealed class SampleWithRestrictContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            ConfigureSample(optionsBuilder: optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            EntityTypeBuilder<Note> note = MapNote(modelBuilder: modelBuilder);
            MapOwnerKeys(modelBuilder: modelBuilder, note: note);
            note.HasOne<Note>()
                    .WithMany()
                    .HasForeignKey(foreignKeyExpression: row => new { row.AccountId, row.ParentId })
                    .OnDelete(deleteBehavior: DeleteBehavior.Restrict);
        }
    }

    private sealed class SampleWithLooseKeysContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            ConfigureSample(optionsBuilder: optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            EntityTypeBuilder<Note> note = MapNote(modelBuilder: modelBuilder);
            note.HasKey(keyExpression: row => row.Id);
            note.HasOne<Note>()
                    .WithMany()
                    .HasForeignKey(foreignKeyExpression: row => row.ParentId)
                    .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        }
    }

    private sealed class SampleWithSecondTableContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            ConfigureSample(optionsBuilder: optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            MapOwnerKeys(modelBuilder: modelBuilder, note: MapNote(modelBuilder: modelBuilder));
            modelBuilder.Entity<LongNote>().ToTable(name: "long_note");
        }
    }
}
