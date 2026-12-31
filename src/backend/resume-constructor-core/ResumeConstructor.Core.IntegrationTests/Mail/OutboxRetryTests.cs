using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Integration.Abstractions.Mail;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of what the mail sender does with an e-mail that could not be sent: the row waits for a delay that
/// doubles with each try, is parked after the tries of the settings and is never sent again, and a row whose
/// taker did not finish is given back after the time-out. Every host has a test clock, a scripted mail port and
/// the settings three tries, a base delay of thirty seconds and a time-out of five minutes. A test makes its
/// account as a stored row, queues its e-mail through the account port and runs the passes of the sender by
/// hand, so no test waits for a delay. Where a test runs several passes in a row, the clock moves two minutes
/// between them: more than every delay before the parking and less than the time-out, so a row is tried again
/// because its delay is over and never because the time-out gave it back. No test calls a route, and the hosted
/// worker of these hosts runs no pass: its poll time is one hour of real time, whatever the test clock shows.
/// The test project does not reference the application layer, so the sender and the delay function are reached
/// by their names.
/// </summary>
public sealed class OutboxRetryTests
{
    /// <summary>
    /// The delay after the first, second, third and fourth failed try is the base delay, twice, four times and
    /// eight times the base delay.
    /// </summary>
    /// <param name="attempts">The number of the try that just failed.</param>
    /// <param name="factor">How many times the base delay the wait is.</param>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    public void For_AttemptsOneToFour_DoublesTheBaseDelay(int attempts, int factor)
    {
        TimeSpan delay = DelayFor(attempts: attempts, baseDelay: _baseDelay);

        delay.ShouldBe(expected: _baseDelay * factor);
    }

    /// <summary>
    /// The delay is one hour as soon as the doubled base delay would be longer: after the eighth try, after the
    /// sixty-fourth, after the greatest number of tries, and for a base delay that is itself longer than an hour.
    /// </summary>
    [Fact]
    public void For_ManyAttempts_IsNeverAboveOneHour()
    {
        DelayFor(attempts: 7, baseDelay: _baseDelay).ShouldBe(expected: _baseDelay * 64);
        DelayFor(attempts: 8, baseDelay: _baseDelay).ShouldBe(expected: _longestDelay);
        DelayFor(attempts: 64, baseDelay: _baseDelay).ShouldBe(expected: _longestDelay);
        DelayFor(attempts: int.MaxValue, baseDelay: _baseDelay).ShouldBe(expected: _longestDelay);
        DelayFor(attempts: 1, baseDelay: TimeSpan.FromHours(hours: 2)).ShouldBe(expected: _longestDelay);
    }

    /// <summary>
    /// After one pass with a mail port that fails, the row is pending again and was taken once, has no taken
    /// time, and is due at the time of the clock plus the base delay. The e-mail was handed over once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_SendFails_MakesTheRowPendingWithALaterDueTime()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: ScriptedMailSender.Always);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);

