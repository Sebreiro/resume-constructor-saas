using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Hosting;

/// <summary>
/// Proofs of the start order of the host: a host that starts on a database file that did not exist logs no
/// entry at Error or above, and neither does a second start on the same file, nor the first e-mail sent right
/// after a start. The database is made and migrated before anything reads it: the key ring of the session
/// cookie, the health checks and the mail worker. Every entry of every logger of the host is kept, whatever its
/// source and its text, and the tests look at the level only. A warning is allowed: a new database logs one,
/// because its key ring is stored without encryption at rest.
/// </summary>
public sealed class FreshHostLogTests
{
    /// <summary>
    /// A host on a new database file answers the service status route with <c>Ready</c>, and by then it has
    /// logged entries and none of them at Error or above.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_FreshDatabase_LogsNoEntryAtErrorOrAbove()
    {
        using var log = new HostLog();
        await using ResumeApiFactory factory = CreateFactory(log: log);
        using HttpClient client = factory.CreateClient();

        string? status = await ReadStatusAsync(client: client);

        status.ShouldBe(expected: Ready);
        log.Count.ShouldBeGreaterThan(expected: 0);
        log.AtErrorOrAbove().ShouldBeEmpty();
    }

    /// <summary>
    /// A host is started on a new database file and stopped, and a second host is started on the same file, as
    /// after a restart. The second host answers <c>Ready</c> and logs entries of its own, and neither start
    /// logged an entry at Error or above.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_SecondStartOnTheSameDatabase_LogsNoEntryAtErrorOrAbove()
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(path1: folder.FullPath, path2: DatabaseFileName);
        using var log = new HostLog();
        await using (ResumeApiFactory first = CreateFactory(log: log, databasePath: databasePath))
        {
            using HttpClient clientOfFirst = first.CreateClient();
            (await ReadStatusAsync(client: clientOfFirst)).ShouldBe(expected: Ready);
        }

        int entriesOfTheFirstStart = log.Count;
        await using ResumeApiFactory second = CreateFactory(log: log, databasePath: databasePath);
        using HttpClient client = second.CreateClient();

        string? status = await ReadStatusAsync(client: client);

        status.ShouldBe(expected: Ready);
        log.Count.ShouldBeGreaterThan(expected: entriesOfTheFirstStart);
        log.AtErrorOrAbove().ShouldBeEmpty();
    }

    /// <summary>
    /// The first call of a host on a new database file is a sign-up. Its e-mail is caught, its row leaves the
    /// mail queue, and the host has logged no entry at Error or above.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_FreshDatabase_SendsTheFirstMailWithoutAnError()
    {
        using var log = new HostLog();
        await using ResumeApiFactory factory = CreateFactory(log: log);
        using HttpClient client = factory.CreateClient();
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: _longestWait);

        await TestAccounts.SignUpAsync(client: client, email: Email);
        CaughtMail.Message mail = await CaughtMail.WaitForAsync(
                folder: factory.MailFolder,
                recipient: Email,
                cancellationToken: bound.Token);
        await WaitForAnEmptyQueueAsync(factory: factory, cancellationToken: bound.Token);

        mail.Recipient.ShouldBe(expected: Email);
        log.AtErrorOrAbove().ShouldBeEmpty();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Ready = "Ready";
    private const string DatabaseFileName = "resume-constructor.db";

    private static readonly TimeSpan _longestWait = TimeSpan.FromSeconds(seconds: 10);
    private static readonly TimeSpan _betweenLooks = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(HostLog log, string? databasePath = null)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: log),
                databasePath: databasePath);
    }

    private static async Task<string?> ReadStatusAsync(HttpClient client)
    {
        string body = await client.GetStringAsync(requestUri: ApiRoutes.ServiceStatus, cancellationToken: Token);
        using var document = JsonDocument.Parse(json: body);
        return document.RootElement.GetProperty(propertyName: "status").GetString();
    }

    private static async Task WaitForAnEmptyQueueAsync(ResumeApiFactory factory, CancellationToken cancellationToken)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        while (true)
        {
            await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                    cancellationToken: cancellationToken);
            if (!await context.Set<OutboxMessage>().AnyAsync(cancellationToken: cancellationToken))
            {
                return;
            }

            await Task.Delay(delay: _betweenLooks, cancellationToken: cancellationToken);
        }
    }

    private sealed class HostLog : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName)
        {
            return new CategoryLog(entries: _entries, category: categoryName);
        }

        public void Dispose()
        {
            _entries.Clear();
        }

        internal int Count
        {
            get { return _entries.Count; }
        }

        internal string[] AtErrorOrAbove()
        {
            return
            [
                .. _entries
                        .Where(predicate: entry => entry.Level >= LogLevel.Error)
                        .Select(selector: entry => entry.Text),
            ];
        }

        private readonly ConcurrentQueue<(LogLevel Level, string Text)> _entries = new();

        private sealed class CategoryLog : ILogger
        {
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
                string text = formatter(state, exception);
                _entries.Enqueue(item: (logLevel, $"{logLevel} {_category} {eventId.Id}: {text} {exception}"));
            }

            internal CategoryLog(ConcurrentQueue<(LogLevel Level, string Text)> entries, string category)
            {
                _entries = entries;
                _category = category;
            }

            private readonly ConcurrentQueue<(LogLevel Level, string Text)> _entries;
            private readonly string _category;
        }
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
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-fresh-host-").FullName;
        }

        internal string FullPath { get; }
    }
}
