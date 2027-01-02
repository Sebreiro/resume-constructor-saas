using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.ServiceStatus;

/// <summary>
/// Proofs of the service status endpoint on the real host: the answer passes the HTTP layer, the application
/// layer and the data access layer, and comes from the host's own database file; a database that cannot be used
/// is the answer <c>NotReady</c>, not an error; and no body holds more than the readiness code, a path or an
/// exception text.
/// </summary>
public sealed class ServiceStatusEndpointTests
{
    /// <summary>
    /// A host whose database file was made and migrated at its start answers 200 with a body that is exactly the
    /// readiness code <c>Ready</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigratedDatabase_Returns200Ready()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        StatusResult result = await GetStatusAsync(client: client);

        ShouldBeTheBody(result: result, expectedBody: ReadyBody);
    }

    /// <summary>
    /// A host whose database lacks a committed migration, here after the chain was migrated down to the empty
    /// database, answers 200 with a body that is exactly the readiness code <c>NotReady</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_PendingMigration_Returns200NotReady()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await MigrateDownAsync(factory: factory);

        StatusResult result = await GetStatusAsync(client: client);

        ShouldBeTheBody(result: result, expectedBody: NotReadyBody);
    }

    /// <summary>
    /// A database that holds a migration the build does not know was changed by a later build. The reader says that it
    /// is not ready, although no migration of the build is missing, and the route answers 200 with a body that is
    /// exactly the readiness code <c>NotReady</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigrationOfALaterBuild_Returns200NotReady()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await LaterMigration.AddAsync(factory: factory);

        bool isReady = await factory.Services.GetRequiredService<IDatabaseStatusReader>()
                .IsReadyAsync(cancellationToken: TestContext.Current.CancellationToken);
        StatusResult result = await GetStatusAsync(client: client);

        isReady.ShouldBeFalse();
        ShouldBeTheBody(result: result, expectedBody: NotReadyBody);
    }

    /// <summary>
    /// A host whose database file was removed after its start answers 200 with <c>NotReady</c>, and the question
    /// does not make the file again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_DatabaseFileRemoved_Returns200NotReady()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        string databasePath = factory.Services.GetRequiredService<DatabaseFile>().FullPath;
        await RemoveTheFileAsync(factory: factory);

        StatusResult result = await GetStatusAsync(client: client);

        ShouldBeTheBody(result: result, expectedBody: NotReadyBody);
        File.Exists(path: databasePath).ShouldBeFalse();
    }

    /// <summary>
    /// A host whose database file was replaced after its start by a file that is not a database answers 200 with
    /// <c>NotReady</c>: the error of the database engine is an answer, not a failed request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_FileIsNotADatabase_Returns200NotReady()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await BreakTheFileAsync(factory: factory);

        StatusResult result = await GetStatusAsync(client: client);

        ShouldBeTheBody(result: result, expectedBody: NotReadyBody);
    }

    /// <summary>
    /// The answer says only that the database is not ready, so the log says why: one question to a database that
    /// fails writes exactly one entry of the reader, at error level, with the event id 2002 and the error of the
    /// database engine.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_FileIsNotADatabase_WritesTheReasonToTheLog()
    {
        await ShouldWriteTheReasonAsync(
                breakTheDatabase: BreakTheFileAsync,
                eventId: DatabaseUnreadableEventId,
                text: NotADatabaseError);
    }

    /// <summary>
    /// One question to a database whose file is gone writes exactly one entry of the reader, at error level, with the
    /// event id 2003. The engine reports no error for it that the entry could hold.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_DatabaseFileRemoved_WritesTheReasonToTheLog()
    {
        await ShouldWriteTheReasonAsync(
                breakTheDatabase: RemoveTheFileAsync,
                eventId: DatabaseUnopenedEventId,
                text: "The database cannot be opened, so it is not ready");
    }

    /// <summary>
    /// One question to a database that lacks every committed migration writes exactly one entry of the reader, at error
    /// level, with the event id 2004.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_PendingMigration_WritesTheReasonToTheLog()
    {
        await ShouldWriteTheReasonAsync(
                breakTheDatabase: MigrateDownAsync,
                eventId: MigrationMissingEventId,
                text: "The database lacks a migration, so it is not ready");
    }

    /// <summary>
    /// One question to a database that holds a migration the build does not know writes exactly one entry of the
    /// reader, at error level, with the event id 2006 and the name of the migration.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigrationOfALaterBuild_WritesTheReasonToTheLog()
    {
        await ShouldWriteTheReasonAsync(
                breakTheDatabase: LaterMigration.AddAsync,
                eventId: MigrationUnknownEventId,
                text: $"The database holds the migration {LaterMigration.Name}, which this build does not know");
    }

    /// <summary>A database that is ready writes no entry of the reader.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigratedDatabase_WritesNothingToTheLog()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory factory = CreateFactory(logs: logs);
        using HttpClient client = factory.CreateClient();

        await GetStatusAsync(client: client);

        LinesOfTheReader(logs: logs).ShouldBeEmpty();
    }

    /// <summary>
    /// The body is a JSON object with exactly one member, <c>status</c>, whether the database is ready or not: no
    /// engine name, path, version or migration name leaves the server.
    /// </summary>
    /// <param name="migrated">Whether every committed migration is applied when the route is asked.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetServiceStatus_AnyState_SendsOnlyTheStatusMember(bool migrated)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        if (!migrated)
        {
            await MigrateDownAsync(factory: factory);
        }

        StatusResult result = await GetStatusAsync(client: client);

        using var document = JsonDocument.Parse(json: result.Body);
        document.RootElement.ValueKind.ShouldBe(expected: JsonValueKind.Object);
        document.RootElement.EnumerateObject().Select(selector: member => member.Name)
                .ShouldBe(expected: ["status"], customMessage: result.Body);
    }

    /// <summary>
    /// When the reader of the database status throws, here an exception whose message holds a path, the answer is
    /// a 500 ProblemDetails with a <c>traceId</c> whose body holds neither that path, nor the message, nor the name
    /// of the host's own database file, in Development and in Production.
    /// </summary>
    /// <param name="environment">The host environment.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task GetServiceStatus_ReaderThrows_Returns500WithoutThePathOrTheExceptionText(string environment)
    {
        await using var factory = new ResumeApiFactory(
                environment: environment,
                testServices: services => services.AddSingleton<IDatabaseStatusReader, ThrowingStatusReader>());
        using HttpClient client = factory.CreateClient();
        string databaseFileName = Path.GetFileName(
                path: factory.Services.GetRequiredService<DatabaseFile>().FullPath);

        StatusResult result = await GetStatusAsync(client: client);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError);
        result.MediaType.ShouldBe(expected: "application/problem+json");
        using var document = JsonDocument.Parse(json: result.Body);
        document.RootElement.GetProperty(propertyName: "traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        result.Body.ShouldNotContain(expected: SecretFolder, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: SecretText, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: databaseFileName, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: "Exception", caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: nameof(ThrowingStatusReader), caseSensitivity: Case.Insensitive);
    }

    private const string ReadyBody = """{"status":"Ready"}""";
    private const string NotReadyBody = """{"status":"NotReady"}""";
    private const string SecretFolder = "secret-folder";
    private const string SecretText = "SECRET-READER-TEXT";
    private const string NotADatabaseText = "This file is not a database. ";
    private const string NotADatabaseError = "SQLite Error 26";
    private const int DatabaseUnreadableEventId = 2002;
    private const int DatabaseUnopenedEventId = 2003;
    private const int MigrationMissingEventId = 2004;
    private const int MigrationUnknownEventId = 2006;

    private static ResumeApiFactory CreateFactory(EveryLogEntry logs)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
    }

    private static LoggedEntry[] LinesOfTheReader(EveryLogEntry logs)
    {
        return
        [
            .. logs.Entries.Where(predicate: entry => string.Equals(
                    a: entry.Category,
                    b: typeof(DatabaseStatusReader).FullName,
                    comparisonType: StringComparison.Ordinal)),
        ];
    }

    /// <summary>
    /// Asks a host whose database was broken after its start once, and expects exactly one entry of the reader, at
    /// error level, with the given event id and text.
    /// </summary>
    private static async Task ShouldWriteTheReasonAsync(
            Func<ResumeApiFactory, Task> breakTheDatabase,
            int eventId,
            string text)
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory factory = CreateFactory(logs: logs);
        using HttpClient client = factory.CreateClient();
        await breakTheDatabase(factory);

        await GetStatusAsync(client: client);

        LoggedEntry entry = LinesOfTheReader(logs: logs).ShouldHaveSingleItem();
        entry.Level.ShouldBe(expected: LogLevel.Error);
        entry.EventId.ShouldBe(expected: eventId);
        entry.Text.ShouldContain(expected: text);
    }

    private static Task RemoveTheFileAsync(ResumeApiFactory factory)
    {
        ResumeApiFactory.ClearConnectionPools();
        File.Delete(path: factory.Services.GetRequiredService<DatabaseFile>().FullPath);
        return Task.CompletedTask;
    }

    private static async Task<StatusResult> GetStatusAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return new StatusResult(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                body: body);
    }

    private static async Task BreakTheFileAsync(ResumeApiFactory factory)
    {
        string databasePath = factory.Services.GetRequiredService<DatabaseFile>().FullPath;
        ResumeApiFactory.ClearConnectionPools();
        await File.WriteAllTextAsync(
                path: databasePath,
                contents: string.Concat(values: Enumerable.Repeat(element: NotADatabaseText, count: 300)),
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task MigrateDownAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        await context.GetService<IMigrator>().MigrateAsync(
                targetMigration: Migration.InitialDatabase,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static void ShouldBeTheBody(StatusResult result, string expectedBody)
    {
        result.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: result.Body);
        using var actual = JsonDocument.Parse(json: result.Body);
        using var expected = JsonDocument.Parse(json: expectedBody);
        JsonElement.DeepEquals(element1: actual.RootElement, element2: expected.RootElement)
                .ShouldBeTrue(customMessage: result.Body);
    }

    private sealed class StatusResult
    {
        internal StatusResult(HttpStatusCode statusCode, string? mediaType, string body)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Body = body;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Body { get; }
    }

    private sealed class ThrowingStatusReader : IDatabaseStatusReader
    {
        public Task<bool> IsReadyAsync(CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(
                    message: $"{SecretText}: cannot open /srv/{SecretFolder}/resume-constructor.db");
        }
    }
}
