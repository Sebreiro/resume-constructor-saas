using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the language route when another request writes to the same account between the read and the write
/// of the language change, as a wrong sign-in does when it counts a failed try. Every host has a user validator
/// beside the one of the product, which makes that other write just before the change is stored, as often as
/// the test says: it counts one failed sign-in and gives the account a new concurrency stamp. The language
/// change reads the account again and is made again, so one other write costs nothing, and it gives up after
/// five tries.
/// </summary>
public sealed class LanguageConcurrentWriteTests
{
    /// <summary>
    /// One other write to the account, between the read and the write of the language change, does not fail the
    /// change: the answer is 204, the stored account has the new language, and the other write is kept.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_AccountChangedByAnotherRequest_Returns204AndKeepsBothChanges()
    {
        var other = new OtherWriter(writes: 1);
        await using ResumeApiFactory factory = CreateFactory(other: other);
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        other.Start();

        HttpStatusCode status = await PutLanguageAsync(client: client);

        status.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: accountId);
        stored.Language.ShouldBe(expected: Spanish);
        stored.AccessFailedCount.ShouldBe(expected: 1);
        other.Written.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Another write before every try of the language change ends the change after five tries: the answer is
    /// 500, the stored account keeps its language, and the change was tried five times and no more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_AccountChangedBeforeEveryTry_Returns500AfterFiveTries()
    {
        var other = new OtherWriter(writes: int.MaxValue);
        await using ResumeApiFactory factory = CreateFactory(other: other);
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        other.Start();

        HttpStatusCode status = await PutLanguageAsync(client: client);

        status.ShouldBe(expected: HttpStatusCode.InternalServerError);
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: accountId);
        stored.Language.ShouldBe(expected: TestAccounts.Language);
        other.Written.ShouldBe(expected: TriesOfAChange);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Spanish = "es";
    private const int TriesOfAChange = 5;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(OtherWriter other)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton(implementationInstance: other);
            services.AddScoped<IUserValidator<StoredAccount>, WritingValidator>();
        });
    }

    private static async Task<HttpStatusCode> PutLanguageAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.PutAsJsonAsync(
                requestUri: ApiRoutes.AccountLanguage,
                value: new JsonObject { ["language"] = Spanish },
                cancellationToken: Token);
        return response.StatusCode;
    }

    private static async Task<StoredAccount> ReadAccountAsync(ResumeApiFactory factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<StoredAccount>()
                .AsNoTracking()
                .SingleAsync(predicate: account => account.Id == accountId, cancellationToken: Token);
    }

    /// <summary>What a test tells the validator of its host: how many other writes it makes, and from when.</summary>
    private sealed class OtherWriter
    {
        /// <summary>Initializes a new instance of the <see cref="OtherWriter"/> class.</summary>
        /// <param name="writes">The greatest number of other writes.</param>
        internal OtherWriter(int writes)
        {
            _writes = writes;
        }

        /// <summary>Gets how many other writes were made.</summary>
        internal int Written
        {
            get { return Volatile.Read(location: ref _written); }
        }

        /// <summary>Lets the other writes begin: the changes before this call are left alone.</summary>
        internal void Start()
        {
            Volatile.Write(location: ref _started, value: true);
        }

        /// <summary>Says whether one more other write is to be made, and counts it.</summary>
        /// <returns>True when the validator makes an other write now.</returns>
        internal bool TryTakeAWrite()
        {
            if (!Volatile.Read(location: ref _started) || Volatile.Read(location: ref _written) >= _writes)
            {
                return false;
            }

            _ = Interlocked.Increment(location: ref _written);
            return true;
        }

        private readonly int _writes;
        private bool _started;
        private int _written;
    }

    /// <summary>
    /// A user validator beside the one of the product. It refuses nothing; just before a change of an account
    /// is stored, it writes to the same account as another request would: one more failed sign-in and a new
    /// concurrency stamp.
    /// </summary>
    private sealed class WritingValidator : IUserValidator<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="WritingValidator"/> class.</summary>
        /// <param name="other">What the test says about the other writes.</param>
        /// <param name="contexts">The factory of a context of its own for the other write.</param>
        public WritingValidator(OtherWriter other, IDbContextFactory<ResumeDbContext> contexts)
        {
            _other = other;
            _contexts = contexts;
        }

        /// <inheritdoc />
        public async Task<IdentityResult> ValidateAsync(UserManager<StoredAccount> manager, StoredAccount user)
        {
            if (!_other.TryTakeAWrite())
            {
                return IdentityResult.Success;
            }

            string stamp = Guid.NewGuid().ToString();
            await using ResumeDbContext context = await _contexts.CreateDbContextAsync(cancellationToken: Token);
            int changed = await context.Set<StoredAccount>()
                    .Where(predicate: account => account.Id == user.Id)
                    .ExecuteUpdateAsync(
                            setPropertyCalls: setters => setters
                                    .SetProperty(
                                            propertyExpression: account => account.AccessFailedCount,
                                            valueExpression: account => account.AccessFailedCount + 1)
                                    .SetProperty(
                                            propertyExpression: account => account.ConcurrencyStamp,
                                            valueExpression: stamp),
                            cancellationToken: Token);
            changed.ShouldBe(expected: 1);
            return IdentityResult.Success;
        }

        private readonly OtherWriter _other;
        private readonly IDbContextFactory<ResumeDbContext> _contexts;
    }
}
