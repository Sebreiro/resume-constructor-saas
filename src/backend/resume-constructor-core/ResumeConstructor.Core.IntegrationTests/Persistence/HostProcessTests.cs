using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs on the real process of the host, which the in-process host cannot give: the exit code. The host is
/// started as a child process in the Production environment, from the copy that the build puts beside the tests,
/// and its settings go into the environment of the child only. The child always gets the settings that have a
/// default in the Development environment only, except the database path, which each test gives or leaves out:
/// the public address, the mail adapter, the sender, a catcher folder inside a temp folder of the run, and a
/// client id and a client secret of the identity provider, which open nothing. So each run ends for the reason
/// its test names and for no other.
/// </summary>
public sealed class HostProcessTests
{
    /// <summary>
    /// The built host, started with a database path that lies under a file, ends by itself with an exit code
    /// that is not zero. Its output holds exactly one log line of the data access layer: at error level, with the
    /// event id 2000 and the full path of the file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Run_DatabasePathCannotBeMade_ExitsNonZeroAfterOneDalErrorLine()
    {
        using var folder = new TempFolder();
        string blocker = Path.Combine(path1: folder.FullPath, path2: "not-a-folder");
        await File.WriteAllTextAsync(
                path: blocker,
                contents: "a file where the database folder should be",
                cancellationToken: TestContext.Current.CancellationToken);
        string databasePath = Path.Combine(path1: blocker, path2: "resume-constructor.db");

        HostRun run = await RunHostAsync(databasePath: databasePath);

        run.ExitCode.ShouldNotBe(expected: 0, customMessage: run.Output);
        JsonElement line = DalLines(output: run.Output).ShouldHaveSingleItem(customMessage: run.Output);
        line.GetProperty(propertyName: "EventId").GetInt32().ShouldBe(expected: DatabaseUnavailableEventId);
        line.GetProperty(propertyName: "LogLevel").GetString().ShouldBe(expected: "Error");
        line.GetProperty(propertyName: "State").GetProperty(propertyName: "Path").GetString()
                .ShouldBe(expected: databasePath);
    }

    /// <summary>
    /// The built host, started in the Production environment with no database path, ends by itself with an exit
    /// code that is not zero, and its output names the setting. The default path is a setting of the Development
    /// environment only, so no other environment gets a database file at a place nobody chose. The data access
    /// layer never runs, so it writes no log line.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Run_ProductionWithoutDatabasePath_ExitsNonZeroNamingTheSetting()
    {
        HostRun run = await RunHostAsync(databasePath: null);

        run.ExitCode.ShouldNotBe(expected: 0, customMessage: run.Output);
        run.Output.ShouldContain(expected: "Database:Path", customMessage: run.Output);
        DalLines(output: run.Output).ShouldBeEmpty(customMessage: run.Output);
    }

    private const string HostName = "ResumeConstructor.Core.CompositionRoot";
    private const string DalNamespace = "ResumeConstructor.Core.DAL.";
    private const string DatabasePathVariable = "Database__Path";
    private const int DatabaseUnavailableEventId = 2000;

    private const string PublicAddressVariable = "App__PublicAddress";
    private const string MailAdapterVariable = "Mail__Adapter";
    private const string SenderNameVariable = "Mail__SenderName";
    private const string SenderAddressVariable = "Mail__SenderAddress";
    private const string MailFolderVariable = "MailCatcher__Folder";
    private const string GoogleClientIdVariable = "Google__ClientId";
    private const string GoogleClientSecretVariable = "Google__ClientSecret";

    private const int ExitBoundSeconds = 60;

    private static async Task<HostRun> RunHostAsync(string? databasePath)
    {
        using var mail = new TempFolder();
        ProcessStartInfo startInfo = HostStartInfo();
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = Environments.Production;
        startInfo.Environment.Remove(key: DatabasePathVariable);
        if (databasePath is not null)
        {
            startInfo.Environment[DatabasePathVariable] = databasePath;
        }

        AddLocalOnlySettings(startInfo: startInfo, mailFolder: Path.Combine(path1: mail.FullPath, path2: "mail"));
        startInfo.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        startInfo.Environment["Logging__Console__FormatterName"] = "json";
        using var process = new Process { StartInfo = startInfo };
        process.Start().ShouldBeTrue();
        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        Task<string> standardError = process.StandardError.ReadToEndAsync(
                cancellationToken: TestContext.Current.CancellationToken);

        bool exitedByItself = await WaitForExitAsync(process: process);

        string output = await standardOutput + await standardError;
        exitedByItself.ShouldBeTrue(customMessage: $"The host did not end by itself. {output}");
        return new HostRun(exitCode: process.ExitCode, output: output);
    }

    private static void AddLocalOnlySettings(ProcessStartInfo startInfo, string mailFolder)
    {
        startInfo.Environment[PublicAddressVariable] = "https://app.test";
        startInfo.Environment[MailAdapterVariable] = "LocalCatcher";
        startInfo.Environment[SenderNameVariable] = "Resume Constructor";
        startInfo.Environment[SenderAddressVariable] = "no-reply@app.test";
        startInfo.Environment[MailFolderVariable] = mailFolder;
        startInfo.Environment[GoogleClientIdVariable] = "test-client-id";
        startInfo.Environment[GoogleClientSecretVariable] = "test-client-secret";
    }

    private static ProcessStartInfo HostStartInfo()
    {
        string folder = AppContext.BaseDirectory;
        string runtimeConfig = Path.Combine(path1: folder, path2: $"{HostName}.runtimeconfig.json");
        File.Exists(path: runtimeConfig).ShouldBeTrue(
                customMessage: $"The build did not copy the host beside the tests: {runtimeConfig} is missing.");
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add(item: Path.Combine(path1: folder, path2: $"{HostName}.dll"));
        return startInfo;
    }

    private static async Task<bool> WaitForExitAsync(Process process)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(
                token: TestContext.Current.CancellationToken);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: ExitBoundSeconds));
        try
        {
            await process.WaitForExitAsync(cancellationToken: bound.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(cancellationToken: CancellationToken.None);
            return false;
        }
    }

    private static List<JsonElement> DalLines(string output)
    {
        return
        [
            .. output
                    .Split(separator: '\n', options: StringSplitOptions.TrimEntries)
                    .Select(selector: LogLine)
                    .OfType<JsonElement>()
                    .Where(predicate: IsDalLine),
        ];
    }

    private static bool IsDalLine(JsonElement line)
    {
        return line.TryGetProperty(propertyName: "Category", value: out JsonElement category)
                && category.GetString() is string name
                && name.StartsWith(value: DalNamespace, comparisonType: StringComparison.Ordinal);
    }

    private static JsonElement? LogLine(string text)
    {
        if (!text.StartsWith(value: '{'))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json: text);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class HostRun
    {
        internal HostRun(int exitCode, string output)
        {
            ExitCode = exitCode;
            Output = output;
        }

        internal int ExitCode { get; }

        internal string Output { get; }
    }

    private sealed class TempFolder : IDisposable
    {
        public void Dispose()
        {
            Directory.Delete(path: FullPath, recursive: true);
        }

        internal TempFolder()
        {
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-process-").FullName;
        }

        internal string FullPath { get; }
    }
}
