using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// The check over the whole model of the host: every table is either one of user data, with its owner, its keys and
/// its filter, or on a short list with a reason. So a later table cannot forget what keeps the data of one account
/// from another. Small models with one mistake each prove that the check finds it.
/// </summary>
public sealed class OwnedModelTests
{
    /// <summary>
    /// Every table of the model belongs to an entity that names its owner, or it is on the list of exceptions, where
    /// each entry has a sentence as its reason. The five tables of the library are among the owned ones.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Model_EveryTable_IsOwnedOrOnTheListWithAReason()
    {
        await using var factory = new ResumeApiFactory();
        IModel model = ModelOf(factory: factory);

        string[] owned = [.. TablesOf(model: model, isOwned: true)];
        string[] notOwned = [.. TablesOf(model: model, isOwned: false)];

        _libraryTables.ShouldBeSubsetOf(expected: owned, comparer: StringComparer.Ordinal);
        notOwned.ShouldBe(expected: OwnedModelCheck.Exceptions.Keys, ignoreOrder: true);
        OwnedModelCheck.Exceptions.Values.ShouldAllBe(elementPredicate: reason =>
                reason.Length > ShortestReason && reason.EndsWith(value: '.'));
    }

    /// <summary>
    /// The list of exceptions holds the six tables of the accounts, the e-mail queue and the key ring. Each of them
    /// exists, and none is a table of the library or of its change log.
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
        exceptions.Intersect(second: _libraryTables, comparer: StringComparer.Ordinal).ShouldBeEmpty();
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
    /// is on the second list, where each of the three entries has a sentence as its reason. So a later kind of item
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

        recorded.ShouldBe(expected: ["library_item", "profile"], ignoreOrder: true);
        notRecorded.ShouldBe(expected: OwnedModelCheck.NotRecorded.Keys, ignoreOrder: true);
        OwnedModelCheck.NotRecorded.Count.ShouldBe(expected: 3);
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

        roots.Length.ShouldBeGreaterThanOrEqualTo(expected: _libraryTables.Length);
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

    private const int ShortestReason = 20;

    private static readonly string[] _libraryTables =
    [
        "library",
        "profile",
        "library_item",
        "change_set",
        "change_entry",
    ];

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
