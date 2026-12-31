using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of the signal between a use case and the mail worker. The first five make a signal of their own with
/// the system clock: a notification that came before a wait ends the wait at once, one that comes during a wait
/// ends it, several count as one, a wait without one ends at its time-out, and a cancelled wait throws. The
/// others run the real host with the poll time of every test host, one hour, so a pass starts by the signal
/// only: the e-mail of a sign-up leaves at once, for a new address and for a known one, and a host that finds a
/// row at its start sends it only after its first wait ended. The test project does not reference the
/// application layer, so the signal is reached by its name.
/// </summary>
public sealed class OutboxSignalTests
{
    /// <summary>A wait that starts after a notification ends at once and says that it was notified.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task WaitAsync_NotifiedBefore_ReturnsAtOnce()
    {
        object signal = NewSignal();
        Notify(signal: signal);

        bool isNotified = await WaitAsync(
                signal: signal,
                timeout: _longWait,
                cancellationToken: TestContext.Current.CancellationToken);

        isNotified.ShouldBeTrue();
    }

    /// <summary>A wait that is still running when the notification comes ends and says that it was notified.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task WaitAsync_NotifiedWhileWaiting_Returns()
    {
        object signal = NewSignal();
        Task<bool> waiting = WaitAsync(
                signal: signal,
                timeout: _longWait,
                cancellationToken: TestContext.Current.CancellationToken);
        bool hadEnded = waiting.IsCompleted;

        Notify(signal: signal);
        bool isNotified = await waiting;

        hadEnded.ShouldBeFalse();
        isNotified.ShouldBeTrue();
    }

    /// <summary>
    /// A wait of 100 ms that nobody notifies ends by its time-out: it says that it was not notified, and it did
    /// not end at once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task WaitAsync_NeverNotified_ReturnsAfterTheTimeout()
    {
        object signal = NewSignal();
        long started = TimeProvider.System.GetTimestamp();

        bool isNotified = await WaitAsync(
                signal: signal,
                timeout: _shortWait,
                cancellationToken: TestContext.Current.CancellationToken);

        isNotified.ShouldBeFalse();
        TimeProvider.System.GetElapsedTime(startingTimestamp: started).ShouldBeGreaterThan(expected: _atLeast);
    }

    /// <summary>
    /// Two notifications before a wait count as one: the first wait ends at once, and the second runs into its
    /// time-out.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task WaitAsync_NotifiedTwiceBefore_WakesOnce()
    {
        object signal = NewSignal();
        Notify(signal: signal);
        Notify(signal: signal);

        bool first = await WaitAsync(
                signal: signal,
                timeout: _longWait,
                cancellationToken: TestContext.Current.CancellationToken);
        bool second = await WaitAsync(
                signal: signal,
                timeout: _shortWait,
                cancellationToken: TestContext.Current.CancellationToken);

        first.ShouldBeTrue();
        second.ShouldBeFalse();
    }

    /// <summary>A wait whose token is cancelled ends with the failure of a cancelled call.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task WaitAsync_Cancelled_Throws()
    {
        object signal = NewSignal();
        using var source = new CancellationTokenSource();
        Task<bool> waiting = WaitAsync(signal: signal, timeout: _longWait, cancellationToken: source.Token);

        await source.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(actual: () => waiting);
    }

    /// <summary>
    /// On a host whose worker polls once an hour, the verification e-mail of a sign-up is caught within five
    /// seconds: the sign-up notified the worker.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_PollIntervalOneHour_SendsTheMailAtOnce()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithDocuments(shared: shared);
        using HttpClient client = factory.CreateClient();
        string? pollInterval = factory.Services.GetRequiredService<IConfiguration>()[PollIntervalKey];

