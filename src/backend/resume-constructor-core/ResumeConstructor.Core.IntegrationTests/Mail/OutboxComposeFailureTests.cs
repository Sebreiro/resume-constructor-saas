using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Integration.Abstractions.Mail;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of what the mail sender does when the account port fails while an e-mail is composed: nothing was
/// handed to the mail port, so the failure is no failed send. Every host has a test clock, a scripted mail port
/// that never fails, an account port that fails on demand, and the settings three tries, a base delay of thirty
/// seconds and a time-out of five minutes. A test makes its account as a stored row, queues its e-mail through
/// the account port and runs the passes of the sender by hand. The test project does not reference the
/// application layer, so the sender is reached by its name.
/// </summary>
public sealed class OutboxComposeFailureTests
{
    /// <summary>
    /// The account port fails when the sender reads the account of the row, or when it makes the token of the
    /// link. The pass passes the failure on to its caller and hands nothing to the mail port. The row is not
    /// made pending with a later due time and is not parked: it stays taken by the pass that failed, with its
    /// due time as it was. After the time-out the next pass gives the row back and sends its e-mail.
    /// </summary>
    /// <param name="failsAtTheToken">True when making the token fails, false when reading the account does.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_AccountStoreFailsDuringCompose_IsNoFailedSend(bool failsAtTheToken)
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: 0);
        var fault = new StoreFault();
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender, fault: fault);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);
        DateTimeOffset dueAt = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem().DueAt;
        fault.Start(atTheToken: failsAtTheToken);

        InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => RunPassAsync(services: factory.Services));

        failure.Message.ShouldBe(expected: StoreFailure);
        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Taken);
        row.TakenAt.ShouldBe(expected: _start);
        row.DueAt.ShouldBe(expected: dueAt);
        sender.Calls.ShouldBe(expected: 0);

        fault.Stop();
        clock.Advance(by: _longerThanTheTimeout);
        await RunPassAsync(services: factory.Services);

        (await RowsAsync(services: factory.Services)).ShouldBeEmpty();
        sender.Sent.ShouldHaveSingleItem().Recipient.ShouldBe(expected: Email);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string DatabasePathKey = "Database:Path";
    private const string StoreFailure = "The account store of the test failed.";
    private const string ApplicationNamespace = "ResumeConstructor.Core.Application";
    private const string SenderTypeName = ApplicationNamespace + ".Mail.OutboxSender";
    private const string SenderPassName = "SendDueAsync";

    private static readonly DateTimeOffset _start = new(
            year: 2031,
            month: 3,
            day: 4,
            hour: 9,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly TimeSpan _longerThanTheTimeout = TimeSpan.FromMinutes(minutes: 6);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory SharedFactory(TestClock clock, ScriptedMailSender sender, StoreFault fault)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            services.AddSingleton<IMailSender>(implementationInstance: sender);
            services.AddScoped<AccountStore>();
            services.AddScoped<IAccountStore>(implementationFactory: provider => new FaultyAccountStore(
                    inner: provider.GetRequiredService<AccountStore>(),
                    fault: fault));
        });
    }

    private static WebApplicationFactory<Program> WithRetrySettings(ResumeApiFactory shared)
    {
        string? databasePath = shared.Services.GetRequiredService<IConfiguration>()[DatabasePathKey];
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: DatabasePathKey, value: databasePath);
            builder.UseSetting(key: "Mail:MaxAttempts", value: "3");
            builder.UseSetting(key: "Mail:RetryBaseDelay", value: "00:00:30");
            builder.UseSetting(key: "Mail:TakeTimeout", value: "00:05:00");
        });
    }

    private static async Task QueueAsync(ResumeApiFactory shared, WebApplicationFactory<Program> factory)
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: shared, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        bool isQueued = await store.QueueMailAsync(
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                minimumInterval: TimeSpan.Zero,
                cancellationToken: Token);
        isQueued.ShouldBeTrue();
    }

    private static async Task RunPassAsync(IServiceProvider services)
    {
        Type senderType = Assembly.Load(assemblyString: ApplicationNamespace)
                .GetType(name: SenderTypeName, throwOnError: false)
                .ShouldNotBeNull();
        MethodInfo pass = senderType
                .GetMethod(name: SenderPassName, bindingAttr: BindingFlags.Instance | BindingFlags.NonPublic)
                .ShouldNotBeNull();
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        object sender = scope.ServiceProvider.GetRequiredService(serviceType: senderType);
        object? running = pass.Invoke(obj: sender, parameters: [Token]);
        await running.ShouldBeAssignableTo<Task>().ShouldNotBeNull();
    }

    private static async Task<OutboxMessage[]> RowsAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<OutboxMessage>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>What a test tells the account port of its host: whether a call fails, and which one.</summary>
    private sealed class StoreFault
    {
        /// <summary>Gets a value indicating whether reading an account by its id fails.</summary>
        internal bool FailsAtTheAccount
        {
            get { return Volatile.Read(location: ref _state) == AtTheAccount; }
        }

        /// <summary>Gets a value indicating whether making the token of a verification link fails.</summary>
        internal bool FailsAtTheToken
        {
            get { return Volatile.Read(location: ref _state) == AtTheToken; }
        }

        /// <summary>Makes one call of the account port fail from now on.</summary>
        /// <param name="atTheToken">True for making the token, false for reading the account.</param>
        internal void Start(bool atTheToken)
        {
            Volatile.Write(location: ref _state, value: atTheToken ? AtTheToken : AtTheAccount);
        }

        /// <summary>Lets every call of the account port work again.</summary>
        internal void Stop()
        {
            Volatile.Write(location: ref _state, value: Nowhere);
        }

        private const int Nowhere = 0;
        private const int AtTheAccount = 1;
        private const int AtTheToken = 2;

        private int _state;
    }

    /// <summary>The account port of the product, which fails where the test says.</summary>
    private sealed class FaultyAccountStore : IAccountStore
    {
        /// <summary>Initializes a new instance of the <see cref="FaultyAccountStore"/> class.</summary>
        /// <param name="inner">The account port of the product.</param>
        /// <param name="fault">What the test says about failing.</param>
        public FaultyAccountStore(IAccountStore inner, StoreFault fault)
        {
            _inner = inner;
            _fault = fault;
        }

        /// <inheritdoc />
        public Task<bool> CreateAsync(NewAccountDto account, CancellationToken cancellationToken)
        {
            return _inner.CreateAsync(account: account, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<AccountDto?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return _inner.FindByEmailAsync(email: email, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<AccountDto?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _fault.FailsAtTheAccount
                    ? throw new InvalidOperationException(message: StoreFailure)
                    : _inner.FindByIdAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken)
        {
            return _inner.SetLanguageAsync(
                    accountId: accountId,
                    language: language,
                    cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> QueueMailAsync(
                Guid accountId,
                MailKind kind,
                TimeSpan minimumInterval,
                CancellationToken cancellationToken)
        {
            return _inner.QueueMailAsync(
                    accountId: accountId,
                    kind: kind,
                    minimumInterval: minimumInterval,
                    cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<string?> CreateEmailVerificationTokenAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _fault.FailsAtTheToken
                    ? throw new InvalidOperationException(message: StoreFailure)
                    : _inner.CreateEmailVerificationTokenAsync(
                            accountId: accountId,
                            cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<string?> CreatePasswordResetTokenAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _inner.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        private readonly IAccountStore _inner;
        private readonly StoreFault _fault;
    }
}
