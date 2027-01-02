using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of what the host does with its database file at its start: it makes the file and a missing folder,
/// applies the migrations in every environment, leaves a database of a later build as it is, gives every test host a
/// file of its own, and does not start when the file cannot be made or opened, after one error entry that names the
/// full path.
/// </summary>
public sealed class DatabaseStartupTests
{
    /// <summary>
    /// A host whose database path lies under a file cannot make its folder: the start fails, and the data access
    /// layer writes exactly one log entry, at error level, with the event id 2000 and the full path of the file.
    /// </summary>
    [Fact]
    public void CreateClient_DatabasePathUnderAFile_FailsAfterOneDalErrorEntry()
    {
        using var folder = new TempFolder();
        string blocker = Path.Combine(path1: folder.FullPath, path2: "not-a-folder");
        File.WriteAllText(path: blocker, contents: "a file where the database folder should be");
        string databasePath = Path.Combine(path1: blocker, path2: "resume-constructor.db");
        using var logs = new CapturedLogs();
        using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs),
                databasePath: databasePath);

        Should.Throw<IOException>(actual: () => factory.CreateClient());

        IReadOnlyList<CapturedLogEntry> entries = logs.InNamespace(rootNamespace: DalNamespace);
        CapturedLogEntry entry = entries.ShouldHaveSingleItem();
        entry.Category.ShouldBe(expected: typeof(DatabaseMigrator).FullName);
        entry.Level.ShouldBe(expected: LogLevel.Error);
        entry.EventId.ShouldBe(expected: DatabaseUnavailableEventId);
        entry.Value(name: "Path").ShouldBe(expected: databasePath);
        File.Exists(path: databasePath).ShouldBeFalse();
    }

    /// <summary>
    /// A host whose database path is a root folder, which no file can replace, cannot open its database: the
    /// start fails with the error of the database engine, and the data access layer writes exactly one log
    /// entry, at error level, with the event id 2000 and that path.
    /// </summary>
    [Fact]
    public void CreateClient_DatabasePathIsARootFolder_FailsAfterOneDalErrorEntry()
    {
        string databasePath = Path.GetPathRoot(path: Path.GetTempPath())
                ?? throw new InvalidOperationException(message: "The temp folder has no root.");
        using var logs = new CapturedLogs();
        using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs),
                databasePath: databasePath);

        Should.Throw<DbException>(actual: () => factory.CreateClient());

        CapturedLogEntry entry = logs.InNamespace(rootNamespace: DalNamespace).ShouldHaveSingleItem();
        entry.Level.ShouldBe(expected: LogLevel.Error);
        entry.EventId.ShouldBe(expected: DatabaseUnavailableEventId);
        entry.Value(name: "Path").ShouldBe(expected: databasePath);
    }

    /// <summary>A host whose database path names a folder that does not exist makes the folder and the file.</summary>
    [Fact]
    public void CreateClient_MissingFolder_MakesTheFolderAndTheFile()
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(
                path1: folder.FullPath,
                path2: "missing",
                path3: "deeper",
                path4: "resume-constructor.db");
        using var factory = new ResumeApiFactory(databasePath: databasePath);

        using HttpClient client = factory.CreateClient();

        File.Exists(path: databasePath).ShouldBeTrue();
    }

    /// <summary>
    /// A host in the Production environment applies the migrations at its start too: the status route answers
    /// <c>Ready</c>, which it does only when no committed migration is pending.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_ProductionEnvironment_AppliesTheMigrations()
    {
        await using var factory = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = factory.CreateClient();

        string body = await client.GetStringAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(json: body);
        document.RootElement.GetProperty(propertyName: "status").GetString().ShouldBe(expected: "Ready");
    }

    /// <summary>
    /// A host that starts on a database which a later build changed applies no migration to it, also when the database
    /// lacks one of its own. It starts all the same, so the status route can answer <c>NotReady</c>, and the start
    /// writes one entry, at error level, with the event id 2006 and the name of the migration it does not know.
    /// </summary>
    /// <param name="lacksOne">Whether the database also lacks the newest migration of the host.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateClient_DatabaseOfALaterBuild_ChangesNothingAndAnswersNotReady(bool lacksOne)
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(path1: folder.FullPath, path2: "resume-constructor.db");
        string[] before = await MakeTheDatabaseOfALaterBuildAsync(databasePath: databasePath, lacksOne: lacksOne);
        using var logs = new CapturedLogs();
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs),
                databasePath: databasePath);

        using HttpClient client = factory.CreateClient();
        CapturedLogEntry entry = logs.InNamespace(rootNamespace: DalNamespace).ShouldHaveSingleItem();
        string body = await client.GetStringAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);

        (await ReadHistoryAsync(factory: factory)).ShouldBe(expected: before);
        entry.Category.ShouldBe(expected: typeof(DatabaseMigrator).FullName);
        entry.Level.ShouldBe(expected: LogLevel.Error);
        entry.EventId.ShouldBe(expected: MigrationUnknownEventId);
        entry.Value(name: "Migration").ShouldBe(expected: LaterMigration.Name);
        using var document = JsonDocument.Parse(json: body);
        document.RootElement.GetProperty(propertyName: "status").GetString().ShouldBe(expected: "NotReady");
    }

    /// <summary>
    /// Two factories that are given no database path use two files in two temp folders, and neither folder is
    /// left after the factories are disposed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_TwoFactories_UseTheirOwnFiles()
    {
        string firstFile;
        string secondFile;
        await using (var first = new ResumeApiFactory())
        await using (var second = new ResumeApiFactory())
        {
            using HttpClient firstClient = first.CreateClient();
            using HttpClient secondClient = second.CreateClient();
            firstFile = first.Services.GetRequiredService<DatabaseFile>().FullPath;
            secondFile = second.Services.GetRequiredService<DatabaseFile>().FullPath;
            File.Exists(path: firstFile).ShouldBeTrue();
            File.Exists(path: secondFile).ShouldBeTrue();
        }

        string? firstFolder = Path.GetDirectoryName(path: firstFile);
        string? secondFolder = Path.GetDirectoryName(path: secondFile);
        string.Equals(a: firstFile, b: secondFile, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        string.Equals(a: firstFolder, b: secondFolder, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        Directory.Exists(path: firstFolder).ShouldBeFalse();
        Directory.Exists(path: secondFolder).ShouldBeFalse();
    }

    /// <summary>
    /// A relative database path is combined with the content root of the host, so the file does not depend on
    /// the folder the process was started in.
    /// </summary>
    [Fact]
    public void Resolve_RelativePath_IsCombinedWithTheContentRoot()
    {
        string root = Path.Combine(path1: Path.GetTempPath(), path2: "resume-constructor-content-root");
        string contentRoot = Path.Combine(path1: root, path2: "host");

        var file = DatabaseFile.Resolve(
                configuredPath: Path.Combine(path1: "..", path2: "data", path3: "resume-constructor.db"),
                contentRootPath: contentRoot);

        file.FullPath.ShouldBe(expected: Path.Combine(path1: root, path2: "data", path3: "resume-constructor.db"));
    }

    /// <summary>A full database path is kept as it is, whatever the content root of the host is.</summary>
    [Fact]
    public void Resolve_AbsolutePath_IsKept()
    {
        string root = Path.Combine(path1: Path.GetTempPath(), path2: "resume-constructor-content-root");
        string absolutePath = Path.Combine(path1: root, path2: "elsewhere", path3: "resume-constructor.db");

        var file = DatabaseFile.Resolve(
                configuredPath: absolutePath,
                contentRootPath: Path.Combine(path1: root, path2: "host"));

        file.FullPath.ShouldBe(expected: absolutePath);
    }

    /// <summary>
    /// The registration of the data access layer fails when the configuration holds no database path, and the
    /// failure names the setting; nothing is registered.
    /// </summary>
    [Fact]
    public void AddDal_MissingDatabasePath_NamesTheSetting()
    {
        var services = new ServiceCollection();
        IConfigurationRoot configuration = new ConfigurationBuilder().Build();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(actual: () =>
                services.AddDal(configuration: configuration, contentRootPath: Path.GetTempPath()));

        exception.Message.ShouldContain(expected: "Database:Path");
        services.ShouldBeEmpty();
    }

    /// <summary>
    /// In the Development environment the settings of the host name the database file of the local run. From
    /// the project folder of the host, which is the content root of <c>dotnet run</c>, the path is the file
    /// <c>.local/data/resume-constructor.db</c> under the repository root. The files are read without the
    /// environment variables of the machine and without building a host, so no host starts and no file is made.
    /// </summary>
    [Fact]
    public void CreateBuilder_Development_NamesTheLocalDatabaseFile()
    {
        using ConfigurationManager configuration = HostSettingsFiles.Read(environment: Environments.Development);

        string? configuredPath = configuration[key: "Database:Path"];

        configuredPath.ShouldNotBeNull();
        var file = DatabaseFile.Resolve(
                configuredPath: configuredPath,
                contentRootPath: RepositoryRoot.PathOf(relativePath: HostSettingsFiles.HostProjectPath));
        file.FullPath.ShouldBe(expected: RepositoryRoot.PathOf(relativePath: LocalDatabasePath));
    }

    /// <summary>
    /// A database path that is empty or only white space is a missing setting, not a path: the registration of
    /// the data access layer fails, the failure names the setting, and nothing is registered. Without this the
    /// content root itself would be taken for the database file.
    /// </summary>
    /// <param name="configuredPath">The value of the setting.</param>
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void AddDal_BlankDatabasePath_NamesTheSetting(string configuredPath)
    {
        var services = new ServiceCollection();
        IConfigurationRoot configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                        initialData: [new KeyValuePair<string, string?>(key: "Database:Path", value: configuredPath)])
                .Build();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(actual: () =>
                services.AddDal(configuration: configuration, contentRootPath: Path.GetTempPath()));

        exception.Message.ShouldContain(expected: "Database:Path");
        services.ShouldBeEmpty();
    }

    private const string DalNamespace = "ResumeConstructor.Core.DAL";
    private const string LocalDatabasePath = ".local/data/resume-constructor.db";
    private const int DatabaseUnavailableEventId = 2000;
    private const int MigrationUnknownEventId = 2006;

    /// <summary>Makes a database that a later build changed, and gives the migrations in its history.</summary>
    private static async Task<string[]> MakeTheDatabaseOfALaterBuildAsync(string databasePath, bool lacksOne)
    {
        await using var factory = new ResumeApiFactory(databasePath: databasePath);
        await using ResumeDbContext context = await OpenAsync(factory: factory);
        if (lacksOne)
        {
            await context.GetService<IMigrator>().MigrateAsync(
                    targetMigration: context.Database.GetMigrations().SkipLast(count: 1).Last(),
                    cancellationToken: TestContext.Current.CancellationToken);
        }

        await LaterMigration.AddAsync(factory: factory);
        return await ReadHistoryAsync(factory: factory);
    }

    private static async Task<string[]> ReadHistoryAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await OpenAsync(factory: factory);
        return
        [
            .. await context.Database.GetAppliedMigrationsAsync(
                    cancellationToken: TestContext.Current.CancellationToken),
        ];
    }

    private static async Task<ResumeDbContext> OpenAsync(ResumeApiFactory factory)
    {
        return await factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>().CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private sealed class TempFolder : IDisposable
    {
        public void Dispose()
        {
            Directory.Delete(path: FullPath, recursive: true);
        }

        internal TempFolder()
        {
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-startup-").FullName;
        }

        internal string FullPath { get; }
    }
}
