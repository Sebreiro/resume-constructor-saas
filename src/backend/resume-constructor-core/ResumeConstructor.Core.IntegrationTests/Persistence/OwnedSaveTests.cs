using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of what a context lets through when it saves: a row of user data only for the account the context was
/// opened for, in both forms of saving, and every other row as before. The mistakes that the tests make are ones
/// that later code could make: a row of another account reaches a context by hand or by a query with the filters
/// lifted. The last guard is the database itself, which refuses a parent of another account.
/// </summary>
public sealed class OwnedSaveTests
{
    /// <summary>
    /// A new row of another account makes the save throw, and nothing of the save is stored: the row of the own
    /// account that was added beside it is not there either.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_NewRowOfAnotherAccount_ThrowsAndStoresNothing(bool isAsync)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own);
        context.Add(entity: NewContact(accountId: own));
        context.Add(entity: NewContact(accountId: foreign));

        await ShouldBeRefusedAsync(context: context, isAsync: isAsync);

        (await ReadContactsAsync(factory: factory)).ShouldBeEmpty();
    }

    /// <summary>
    /// A changed row of another account makes the save throw, and the row stays as it was. The row reached the
    /// context by a query with the filters lifted.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_ChangedRowOfAnotherAccount_Throws(bool isAsync)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        await AddAsync(factory: factory, accountId: foreign, rows: NewContact(accountId: foreign));
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own);
        Contact contact = await ReadContactOfAnyoneAsync(context: context);
        contact.MoveTo(position: contact.Position + 1).ShouldBeTrue();

        await ShouldBeRefusedAsync(context: context, isAsync: isAsync);

        Contact stored = (await ReadContactsAsync(factory: factory)).ShouldHaveSingleItem();
        stored.Position.ShouldBe(expected: contact.Position - 1);
    }

    /// <summary>A deleted row of another account makes the save throw, and the row stays.</summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_DeletedRowOfAnotherAccount_Throws(bool isAsync)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        await AddAsync(factory: factory, accountId: foreign, rows: NewContact(accountId: foreign));
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own);
        context.Remove(entity: await ReadContactOfAnyoneAsync(context: context));

        await ShouldBeRefusedAsync(context: context, isAsync: isAsync);

        _ = (await ReadContactsAsync(factory: factory)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A stored row that gets another owner makes the save throw, in both directions: an own row that is given away,
    /// and a row of another account that is taken over. Both rows keep their owner.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <param name="isGivenAway">Whether the own row is given away; otherwise the foreign one is taken over.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task SaveChanges_OwnerOfAStoredRowChanges_Throws(bool isAsync, bool isGivenAway)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        Guid before = isGivenAway ? own : foreign;
        Guid after = isGivenAway ? foreign : own;
        await AddAsync(factory: factory, accountId: before, rows: NewContact(accountId: before));
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own);
        Contact contact = await ReadContactOfAnyoneAsync(context: context);
        SetOwner(row: contact, accountId: after);

        _ = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => SaveAsync(context: context, isAsync: isAsync));

        (await ReadContactsAsync(factory: factory)).ShouldHaveSingleItem().AccountId.ShouldBe(expected: before);
    }

    /// <summary>
    /// The check compares both owners of a changed row, the one it was read with and the one it would get, so a row is
    /// neither taken over nor given away. In the tables of today the owner is part of every key, so EF Core already
    /// refuses another one; a row whose key does not hold it is refused by the check.
    /// </summary>
    /// <param name="isGivenAway">Whether the own row is given away; otherwise the foreign one is taken over.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Run_OwnerOutsideTheKeyChanges_Throws(bool isGivenAway)
    {
        var own = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        await using var context = new LooseKeyContext();
        var row = new LooseRow(id: Guid.NewGuid(), accountId: isGivenAway ? own : foreign);
        context.Attach(entity: row);
        row.AccountId = isGivenAway ? foreign : own;
        context.ChangeTracker.DetectChanges();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                actual: () => OwnerCheck.Run(changes: context.ChangeTracker, ownerId: own));

        exception.Message.ShouldContain(expected: nameof(LooseRow), caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A context without an owner saves no row of user data: a new one, a changed one and a deleted one all make it
    /// throw, whoever owns them.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_ContextWithoutAnOwner_ThrowsForAnyOwnedRow(bool isAsync)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid _) = await AddAccountsAsync(factory: factory);
        await AddAsync(factory: factory, accountId: own, rows: NewContact(accountId: own));
        await using ResumeDbContext adding = await CreateWithoutOwnerAsync(factory: factory);
        adding.Add(entity: new LibraryCounter(accountId: own));
        await using ResumeDbContext changing = await CreateWithoutOwnerAsync(factory: factory);
        (await ReadContactOfAnyoneAsync(context: changing)).MarkDeleted(deletedAt: _createdAt);
        await using ResumeDbContext deleting = await CreateWithoutOwnerAsync(factory: factory);
        deleting.Remove(entity: await ReadContactOfAnyoneAsync(context: deleting));

        await ShouldBeRefusedAsync(context: adding, isAsync: isAsync);
        await ShouldBeRefusedAsync(context: changing, isAsync: isAsync);
        await ShouldBeRefusedAsync(context: deleting, isAsync: isAsync);

        (await ReadContactsAsync(factory: factory)).ShouldHaveSingleItem().DeletedAt.ShouldBeNull();
    }

    /// <summary>
    /// The check looks at no row without an owner: an account and a queued e-mail are stored by a context without an
    /// owner, and by one that was opened for somebody else.
    /// </summary>
    /// <param name="isAsync">Whether the asynchronous form of saving is used.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChanges_RowsWithoutAnOwner_AreNotTouchedByTheCheck(bool isAsync)
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        var account = new StoredAccount(
                id: Guid.CreateVersion7(timestamp: _createdAt),
                email: ThirdEmail,
                language: TestAccounts.Language,
                createdAt: _createdAt)
        {
            NormalizedUserName = ThirdEmail,
            NormalizedEmail = ThirdEmail,
        };
        await using ResumeDbContext withoutOwner = await CreateWithoutOwnerAsync(factory: factory);
        withoutOwner.Add(entity: account);
        withoutOwner.Add(entity: NewMessage(accountId: account.Id));
        await using ResumeDbContext withOwner = await OpenAsync(factory: factory, accountId: own);
        withOwner.Add(entity: NewMessage(accountId: foreign));

        await SaveAsync(context: withoutOwner, isAsync: isAsync);
        await SaveAsync(context: withOwner, isAsync: isAsync);

        await using ResumeDbContext reading = await CreateWithoutOwnerAsync(factory: factory);
        (await reading.Set<StoredAccount>().CountAsync(cancellationToken: Token)).ShouldBe(expected: 3);
        Guid[] recipients = await reading.Set<OutboxMessage>()
                .Select(selector: message => message.AccountId)
                .ToArrayAsync(cancellationToken: Token);
        recipients.ShouldBe(expected: [account.Id, foreign], ignoreOrder: true);
    }

    /// <summary>
    /// A row that names a parent of another account passes the check, because its own owner is right, and the
    /// database refuses it: a role under a job of somebody else, and an entry of a change of somebody else. The same
    /// rows under a parent of the own account are stored. The entries are saved by a context without the guards of the
    /// product, which lets nobody add one by hand.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_ParentOfAnotherAccount_IsRefusedByTheDatabase()
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        ItemSeed foreignJob = NewSeed();
        ItemSeed ownJob = NewSeed();
        await AddAsync(factory: factory, accountId: foreign, rows: NewJob(seed: foreignJob, accountId: foreign));
        await AddAsync(factory: factory, accountId: own, rows: NewJob(seed: ownJob, accountId: own));
        Guid foreignChangeId = await ReadChangeIdAsync(factory: factory, accountId: foreign);
        Guid ownChangeId = await ReadChangeIdAsync(factory: factory, accountId: own);

        await ShouldBeRefusedByTheKeyAsync(add: () => AddAsync(
                factory: factory,
                accountId: own,
                rows: NewRole(job: NewJob(seed: foreignJob, accountId: own))));
        await ShouldBeRefusedByTheKeyAsync(add: () => AddUnguardedAsync(
                factory: factory,
                row: NewEntry(change: NewChange(id: foreignChangeId, accountId: own))));
        await AddAsync(
                factory: factory,
                accountId: own,
                rows: NewRole(job: NewJob(seed: ownJob, accountId: own)));
        await AddUnguardedAsync(
                factory: factory,
                row: NewEntry(change: NewChange(id: ownChangeId, accountId: own)));
    }

    /// <summary>
    /// A skill under a group of another account and a custom item under a section of another account pass the check as
    /// well, and the database refuses them. Under a parent of the own account both are stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_GroupOrSectionOfAnotherAccount_IsRefusedByTheDatabase()
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        ItemSeed[] foreignParents = [NewSeed(), NewSeed()];
        ItemSeed[] ownParents = [NewSeed(), NewSeed()];
        await AddAsync(
                factory: factory,
                accountId: foreign,
                NewGroup(seed: foreignParents[0], accountId: foreign),
                NewSection(seed: foreignParents[1], accountId: foreign));
        await AddAsync(
                factory: factory,
                accountId: own,
                NewGroup(seed: ownParents[0], accountId: own),
                NewSection(seed: ownParents[1], accountId: own));

        await ShouldBeRefusedByTheKeyAsync(add: () => AddAsync(
                factory: factory,
                accountId: own,
                rows: NewSkill(group: NewGroup(seed: foreignParents[0], accountId: own))));
        await ShouldBeRefusedByTheKeyAsync(add: () => AddAsync(
                factory: factory,
                accountId: own,
                rows: NewCustomItem(section: NewSection(seed: foreignParents[1], accountId: own))));
        await AddAsync(
                factory: factory,
                accountId: own,
                NewSkill(group: NewGroup(seed: ownParents[0], accountId: own)),
                NewCustomItem(section: NewSection(seed: ownParents[1], accountId: own)));

        await using ResumeDbContext reading = await CreateWithoutOwnerAsync(factory: factory);
        LibraryItem[] children = await reading.Set<LibraryItem>()
                .IgnoreQueryFilters()
                .Where(predicate: item => item.ParentId != null)
                .ToArrayAsync(cancellationToken: Token);
        children.Select(selector: item => (item.AccountId, item.ParentId)).ShouldBe(
                expected: [(own, ownParents[0].Id), (own, ownParents[1].Id)],
                ignoreOrder: true);
    }

    /// <summary>
    /// The error of the check names the kind of the row and its id, so a developer finds it, and nothing that a user
    /// typed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_ErrorOfTheCheck_NamesNoContent()
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid foreign) = await AddAccountsAsync(factory: factory);
        Contact contact = NewContact(accountId: foreign);
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: own);
        context.Add(entity: contact);

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => SaveAsync(context: context, isAsync: true));

        exception.Message.ShouldContain(expected: nameof(Contact), caseSensitivity: Case.Sensitive);
        exception.Message.ShouldContain(expected: contact.Id.ToString(), caseSensitivity: Case.Sensitive);
        exception.ToString().ShouldNotContain(expected: PhoneNumber, caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// The revision of a library is checked at the save: of two contexts that read the same revision and add a contact,
    /// the second one to save is refused, and the revision was raised once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_RevisionRaisedMeanwhile_IsRefused()
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid _) = await AddAccountsAsync(factory: factory);
        await AddAsync(factory: factory, accountId: own, rows: new LibraryCounter(accountId: own));
        await using ResumeDbContext first = await OpenAsync(factory: factory, accountId: own);
        await using ResumeDbContext second = await OpenAsync(factory: factory, accountId: own);
        await first.Set<LibraryCounter>().LoadAsync(cancellationToken: Token);
        await second.Set<LibraryCounter>().LoadAsync(cancellationToken: Token);
        first.Add(entity: NewContact(accountId: own));
        second.Add(entity: NewContact(accountId: own));

        await SaveAsync(context: first, isAsync: true);
        _ = await Should.ThrowAsync<DbUpdateException>(actual: () => SaveAsync(context: second, isAsync: true));

        await using ResumeDbContext reading = await OpenAsync(factory: factory, accountId: own);
        (await reading.Set<LibraryCounter>().SingleAsync(cancellationToken: Token)).Revision.ShouldBe(expected: 1);
        (await reading.Set<Contact>().CountAsync(cancellationToken: Token)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The mapping of the counter alone refuses a revision that another save raised meanwhile, without the help of the
    /// number of the change, which the database stores once as well. The two saves are made by contexts without the
    /// guards of the product, which lets nobody raise a counter by hand.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_CounterAloneRaisedMeanwhile_IsRefusedByItsMapping()
    {
        await using var factory = new ResumeApiFactory();
        (Guid own, Guid _) = await AddAccountsAsync(factory: factory);
        await AddAsync(factory: factory, accountId: own, rows: new LibraryCounter(accountId: own));
        DatabaseFile file = factory.Services.GetRequiredService<DatabaseFile>();
        await using var first = new UnguardedContext(file: file);
        await using var second = new UnguardedContext(file: file);
        (await first.Set<LibraryCounter>().SingleAsync(cancellationToken: Token)).RaiseRevision();
        (await second.Set<LibraryCounter>().SingleAsync(cancellationToken: Token)).RaiseRevision();

        await first.SaveChangesAsync(cancellationToken: Token);

        _ = await Should.ThrowAsync<DbUpdateConcurrencyException>(
                actual: () => second.SaveChangesAsync(cancellationToken: Token));
    }

    private const string ThirdEmail = "grace.hopper@example.test";
    private const string PhoneNumber = "+00 555 0100";

    private static readonly DateTimeOffset _createdAt = new(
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

    private static async Task<(Guid Own, Guid Foreign)> AddAccountsAsync(ResumeApiFactory factory)
    {
        Guid own = await TestAccounts.AddStoredAsync(factory: factory, email: "ada.lovelace@example.test");
        Guid foreign = await TestAccounts.AddStoredAsync(factory: factory, email: "alan.turing@example.test");
        return (own, foreign);
    }

    /// <summary>
    /// Opens a context for an account and names an action, so a refusal is never the one of a save without an action.
    /// </summary>
    private static async Task<ResumeDbContext> OpenAsync(ResumeApiFactory factory, Guid accountId)
    {
        OwnedContexts contexts = factory.Services.GetRequiredService<OwnedContexts>();
        ResumeDbContext context = await contexts.OpenAsync(accountId: accountId, cancellationToken: Token);
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Library,
                scopeId: accountId,
                action: ChangeAction.JobAdded,
                changedAt: _createdAt));
        return context;
    }

    private static async Task<ResumeDbContext> CreateWithoutOwnerAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static Task SaveAsync(ResumeDbContext context, bool isAsync)
    {
        if (isAsync)
        {
            return context.SaveChangesAsync(cancellationToken: Token);
        }

        context.SaveChanges();
        return Task.CompletedTask;
    }

    private static async Task AddAsync(ResumeApiFactory factory, Guid accountId, params object[] rows)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        bool hasCounter = await context.Set<LibraryCounter>()
                .SingleOrDefaultAsync(cancellationToken: Token) is not null;
        if (!hasCounter && rows.OfType<LibraryItem>().Any())
        {
            context.Add(entity: new LibraryCounter(accountId: accountId));
        }

        context.AddRange(entities: rows);
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    /// <summary>Saves a row with the mapping of the product and without the guards of its context.</summary>
    private static async Task AddUnguardedAsync(ResumeApiFactory factory, object row)
    {
        await using var context = new UnguardedContext(file: factory.Services.GetRequiredService<DatabaseFile>());
        context.Add(entity: row);
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    private static async Task<Guid> ReadChangeIdAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory, accountId: accountId);
        return (await context.Set<ChangeSet>().SingleAsync(cancellationToken: Token)).Id;
    }

    private static async Task<Contact> ReadContactOfAnyoneAsync(ResumeDbContext context)
    {
        return await context.Set<Contact>().IgnoreQueryFilters().SingleAsync(cancellationToken: Token);
    }

    private static async Task<Contact[]> ReadContactsAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await CreateWithoutOwnerAsync(factory: factory);
        return await context.Set<Contact>().IgnoreQueryFilters().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>Gives a row another owner past its private setter, as no code of the product can.</summary>
    private static void SetOwner(LibraryItem row, Guid accountId)
    {
        PropertyInfo owner = typeof(LibraryItem).GetProperty(name: nameof(LibraryItem.AccountId)).ShouldNotBeNull();
        owner.SetValue(obj: row, value: accountId);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static Contact NewContact(Guid accountId)
    {
        ContactValues values = ContactValues.Check(type: ContactType.Phone, value: PhoneNumber, label: null)
                .Values.ShouldNotBeNull();
        return new Contact(seed: NewSeed(), accountId: accountId, position: 1, values: values);
    }

    private static Job NewJob(ItemSeed seed, Guid accountId)
    {
        JobValues values = JobValues.Check(company: "Example Ltd", description: null).Values.ShouldNotBeNull();
        return new Job(seed: seed, accountId: accountId, position: 1, values: values);
    }

    private static Role NewRole(Job job)
    {
        RoleValues values = RoleValues.Check(title: "Engineer", start: "2020", end: null, location: null)
                .Values.ShouldNotBeNull();
        return new Role(seed: NewSeed(), job: job, position: 1, values: values);
    }

    private static SkillGroup NewGroup(ItemSeed seed, Guid accountId)
    {
        SkillGroupValues values = SkillGroupValues.Check(name: "Tools").Values.ShouldNotBeNull();
        return new SkillGroup(seed: seed, accountId: accountId, position: 1, values: values);
    }

    private static Skill NewSkill(SkillGroup group)
    {
        SkillValues values = SkillValues.Check(name: "Lathe").Values.ShouldNotBeNull();
        return new Skill(seed: NewSeed(), group: group, position: 1, values: values);
    }

    private static CustomSection NewSection(ItemSeed seed, Guid accountId)
    {
        CustomSectionValues values = CustomSectionValues.Check(title: "Awards").Values.ShouldNotBeNull();
        return new CustomSection(seed: seed, accountId: accountId, position: 1, values: values);
    }

    private static CustomItem NewCustomItem(CustomSection section)
    {
        CustomItemValues values = CustomItemValues.Check(
                title: "First place",
                subtitle: null,
                start: null,
                end: null,
                runs: null).Values.ShouldNotBeNull();
        return new CustomItem(seed: NewSeed(), section: section, position: 1, values: values);
    }

    private static ChangeSet NewChange(Guid id, Guid accountId)
    {
        return new ChangeSet(
                accountId: accountId,
                id: id,
                scope: ChangeScope.Library,
                scopeId: accountId,
                number: 1,
                action: ChangeAction.JobAdded,
                createdAt: _createdAt);
    }

    private static ChangeEntry NewEntry(ChangeSet change)
    {
        return new ChangeEntry(
                changeSet: change,
                kind: ChangedItemKind.Job,
                itemId: Guid.NewGuid(),
                before: null,
                after: "{}");
    }

    private static OutboxMessage NewMessage(Guid accountId)
    {
        return new OutboxMessage(
                id: Guid.CreateVersion7(timestamp: _createdAt),
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                language: TestAccounts.Language,
                createdAt: _createdAt,
                dueAt: _createdAt);
    }

    private static async Task ShouldBeRefusedAsync(ResumeDbContext context, bool isAsync)
    {
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => SaveAsync(context: context, isAsync: isAsync));

        exception.Message.ShouldContain(
                expected: "belongs to another account than the one its context was opened for",
                caseSensitivity: Case.Sensitive);
    }

    private static async Task ShouldBeRefusedByTheKeyAsync(Func<Task> add)
    {
        DbUpdateException exception = await Should.ThrowAsync<DbUpdateException>(actual: add);

        exception.InnerException.ShouldNotBeNull().Message.ShouldContain(
                expected: "FOREIGN KEY constraint failed",
                caseSensitivity: Case.Sensitive);
    }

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

    private sealed class LooseRow : IOwnedEntity
    {
        public LooseRow(Guid id, Guid accountId)
        {
            Id = id;
            AccountId = accountId;
        }

        public Guid Id { get; private set; }

        public Guid AccountId { get; set; }
    }

    private sealed class LooseKeyContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            DatabaseProvider.Configure(
                    builder: optionsBuilder,
                    file: new DatabaseFile(fullPath: "never-opened.db"));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LooseRow>().HasKey(keyExpression: row => row.Id);
        }
    }
}
