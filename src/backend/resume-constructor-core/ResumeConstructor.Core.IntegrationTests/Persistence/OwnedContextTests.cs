using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of what a context that was opened for an account reads: its own rows of every table with user data, and no
/// row of anybody else, whatever way a query takes. The tests store a full library for each account, so every owned
/// table holds rows of both, and they look at the rows of every owner with the query filters lifted, which no
/// production code can do.
/// </summary>
public sealed class OwnedContextTests
{
    /// <summary>
    /// Two contexts that are open at the same time for two accounts share one model, and each reads only the rows of
    /// its own account: through the set of every owned entity and of every kind of item, by the key of a row of the
    /// other account, and with the entries that are included into a change. The first one reads the same again after
    /// the second one has read.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Read_TwoOwnersInTurn_EachSeesOnlyItsOwnRows()
    {
        await using var factory = new ResumeApiFactory();
        StoredLibrary first = await AddFullLibraryAsync(factory: factory, email: Email);
        StoredLibrary second = await AddFullLibraryAsync(factory: factory, email: OtherEmail);

        await using ResumeDbContext firstContext = await OpenAsync(factory: factory, accountId: first.AccountId);
        await using ResumeDbContext secondContext = await OpenAsync(factory: factory, accountId: second.AccountId);

        firstContext.Model.ShouldBeSameAs(expected: secondContext.Model);
        await ShouldReadOnlyAsync(context: firstContext, own: first, foreign: second);
        await ShouldReadOnlyAsync(context: secondContext, own: second, foreign: first);
        await ShouldReadOnlyAsync(context: firstContext, own: first, foreign: second);
    }

    /// <summary>
    /// A context without an owner finds no row of user data, by no set and by no key: one of the factory, and the
    /// one of a request, which the stores of the accounts use. The rows are there all the same.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Read_ContextWithoutAnOwner_FindsNothing()
    {
        await using var factory = new ResumeApiFactory();
        StoredLibrary library = await AddFullLibraryAsync(factory: factory, email: Email);
        await using ResumeDbContext context = await CreateWithoutOwnerAsync(factory: factory);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        ResumeDbContext ofTheRequest = scope.ServiceProvider.GetRequiredService<ResumeDbContext>();

        Guid[][] read = await ReadOwnersAsync(context: context, ofEveryOwner: false);
        Guid[][] readByTheRequest = await ReadOwnersAsync(context: ofTheRequest, ofEveryOwner: false);
        Job? found = await context.FindAsync<Job>(
                keyValues: [library.AccountId, library.JobId],
                cancellationToken: Token);
        Guid[][] stored = await ReadOwnersAsync(context: context, ofEveryOwner: true);

        context.OwnerId.ShouldBeNull();
        read.ShouldAllBe(elementPredicate: owners => owners.Length == 0);
        readByTheRequest.ShouldAllBe(elementPredicate: owners => owners.Length == 0);
        found.ShouldBeNull();
        Counts(owners: stored).ShouldBe(expected: _storedRows);
    }

    /// <summary>
    /// An item that is marked as deleted is found by nobody, its owner included, although its row stays. When only
    /// the filter on the mark is lifted, its owner finds it and the other account still finds nothing of it: each of
    /// the two filters holds without the other.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Read_DeletedItem_IsFoundByNobody()
    {
        await using var factory = new ResumeApiFactory();
        StoredLibrary library = await AddFullLibraryAsync(factory: factory, email: Email);
        Guid other = await TestAccounts.AddStoredAsync(factory: factory, email: OtherEmail);
        await using ResumeDbContext own = await OpenAsync(factory: factory, accountId: library.AccountId);
        await using ResumeDbContext foreign = await OpenAsync(factory: factory, accountId: other);
        string[] deletedFilter = [LibraryItemMapping.DeletedFilterName];

        LibraryItem? found = await own.FindAsync<LibraryItem>(
                keyValues: [library.AccountId, library.DeletedBulletId],
                cancellationToken: Token);
        Guid[] visible = await ItemIdsAsync(items: own.Set<LibraryItem>());
        Guid[] withDeleted = await ItemIdsAsync(
                items: own.Set<LibraryItem>().IgnoreQueryFilters(filterKeys: deletedFilter));
        Guid[] withDeletedOfTheOther = await ItemIdsAsync(
                items: foreign.Set<LibraryItem>().IgnoreQueryFilters(filterKeys: deletedFilter));

        found.ShouldBeNull();
        visible.ShouldNotContain(expected: library.DeletedBulletId);
        withDeleted.ShouldBe(expected: [.. visible, library.DeletedBulletId], ignoreOrder: true);
        withDeletedOfTheOther.ShouldBeEmpty();
    }