        await TestAccounts.SignUpAsync(client: client, email: Email);
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: shared.MailFolder, count: 1);

        pollInterval.ShouldBe(expected: OneHour);
        CaughtMail.Message mail = mails.ShouldHaveSingleItem();
        mail.Recipient.ShouldBe(expected: Email);
        mail.Subject.ShouldBe(expected: VerifySubject);
    }

    /// <summary>
    /// A sign-up for the address of a verified account also notifies the worker: the e-mail "you already have an
    /// account" is caught within five seconds, beside the verification e-mail of the first sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_KnownAddress_AlsoSendsAtOnce()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithDocuments(shared: shared);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        IReadOnlyList<CaughtMail.Message> first = await WaitForMailsAsync(folder: shared.MailFolder, count: 1);
        await MarkVerifiedAsync(services: factory.Services);

        await TestAccounts.SignUpAsync(client: client, email: Email);
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: shared.MailFolder, count: 2);

        first.ShouldHaveSingleItem().Subject.ShouldBe(expected: VerifySubject);
        string[] expected = [AccountExistsSubject, VerifySubject];
        mails.Select(selector: mail => mail.Subject)
                .Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: expected.Order(comparer: StringComparer.Ordinal));
        mails.ShouldAllBe(elementPredicate: mail => string.Equals(
                a: mail.Recipient,
                b: Email,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// A host that starts on a database in which an earlier host, stopped since, left a queued row does not
    /// send the row at its start: 500 ms later the row is still stored, pending and never taken, and no e-mail
    /// was caught, because the worker waits before its first pass. After a notification of the signal of the
    /// host the e-mail is caught.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_RowLeftByAnEarlierHost_IsNotSentBeforeTheFirstWaitEnds()
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(path1: folder.FullPath, path2: "left-behind.db");
        await QueueOnAStoppedHostAsync(databasePath: databasePath);
        await using var factory = new ResumeApiFactory(databasePath: databasePath);
        IServiceProvider services = factory.Services;

        await Task.Delay(delay: _startWait, cancellationToken: TestContext.Current.CancellationToken);
        OutboxMessage[] rowsAfterTheStart = await RowsAsync(services: services);
        IReadOnlyList<CaughtMail.Message> mailsAfterTheStart = CaughtMail.ReadAll(folder: factory.MailFolder);
        Notify(signal: services.GetRequiredService(serviceType: SignalType()));
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);

        OutboxMessage row = rowsAfterTheStart.ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Pending);
        row.Attempts.ShouldBe(expected: 0);
        row.TakenAt.ShouldBeNull();
        mailsAfterTheStart.ShouldBeEmpty();
        mails.ShouldHaveSingleItem().Recipient.ShouldBe(expected: Email);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string VerifySubject = "Verify your e-mail address";
    private const string AccountExistsSubject = "You already have an account";
    private const string PollIntervalKey = "Mail:PollInterval";
    private const string OneHour = "01:00:00";
    private const int MailWaitSeconds = 5;

    private const string ApplicationAssembly = "ResumeConstructor.Core.Application";
    private const string SignalTypeName = ApplicationAssembly + ".Mail.OutboxSignal";
    private const string NotifyName = "Notify";
    private const string WaitName = "WaitAsync";
    private const BindingFlags InternalMember = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly TimeSpan _longWait = TimeSpan.FromSeconds(seconds: 10);
    private static readonly TimeSpan _shortWait = TimeSpan.FromMilliseconds(milliseconds: 100);
    private static readonly TimeSpan _atLeast = TimeSpan.FromMilliseconds(milliseconds: 50);
    private static readonly TimeSpan _startWait = TimeSpan.FromMilliseconds(milliseconds: 500);
    private static readonly TimeSpan _pollDelay = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static Type SignalType()
    {
        return Assembly.Load(assemblyString: ApplicationAssembly)
                .GetType(name: SignalTypeName, throwOnError: false)
                .ShouldNotBeNull(customMessage: $"The application layer has no type {SignalTypeName}.");
    }

    private static object NewSignal()
    {
        return Activator.CreateInstance(type: SignalType(), args: [TimeProvider.System]).ShouldNotBeNull();
    }

    private static void Notify(object signal)
    {
        MethodInfo notify = signal.GetType()
                .GetMethod(name: NotifyName, bindingAttr: InternalMember)
                .ShouldNotBeNull();
        _ = notify.Invoke(obj: signal, parameters: null);
    }

    private static Task<bool> WaitAsync(object signal, TimeSpan timeout, CancellationToken cancellationToken)
    {
        MethodInfo wait = signal.GetType()
                .GetMethod(name: WaitName, bindingAttr: InternalMember)
                .ShouldNotBeNull();
        return wait.Invoke(obj: signal, parameters: [timeout, cancellationToken])
                .ShouldBeAssignableTo<Task<bool>>()
                .ShouldNotBeNull();
    }

    private static WebApplicationFactory<Program> WithDocuments(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: "Documents:TermsVersion", value: TestAccounts.DocumentVersion);
            builder.UseSetting(key: "Documents:PrivacyVersion", value: TestAccounts.DocumentVersion);
        });
    }

    private static async Task QueueOnAStoppedHostAsync(string databasePath)
    {
        await using var earlier = new ResumeApiFactory(databasePath: databasePath);
        Guid accountId = await TestAccounts.AddStoredAsync(factory: earlier, email: Email);
        await using AsyncServiceScope scope = earlier.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        bool isQueued = await store.QueueMailAsync(
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                minimumInterval: TimeSpan.Zero,
                cancellationToken: TestContext.Current.CancellationToken);
        isQueued.ShouldBeTrue();
    }

    private static async Task<IReadOnlyList<CaughtMail.Message>> WaitForMailsAsync(string folder, int count)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(
                token: TestContext.Current.CancellationToken);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        IReadOnlyList<CaughtMail.Message> mails = CaughtMail.ReadAll(folder: folder);
        while (mails.Count < count && !bound.IsCancellationRequested)
        {
            await Task.Delay(delay: _pollDelay, cancellationToken: TestContext.Current.CancellationToken);
            mails = CaughtMail.ReadAll(folder: folder);
        }

        return mails;
    }

    private static async Task MarkVerifiedAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        int changed = await context.Set<StoredAccount>().ExecuteUpdateAsync(
                setPropertyCalls: setters => setters.SetProperty(
                        propertyExpression: account => account.EmailConfirmed,
                        valueExpression: true),
                cancellationToken: TestContext.Current.CancellationToken);
        changed.ShouldBe(expected: 1);
    }

    private static async Task<OutboxMessage[]> RowsAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<OutboxMessage>()
                .AsNoTracking()
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private sealed class TempFolder : IDisposable
    {
        public void Dispose()
        {
            ResumeApiFactory.ClearConnectionPools();
            Directory.Delete(path: FullPath, recursive: true);
        }

        internal TempFolder()
        {
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-signal-").FullName;
        }

        internal string FullPath { get; }
    }
}