        await RunPassAsync(services: factory.Services);

        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Pending);
        row.Attempts.ShouldBe(expected: 1);
        row.TakenAt.ShouldBeNull();
        row.DueAt.ShouldBe(expected: _start + _baseDelay);
        sender.Calls.ShouldBe(expected: 1);
        sender.Sent.ShouldBeEmpty();
    }

    /// <summary>
    /// A row whose send failed is not tried before its due time: a second pass at the same time, and a third
    /// one a second before the due time, hand nothing to the mail port.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_BeforeTheDueTime_DoesNotTryAgain()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: ScriptedMailSender.Always);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);
        await RunPassAsync(services: factory.Services);

        await RunPassAsync(services: factory.Services);
        clock.Advance(by: _baseDelay - TimeSpan.FromSeconds(seconds: 1));
        await RunPassAsync(services: factory.Services);

        sender.Calls.ShouldBe(expected: 1);
        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.Attempts.ShouldBe(expected: 1);
    }

    /// <summary>
    /// At its due time the row is tried again, and a second failure makes it pending with a due time of the
    /// clock plus twice the base delay.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_AfterTheDueTime_TriesAgainWithADoubledDelay()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: ScriptedMailSender.Always);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);
        await RunPassAsync(services: factory.Services);

        clock.Advance(by: _baseDelay);
        await RunPassAsync(services: factory.Services);

        sender.Calls.ShouldBe(expected: 2);
        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Pending);
        row.Attempts.ShouldBe(expected: 2);
        row.DueAt.ShouldBe(expected: _start + _baseDelay + (_baseDelay * 2));
    }

    /// <summary>
    /// A send that fails twice and works at the third try deletes the row, and exactly one e-mail, the one for
    /// the account, was handed over.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_SendWorksOnTheThirdTry_DeletesTheRowAfterOneMail()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: 2);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);

        await RunPassesAsync(services: factory.Services, clock: clock, count: 3);

        (await RowsAsync(services: factory.Services)).ShouldBeEmpty();
        sender.Calls.ShouldBe(expected: 3);
        sender.Sent.ShouldHaveSingleItem().Recipient.ShouldBe(expected: Email);
    }

    /// <summary>
    /// With three tries in the settings, the third failure parks the row: it is parked after three attempts, the
    /// two earlier failures were warnings with the event id 3001, and one entry with the event id 3003, at error
    /// level, names the row and the kind.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_LastTryFails_ParksTheRow()
    {
        using var logs = new CapturedLogs();
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: ScriptedMailSender.Always);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender, logs);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);

        await RunPassesAsync(services: factory.Services, clock: clock, count: 3);

        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Parked);
        row.Attempts.ShouldBe(expected: 3);
        CapturedLogEntry[] retried = EntriesOf(logs: logs, eventId: SendFailedEventId);
        retried.Length.ShouldBe(expected: 2);
        retried.ShouldAllBe(elementPredicate: entry => entry.Level == LogLevel.Warning);
        CapturedLogEntry parked = EntriesOf(logs: logs, eventId: ParkedEventId).ShouldHaveSingleItem();
        parked.Level.ShouldBe(expected: LogLevel.Error);
        parked.Value(name: "MessageId").ShouldBe(expected: row.Id.ToString());
        parked.Value(name: "Kind").ShouldBe(expected: nameof(MailKind.VerifyEmail));
    }

    /// <summary>
    /// A parked row is never sent: two later passes, with the clock more than a day ahead and a mail port that
    /// would now work, hand nothing over, and the row stays parked.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_ParkedRow_IsNeverSent()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: 3);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);
        await RunPassesAsync(services: factory.Services, clock: clock, count: 3);

        clock.Advance(by: TimeSpan.FromDays(days: 1));
        await RunPassesAsync(services: factory.Services, clock: clock, count: 2);

        sender.Calls.ShouldBe(expected: 3);
        sender.Sent.ShouldBeEmpty();
        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Parked);
        row.Attempts.ShouldBe(expected: 3);
    }

    /// <summary>
    /// A row that was taken ten minutes before the time of the clock, by a taker that never finished, is given
    /// back by the next pass and sent: the row is gone and its e-mail was handed over.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_RowTakenBeforeTheTimeout_IsGivenBackAndSent()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: 0);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        Guid rowId = await QueueAsync(shared: shared, factory: factory);
        await TakeAsync(services: factory.Services, id: rowId, takenAt: _start - TimeSpan.FromMinutes(minutes: 10));

        await RunPassAsync(services: factory.Services);

        (await RowsAsync(services: factory.Services)).ShouldBeEmpty();
        sender.Sent.ShouldHaveSingleItem().Recipient.ShouldBe(expected: Email);
    }

    /// <summary>
    /// A row that was taken one minute before the time of the clock still belongs to its taker: a pass leaves it
    /// taken, with its one attempt, and hands nothing over.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_RowTakenWithinTheTimeout_IsLeftAlone()
    {
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: 0);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        Guid rowId = await QueueAsync(shared: shared, factory: factory);
        await TakeAsync(services: factory.Services, id: rowId, takenAt: _start - TimeSpan.FromMinutes(minutes: 1));

        await RunPassAsync(services: factory.Services);

        OutboxMessage row = (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Taken);
        row.Attempts.ShouldBe(expected: 1);
        sender.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The failure of the mail port carries a text and the recipient. After two failed tries and the parking of
    /// the row, the entries of both kinds were written, and no entry of the host, of any logger, holds the text
    /// of the failure, the recipient or the text <c>token=</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RunAsync_FailedTry_LogsNoAddressTokenOrExceptionText()
    {
        using var logs = new CapturedLogs();
        using var texts = new LogTexts();
        var clock = new TestClock(now: _start);
        var sender = new ScriptedMailSender(failures: ScriptedMailSender.Always);
        await using ResumeApiFactory shared = SharedFactory(clock: clock, sender: sender, logs, texts);
        await using WebApplicationFactory<Program> factory = WithRetrySettings(shared: shared);
        await QueueAsync(shared: shared, factory: factory);

        await RunPassesAsync(services: factory.Services, clock: clock, count: 3);

        EntriesOf(logs: logs, eventId: SendFailedEventId).ShouldNotBeEmpty();
        EntriesOf(logs: logs, eventId: ParkedEventId).ShouldNotBeEmpty();
        IReadOnlyList<string> all = texts.All();
        all.ShouldNotBeEmpty();
        string[] secrets = [ScriptedMailSender.FailureText, Email, TokenMark];
        foreach (string secret in secrets)
        {
            all.ShouldAllBe(elementPredicate: text => !text.Contains(
                    value: secret,
                    comparisonType: StringComparison.OrdinalIgnoreCase));
        }
    }

    private const string Email = "ada.lovelace@example.test";
    private const string TokenMark = "token=";
    private const string DatabasePathKey = "Database:Path";
    private const string MaxAttempts = "3";
    private const string RetryBaseDelay = "00:00:30";
    private const string TakeTimeout = "00:05:00";
    private const int SendFailedEventId = 3001;
    private const int ParkedEventId = 3003;

    private const string ApplicationNamespace = "ResumeConstructor.Core.Application";
    private const string SenderTypeName = ApplicationNamespace + ".Mail.OutboxSender";
    private const string SenderPassName = "SendDueAsync";
    private const string DelayTypeName = ApplicationNamespace + ".Mail.RetryDelay";
    private const string DelayFunctionName = "For";

    private static readonly DateTimeOffset _start = new(
            year: 2031,
            month: 3,
            day: 4,
            hour: 9,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly TimeSpan _baseDelay = TimeSpan.FromSeconds(seconds: 30);
    private static readonly TimeSpan _longestDelay = TimeSpan.FromHours(hours: 1);
    private static readonly TimeSpan _betweenPasses = TimeSpan.FromMinutes(minutes: 2);

    private static ResumeApiFactory SharedFactory(
            TestClock clock,
            ScriptedMailSender sender,
            params ILoggerProvider[] logProviders)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            services.AddSingleton<IMailSender>(implementationInstance: sender);
            foreach (ILoggerProvider provider in logProviders)
            {
                services.AddSingleton<ILoggerProvider>(implementationInstance: provider);
            }
        });
    }

    private static WebApplicationFactory<Program> WithRetrySettings(ResumeApiFactory shared)
    {
        string? databasePath = shared.Services.GetRequiredService<IConfiguration>()[DatabasePathKey];
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: DatabasePathKey, value: databasePath);
            builder.UseSetting(key: "Mail:MaxAttempts", value: MaxAttempts);
            builder.UseSetting(key: "Mail:RetryBaseDelay", value: RetryBaseDelay);
            builder.UseSetting(key: "Mail:TakeTimeout", value: TakeTimeout);
        });
    }

    private static async Task<Guid> QueueAsync(ResumeApiFactory shared, WebApplicationFactory<Program> factory)
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: shared, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        bool isQueued = await store.QueueMailAsync(
                accountId: accountId,
                kind: MailKind.VerifyEmail,
                minimumInterval: TimeSpan.Zero,
                cancellationToken: TestContext.Current.CancellationToken);
        isQueued.ShouldBeTrue();
        return (await RowsAsync(services: factory.Services)).ShouldHaveSingleItem().Id;
    }

    private static async Task TakeAsync(IServiceProvider services, Guid id, DateTimeOffset takenAt)
    {
        bool isTaken = await services.GetRequiredService<IOutboxStore>().TryTakeAsync(
                id: id,
                now: takenAt,
                cancellationToken: TestContext.Current.CancellationToken);
        isTaken.ShouldBeTrue();
    }

    private static async Task RunPassesAsync(IServiceProvider services, TestClock clock, int count)
    {
        for (int pass = 0; pass < count; pass++)
        {
            await RunPassAsync(services: services);
            clock.Advance(by: _betweenPasses);
        }
    }

    private static async Task RunPassAsync(IServiceProvider services)
    {
        Type senderType = ApplicationType(name: SenderTypeName);
        MethodInfo pass = senderType
                .GetMethod(name: SenderPassName, bindingAttr: BindingFlags.Instance | BindingFlags.NonPublic)
                .ShouldNotBeNull();
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        object sender = scope.ServiceProvider.GetRequiredService(serviceType: senderType);
        object? running = pass.Invoke(obj: sender, parameters: [TestContext.Current.CancellationToken]);
        await running.ShouldBeAssignableTo<Task>().ShouldNotBeNull();
    }

    private static TimeSpan DelayFor(int attempts, TimeSpan baseDelay)
    {
        MethodInfo function = ApplicationType(name: DelayTypeName)
                .GetMethod(name: DelayFunctionName, bindingAttr: BindingFlags.Static | BindingFlags.NonPublic)
                .ShouldNotBeNull();
        return function.Invoke(obj: null, parameters: [attempts, baseDelay]).ShouldBeOfType<TimeSpan>();
    }

    private static Type ApplicationType(string name)
    {
        return Assembly.Load(assemblyString: ApplicationNamespace)
                .GetType(name: name, throwOnError: false)
                .ShouldNotBeNull(customMessage: $"The application layer has no type {name}.");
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

    private static CapturedLogEntry[] EntriesOf(CapturedLogs logs, int eventId)
    {
        return
        [
            .. logs.InNamespace(rootNamespace: ApplicationNamespace)
                    .Where(predicate: entry => entry.EventId == eventId),
        ];
    }

    private sealed class LogTexts : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName)
        {
            return this;
        }

        public void Dispose()
        {
            _texts.Clear();
        }

        public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
        {
            _texts.Enqueue(item: formatter(state, exception));
            if (exception is not null)
            {
                _texts.Enqueue(item: exception.ToString());
            }

            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (KeyValuePair<string, object?> pair in pairs)
                {
                    _texts.Enqueue(item: Convert.ToString(
                            value: pair.Value,
                            provider: CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }
        }

        internal IReadOnlyList<string> All()
        {
            return [.. _texts];
        }

        private readonly ConcurrentQueue<string> _texts = new();
    }
}