    /// <summary>
    /// Every value of an item comes back as it was stored: a text with signs of markup, of JSON and of an escape,
    /// with letters outside ASCII, an emoji, a bold run and a link; a start without a month and an end with one; and
    /// the fields that all items share. What was read counts as unchanged.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Save_RunsAndDates_ComeBackAsTheyWereStored()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        UserLibrary library = NewLibrary(accountId: accountId);
        Job job = AddJob(library: library, start: "2021", end: "2021-03");
        Role role = library.ListOf<Role>(parentId: job.Id).ShouldHaveSingleItem();
        FormattedText text = TextOf(
                new TextRun(text: "<b>\"Café\" & {\"t\":1} \\n ", isBold: false, link: null),
                new TextRun(text: "grün 🚀", isBold: true, link: null),
                new TextRun(text: "see", isBold: false, link: "https://example.test/a?b=1&c=%22"));
        library.Add(parentId: role.Id, seed: NewSeed(), values: BulletOf(runs: [.. text.Runs])).Outcome.ShouldBe(
                expected: LibraryChangeOutcome.Done);
        await using (ResumeDbContext writing = await OpenAsync(factory: factory, accountId: accountId))
        {
            writing.BeginChange(stamp: new ChangeStamp(
                    scope: ChangeScope.Library,
                    action: ChangeAction.JobAdded,
                    changedAt: _createdAt));
            writing.Add(entity: new LibraryCounter(accountId: accountId));
            writing.AddRange(entities: library.AddedItems);
            await writing.SaveChangesAsync(cancellationToken: Token);
        }

        await using ResumeDbContext reading = await OpenAsync(factory: factory, accountId: accountId);
        Bullet storedBullet = await reading.Set<Bullet>().SingleAsync(cancellationToken: Token);
        Role storedRole = await reading.Set<Role>().SingleAsync(cancellationToken: Token);

