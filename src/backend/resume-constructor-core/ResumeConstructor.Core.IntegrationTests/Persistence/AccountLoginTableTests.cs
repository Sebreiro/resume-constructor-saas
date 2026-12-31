using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the table <c>account_login</c>, which stores the link between an account and an account at an
/// identity provider: the committed migration makes it with three columns and no other, one account at a provider
/// is linked to at most one account, one account has at most one link per provider, and a link is deleted with
/// its account. A test writes its rows through an EF Core context of its host, so nothing but the database
/// itself refuses a row.
/// </summary>
public sealed class AccountLoginTableTests
{
    /// <summary>
    /// A host on a new database has applied the migration <c>AccountLogins</c>, and the model maps Identity's
    /// login entity to the table <c>account_login</c> with exactly the columns of the provider name, the subject
    /// and the account id, so no address, name, picture or token of the provider's account can be stored. A link
    /// that is saved is read back as it was written.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_NewDatabase_HasTheAccountLoginTable()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);

        IEntityType? entity = context.Model.FindEntityType(type: typeof(IdentityUserLogin<Guid>));
        IEnumerable<string> applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken: Token);

        entity.ShouldNotBeNull();
        entity.GetTableName().ShouldBe(expected: "account_login");
        string[] columns = [.. entity.GetProperties().Select(selector: property => property.GetColumnName())];
        columns.ShouldBe(expected: _columns, ignoreOrder: true);
        applied.ShouldContain(elementPredicate: migration => migration.EndsWith(
                value: MigrationSuffix,
                comparisonType: StringComparison.Ordinal));
        await AddAsync(factory: factory, login: NewLogin(provider: Provider, subject: Subject, accountId: accountId));
        IdentityUserLogin<Guid> stored = (await ReadAsync(factory: factory)).ShouldHaveSingleItem();
        stored.LoginProvider.ShouldBe(expected: Provider);
        stored.ProviderKey.ShouldBe(expected: Subject);
        stored.UserId.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// One account at a provider is linked to at most one account: a second row with the same provider name and
    /// the same subject, for another account, is refused by the primary key, and the first row stays. The key
    /// holds the provider name too: the same subject under another provider name is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_SameProviderAndSubjectTwice_IsRefusedByThePrimaryKey()
    {
        await using var factory = new ResumeApiFactory();
        Guid first = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        Guid second = await TestAccounts.AddStoredAsync(factory: factory, email: OtherEmail);
        await AddAsync(factory: factory, login: NewLogin(provider: Provider, subject: Subject, accountId: first));

        _ = await Should.ThrowAsync<DbUpdateException>(actual: () => AddAsync(
                factory: factory,
                login: NewLogin(provider: Provider, subject: Subject, accountId: second)));
        IdentityUserLogin<Guid>[] afterRefusal = await ReadAsync(factory: factory);
        await AddAsync(
                factory: factory,
                login: NewLogin(provider: OtherProvider, subject: Subject, accountId: second));
        IdentityUserLogin<Guid>[] afterOtherProvider = await ReadAsync(factory: factory);

        afterRefusal.ShouldHaveSingleItem().UserId.ShouldBe(expected: first);
        afterOtherProvider.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// One account has at most one link per provider: a second row of the same provider for the same account,
    /// with another subject, is refused by the unique index, and the first row stays. The index holds the
    /// provider name too: a row of another provider for the same account is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SaveChanges_SecondLinkOfOneProviderForOneAccount_IsRefusedByTheUniqueIndex()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        await AddAsync(factory: factory, login: NewLogin(provider: Provider, subject: Subject, accountId: accountId));

        _ = await Should.ThrowAsync<DbUpdateException>(actual: () => AddAsync(
                factory: factory,
                login: NewLogin(provider: Provider, subject: OtherSubject, accountId: accountId)));
        IdentityUserLogin<Guid>[] afterRefusal = await ReadAsync(factory: factory);
        await AddAsync(
                factory: factory,
                login: NewLogin(provider: OtherProvider, subject: OtherSubject, accountId: accountId));
        IdentityUserLogin<Guid>[] afterOtherProvider = await ReadAsync(factory: factory);

        afterRefusal.ShouldHaveSingleItem().ProviderKey.ShouldBe(expected: Subject);
        afterOtherProvider.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A link is deleted with its account: the account is deleted by one statement in the database, which knows
    /// no row of the link in memory, and afterwards the table holds only the link of the account that stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Delete_AccountWithALink_DeletesTheLink()
    {
        await using var factory = new ResumeApiFactory();
        Guid deleted = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        Guid kept = await TestAccounts.AddStoredAsync(factory: factory, email: OtherEmail);
        await AddAsync(factory: factory, login: NewLogin(provider: Provider, subject: Subject, accountId: deleted));
        await AddAsync(factory: factory, login: NewLogin(provider: Provider, subject: OtherSubject, accountId: kept));
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);

        int accounts = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == deleted)
                .ExecuteDeleteAsync(cancellationToken: Token);
        IdentityUserLogin<Guid>[] links = await ReadAsync(factory: factory);

        accounts.ShouldBe(expected: 1);
        links.ShouldHaveSingleItem().UserId.ShouldBe(expected: kept);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";
    private const string Provider = "Google";
    private const string OtherProvider = "ProviderOfTheTest";
    private const string Subject = "subject-of-the-test-1";
    private const string OtherSubject = "subject-of-the-test-2";
    private const string MigrationSuffix = "_AccountLogins";

    private static readonly string[] _columns = ["login_provider", "provider_key", "account_id"];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static IdentityUserLogin<Guid> NewLogin(string provider, string subject, Guid accountId)
    {
        return new IdentityUserLogin<Guid>
        {
            LoginProvider = provider,
            ProviderKey = subject,
            UserId = accountId,
        };
    }

    private static async Task<ResumeDbContext> CreateContextAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static async Task AddAsync(ResumeApiFactory factory, IdentityUserLogin<Guid> login)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        context.Add(entity: login);
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    private static async Task<IdentityUserLogin<Guid>[]> ReadAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<IdentityUserLogin<Guid>>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }
}