        storedBullet.Text.Runs.ShouldBe(expected: text.Runs);
        storedBullet.ParentId.ShouldBe(expected: role.Id);
        storedBullet.Kind.ShouldBe(expected: LibraryItemKind.Bullet);
        storedBullet.CreatedAt.ShouldBe(expected: _createdAt);
        storedBullet.Version.ShouldBe(expected: LibraryItem.FirstVersion);
        storedRole.Id.ShouldBe(expected: role.Id);
        storedRole.Title.ShouldBe(expected: role.Title);
        storedRole.Start.ToString().ShouldBe(expected: "2021");
        storedRole.End.ShouldNotBeNull().ToString().ShouldBe(expected: "2021-03");
        reading.ChangeTracker.HasChanges().ShouldBeFalse();
    }

    /// <summary>
    /// No context is opened for the empty id, which no account has: a missing id fails loudly and is no owner.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OpenAsync_EmptyGuid_Throws()
    {
        await using var factory = new ResumeApiFactory();

        ArgumentException exception = await Should.ThrowAsync<ArgumentException>(
                actual: () => OpenAsync(factory: factory, accountId: Guid.Empty));

        exception.ParamName.ShouldBe(expected: "accountId");
    }

    /// <summary>A context keeps its owner: giving it another one throws, and so does giving it the same.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SetOwner_ContextWithAnOwner_Throws()
    {
        await using var factory = new ResumeApiFactory();
        var owner = Guid.NewGuid();
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: owner);

        _ = Should.Throw<InvalidOperationException>(actual: () => context.SetOwner(accountId: Guid.NewGuid()));
        _ = Should.Throw<InvalidOperationException>(actual: () => context.SetOwner(accountId: owner));

        context.OwnerId.ShouldBe(expected: owner);
    }

    /// <summary>
    /// An account with a full library is deleted by one statement, and the database leaves no row of it in any owned
    /// table: no item, no item that is marked as deleted, no change and no entry. The library of another account
    /// keeps all its rows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteAccount_WithAFullLibrary_LeavesNoRow()
    {
        await using var factory = new ResumeApiFactory();
        StoredLibrary deleted = await AddFullLibraryAsync(factory: factory, email: Email);
        StoredLibrary kept = await AddFullLibraryAsync(factory: factory, email: OtherEmail);
        await using ResumeDbContext context = await CreateWithoutOwnerAsync(factory: factory);
        Guid[][] before = await ReadOwnersAsync(context: context, ofEveryOwner: true);

        int accounts = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == deleted.AccountId)
                .ExecuteDeleteAsync(cancellationToken: Token);
        Guid[][] after = await ReadOwnersAsync(context: context, ofEveryOwner: true);

        accounts.ShouldBe(expected: 1);
        Counts(owners: before).ShouldBe(expected: _storedRows.Select(selector: rows => rows * 2));
        Counts(owners: after).ShouldBe(expected: _storedRows);
        after.SelectMany(selector: rows => rows).ShouldAllBe(elementPredicate: owner => owner == kept.AccountId);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    /// <summary>
    /// The rows of one full library, in the order of <see cref="ReadOwnersAsync"/>: the counter, the profile, the
    /// items, the contacts, the jobs, the roles, the bullets, the changes and their entries.
    /// </summary>
    private static readonly int[] _storedRows = [1, 1, 7, 2, 1, 2, 2, 1, 8];

    /// <summary>The same without the bullet that is marked as deleted.</summary>
    private static readonly int[] _visibleRows = [1, 1, 6, 2, 1, 2, 1, 1, 8];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task<ResumeDbContext> OpenAsync(ResumeApiFactory factory, Guid accountId)
    {
        OwnedContexts contexts = factory.Services.GetRequiredService<OwnedContexts>();
        return await contexts.OpenAsync(accountId: accountId, cancellationToken: Token);
    }

    private static async Task<ResumeDbContext> CreateWithoutOwnerAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static UserLibrary NewLibrary(Guid accountId)
    {
        return new UserLibrary(accountId: accountId, profile: null, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static FormattedText TextOf(params TextRun[] runs)
    {
        FormattedText.Check(runs: runs, text: out FormattedText? text).ShouldBe(expected: TextProblem.None);
        return text.ShouldNotBeNull();
    }

    private static BulletValues BulletOf(params TextRun[] runs)
    {
        return BulletValues.Check(runs: runs).Values.ShouldNotBeNull();
    }

    private static void AddContact(UserLibrary library, string phone)
    {
        ContactValues values = ContactValues.Check(type: ContactType.Phone, value: phone, label: null)
                .Values.ShouldNotBeNull();
        library.Add(seed: NewSeed(), values: values).Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
    }

    private static Job AddJob(UserLibrary library, string start, string? end)
    {
        LibraryChangeResult result = library.AddJob(
                jobSeed: NewSeed(),
                jobValues: JobValues.Check(company: "Example Ltd", description: "Makes examples")
                        .Values.ShouldNotBeNull(),
                roleSeed: NewSeed(),
                roleValues: RoleOf(title: "Engineer", start: start, end: end));
        return result.Item.ShouldBeOfType<Job>();
    }

    private static RoleValues RoleOf(string title, string start, string? end)
    {
        return RoleValues.Check(title: title, start: start, end: end, location: "Example City")
                .Values.ShouldNotBeNull();
    }

    private static LibraryChangeResult AddBullet(UserLibrary library, Guid roleId, string text)
    {
        return library.Add(
                parentId: roleId,
                seed: NewSeed(),
                values: BulletOf(new TextRun(text: text, isBold: false, link: null)));
    }

    /// <summary>
    /// Makes an account and stores a full library for it, by one change through the library port: the counter, a
    /// profile, two contacts, a job with two roles, a bullet under each role, and the change with an entry for each
    /// item. One bullet is then marked as deleted by a bulk write, which leaves the change the only one.
    /// </summary>
    private static async Task<StoredLibrary> AddFullLibraryAsync(ResumeApiFactory factory, string email)
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: email);
        LibraryChangeResult? result = await factory.Services.GetRequiredService<ILibraryStore>().ChangeAsync(
                accountId: accountId,
                action: ChangeAction.BulletAdded,
                change: (library, _) => Fill(library: library),
                cancellationToken: Token);
        Guid deletedBulletId = result.ShouldNotBeNull().Item.ShouldBeOfType<Bullet>().Id;
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        int marked = await context.Set<LibraryItem>()
                .Where(predicate: item => item.Id == deletedBulletId)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: item => item.DeletedAt,
                                valueExpression: _createdAt),
                        cancellationToken: Token);
        marked.ShouldBe(expected: 1);
        return new StoredLibrary(
                accountId: accountId,
                jobId: (await context.Set<Job>().SingleAsync(cancellationToken: Token)).Id,
                deletedBulletId: deletedBulletId,
                changeId: (await context.Set<ChangeSet>().SingleAsync(cancellationToken: Token)).Id);
    }

    private static LibraryChangeResult Fill(UserLibrary library)
    {
        library.SaveProfile(
                version: null,
                values: ProfileValues.Check(fullName: "Ada Example", location: null).Values.ShouldNotBeNull());
        AddContact(library: library, phone: "+00 1");
        AddContact(library: library, phone: "+00 2");
        Job job = AddJob(library: library, start: "2020-01", end: null);
        Guid firstRoleId = library.ListOf<Role>(parentId: job.Id).ShouldHaveSingleItem().Id;
        Guid secondRoleId = library.Add(
                parentId: job.Id,
                seed: NewSeed(),
                values: RoleOf(title: "Lead", start: "2022", end: null)).Item.ShouldNotBeNull().Id;
        AddBullet(library: library, roleId: firstRoleId, text: "Kept");
        return AddBullet(library: library, roleId: secondRoleId, text: "Deleted");
    }

    /// <summary>
    /// Reads the owner of every row, entity by entity. With <paramref name="ofEveryOwner"/> the query filters are
    /// lifted, so the rows of every account are read, the deleted ones too.
    /// </summary>
    private static async Task<Guid[][]> ReadOwnersAsync(ResumeDbContext context, bool ofEveryOwner)
    {
        return
        [
            await OwnersOfAsync(rows: context.Set<LibraryCounter>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<Profile>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<LibraryItem>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<Contact>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<Job>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<Role>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<Bullet>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<ChangeSet>(), ofEveryOwner: ofEveryOwner),
            await OwnersOfAsync(rows: context.Set<ChangeEntry>(), ofEveryOwner: ofEveryOwner),
        ];
    }

    private static async Task<Guid[]> OwnersOfAsync<TEntity>(IQueryable<TEntity> rows, bool ofEveryOwner)
            where TEntity : class, IOwnedEntity
    {
        IQueryable<TEntity> read = ofEveryOwner ? rows.IgnoreQueryFilters() : rows;
        return await read.Select(selector: row => row.AccountId).ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<Guid[]> ItemIdsAsync(IQueryable<LibraryItem> items)
    {
        return await items.Select(selector: item => item.Id).ToArrayAsync(cancellationToken: Token);
    }

    private static int[] Counts(IEnumerable<Guid[]> owners)
    {
        return [.. owners.Select(selector: rows => rows.Length)];
    }

    private static async Task ShouldReadOnlyAsync(ResumeDbContext context, StoredLibrary own, StoredLibrary foreign)
    {
        Guid[][] owners = await ReadOwnersAsync(context: context, ofEveryOwner: false);
        ChangeSet[] changes = await context.Set<ChangeSet>()
                .Include(navigationPropertyPath: change => change.Entries)
                .ToArrayAsync(cancellationToken: Token);

        Counts(owners: owners).ShouldBe(expected: _visibleRows);
        owners.SelectMany(selector: rows => rows).ShouldAllBe(elementPredicate: owner => owner == own.AccountId);
        ChangeSet change = changes.ShouldHaveSingleItem();
        change.Id.ShouldBe(expected: own.ChangeId);
        change.Entries.Count.ShouldBe(expected: 8);
        change.Entries.ShouldAllBe(elementPredicate: entry => entry.AccountId == own.AccountId);
        await ShouldFindAsync<Job>(context: context, isFound: true, own.AccountId, own.JobId);
        await ShouldFindAsync<Job>(context: context, isFound: false, foreign.AccountId, foreign.JobId);
        await ShouldFindAsync<LibraryItem>(context: context, isFound: false, foreign.AccountId, foreign.JobId);
        await ShouldFindAsync<Profile>(context: context, isFound: true, own.AccountId);
        await ShouldFindAsync<Profile>(context: context, isFound: false, foreign.AccountId);
        await ShouldFindAsync<LibraryCounter>(context: context, isFound: false, foreign.AccountId);
        await ShouldFindAsync<ChangeSet>(context: context, isFound: false, foreign.AccountId, foreign.ChangeId);
        await ShouldFindAsync<ChangeEntry>(
                context: context,
                isFound: false,
                foreign.AccountId,
                foreign.ChangeId,
                ChangedItemKind.Job,
                foreign.JobId);
    }

    private static async Task ShouldFindAsync<TEntity>(ResumeDbContext context, bool isFound, params object[] key)
            where TEntity : class
    {
        TEntity? row = await context.FindAsync<TEntity>(keyValues: key, cancellationToken: Token);

        (row is not null).ShouldBe(expected: isFound, customMessage: typeof(TEntity).Name);
    }

    private sealed class StoredLibrary
    {
        public StoredLibrary(Guid accountId, Guid jobId, Guid deletedBulletId, Guid changeId)
        {
            AccountId = accountId;
            JobId = jobId;
            DeletedBulletId = deletedBulletId;
            ChangeId = changeId;
        }

        public Guid AccountId { get; }

        public Guid JobId { get; }

        public Guid DeletedBulletId { get; }

        public Guid ChangeId { get; }
    }
}
