using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Workflows;

/// <summary>
/// Proofs of the CI workflow rules: every job is bounded and read-only, every action is pinned to a commit, and
/// the frontend workflows run the app's own package scripts with the pinned toolchain when a file they depend on
/// changes.
/// </summary>
public sealed partial class WorkflowTests
{
    /// <summary>
    /// Every workflow grants only read access to the repository contents, and every job that runs steps has a
    /// timeout and runs on the pinned runner image.
    /// </summary>
    [Fact]
    public void Workflows_EveryJob_HasTimeoutReadOnlyPermissionsAndPinnedRunner()
    {
        List<string> problems = [];
        foreach (string file in WorkflowFiles())
        {
            string name = RepositoryFiles.Relative(path: file);
            string text = Read(file: file);
            string[] lines = Lines(file: file);
            if (!text.Contains(value: "\npermissions:\n  contents: read\n", comparisonType: StringComparison.Ordinal))
            {
                problems.Add(item: $"{name}: no top-level read-only permissions");
            }

            if (lines.Any(predicate: line => line.EndsWith(value: ": write", comparisonType: StringComparison.Ordinal)))
            {
                problems.Add(item: $"{name}: a write permission");
            }

            string[] runners = [.. lines.Where(predicate: line => HasKey(line: line, key: "runs-on"))];
            if (!runners.All(predicate: IsPinnedRunner))
            {
                problems.Add(item: $"{name}: a runner other than {PinnedRunner}");
            }

            if (runners.Length != lines.Count(predicate: line => HasKey(line: line, key: "timeout-minutes")))
            {
                problems.Add(item: $"{name}: a job without a timeout");
            }
        }

        problems.ShouldBeEmpty();
    }

    /// <summary>
    /// Every action that is not a local action of this repository is pinned to a full commit hash, in every
    /// workflow and every local action.
    /// </summary>
    [Fact]
    public void Actions_InEveryWorkflow_ArePinnedToACommit()
    {
        List<string> unpinned = [];
        foreach (string file in RepositoryFiles.Find(directory: GitHubDirectory, pattern: "*.yml"))
        {
            unpinned.AddRange(collection: Lines(file: file)
                    .Where(predicate: line => HasKey(line: line.TrimStart(trimChars: _listMarker), key: "uses"))
                    .Select(selector: line => line.Split(separator: "uses:")[1].Trim())
                    .Where(predicate: action => !IsLocal(action: action) && !PinnedAction().IsMatch(input: action))
                    .Select(selector: action => $"{RepositoryFiles.Relative(path: file)}: {action}"));
        }

        unpinned.ShouldBeEmpty();
    }

    /// <summary>
    /// The frontend workflows run the app's own package scripts after the shared toolchain setup, and the e2e
    /// tests run on Chromium, Firefox and WebKit with fail-fast off.
    /// </summary>
    [Fact]
    public void FrontendWorkflows_Jobs_RunThePackageScriptsOnThreeEngines()
    {
        foreach ((string workflow, string script) in _frontendScripts)
        {
            string text = Read(file: Path.Combine(path1: WorkflowDirectory, path2: workflow));
            text.ShouldContain(expected: "uses: ./.github/actions/setup-frontend", customMessage: workflow);
            text.ShouldContain(expected: "working-directory: src/frontend/user-app", customMessage: workflow);
            text.ShouldContain(expected: script, customMessage: workflow);
        }

        string entry = Read(file: Path.Combine(path1: WorkflowDirectory, path2: "frontend.yml"));
        entry.ShouldContain(expected: "fail-fast: false");
        foreach (string engine in _engines)
        {
            entry.ShouldContain(expected: $"          - {engine}\n");
        }
    }

    /// <summary>
    /// The frontend toolchain setup reads pnpm from <c>packageManager</c> and Node from <c>.node-version</c>,
    /// never from a version written in the action, and installs the packages with the lockfile frozen.
    /// </summary>
    [Fact]
    public void FrontendSetup_Action_UsesThePinsAndTheFrozenLockfile()
    {
        string file = Path.Combine(
                path1: GitHubDirectory,
                path2: "actions",
                path3: "setup-frontend",
                path4: "action.yml");
        string text = Read(file: file);

        text.ShouldContain(expected: "package_json_file: src/frontend/user-app/package.json");
        text.ShouldContain(expected: "node-version-file: src/frontend/user-app/.node-version");
        text.ShouldContain(expected: "run: pnpm install --frozen-lockfile");
        Lines(file: file)
                .Where(predicate: line => HasKey(line: line, key: "node-version") || HasKey(line: line, key: "version"))
                .ShouldBeEmpty();
    }

    /// <summary>
    /// The frontend entry workflow runs on a push to <c>main</c> and on pull requests, both limited to the same
    /// paths: the app, the frontend workflows, the actions they use and these workflow tests, which the frontend
    /// rule matrix cites. Like the backend entry workflow, it cancels the older run of a pull request.
    /// </summary>
    [Fact]
    public void FrontendWorkflow_Entry_HasTriggersPathFilterAndConcurrency()
    {
        string frontend = Read(file: Path.Combine(path1: WorkflowDirectory, path2: "frontend.yml"));
        string backend = Read(file: Path.Combine(path1: WorkflowDirectory, path2: "backend.yml"));
        string paths = string.Concat(values: _frontendPaths.Select(selector: path => $"      - {path}\n"));
        string triggers = "on:\n  push:\n    branches:\n      - main\n    paths:\n" + paths
                + "  pull_request:\n    paths:\n" + paths + "\n";

        frontend.ShouldContain(expected: triggers, caseSensitivity: Case.Sensitive);
        frontend.ShouldContain(expected: ConcurrencyBlock, caseSensitivity: Case.Sensitive);
        backend.ShouldContain(expected: ConcurrencyBlock, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// The Node version that the node-setup tool installs for agent sessions equals the frontend's pin in
    /// <c>.node-version</c>, so the frontend's toolchain check passes on the repository's own Node.
    /// </summary>
    [Fact]
    public void NodePin_InNodeSetup_EqualsTheFrontendPin()
    {
        string setupPath = Path.Combine(
                path1: RepositoryFiles.Root,
                path2: "tools",
                path3: "node-setup",
                path4: "node.json");
        string frontendPath = Path.Combine(
                path1: RepositoryFiles.Root,
                path2: "src",
                path3: "frontend",
                path4: "user-app");
        using var setup = JsonDocument.Parse(json: Read(file: setupPath));

        string? setupVersion = setup.RootElement.GetProperty(propertyName: "version").GetString();

        setupVersion.ShouldBe(expected: Read(file: Path.Combine(path1: frontendPath, path2: ".node-version")).Trim());
    }

    private const string PinnedRunner = "runs-on: ubuntu-24.04";
    private const string ConcurrencyBlock =
            "concurrency:\n"
                    + "  group: ci-${{ github.workflow }}-${{ github.event.pull_request.number || github.sha }}\n"
                    + "  cancel-in-progress: ${{ github.event_name == 'pull_request' }}\n";
    private const string PinnedActionPattern =
            "^[A-Za-z0-9_.-]+/[A-Za-z0-9_./-]+@[0-9a-f]{40}( # v[0-9]+(\\.[0-9]+)*)?$";

    private static readonly char[] _listMarker = ['-', ' '];

    private static readonly string[] _engines = ["chromium", "firefox", "webkit"];

    private static readonly string[] _frontendPaths =
    [
        "src/frontend/user-app/**",
        ".github/workflows/frontend.yml",
        ".github/workflows/frontend-*.yml",
        ".github/actions/setup-frontend/**",
        ".github/actions/upload-results/**",
        "src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/**",
    ];

    private static readonly (string Workflow, string Script)[] _frontendScripts =
    [
        ("frontend-static.yml", "run: pnpm run check:static"),
        ("frontend-component.yml", "run: pnpm run test:component"),
        ("frontend-e2e.yml", "run: pnpm run test:e2e --project=\"$BROWSER\""),
    ];

    private static string GitHubDirectory { get; } = Path.Combine(path1: RepositoryFiles.Root, path2: ".github");

    private static string WorkflowDirectory { get; } = Path.Combine(path1: GitHubDirectory, path2: "workflows");

    private static IReadOnlyList<string> WorkflowFiles()
    {
        return RepositoryFiles.Find(directory: WorkflowDirectory, pattern: "*.yml");
    }

    private static string Read(string file)
    {
        return File.ReadAllText(path: file).ReplaceLineEndings(replacementText: "\n");
    }

    private static string[] Lines(string file)
    {
        return [.. Read(file: file).Split(separator: '\n').Select(selector: line => line.Trim())];
    }

    private static bool IsPinnedRunner(string line)
    {
        return string.Equals(a: line, b: PinnedRunner, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsLocal(string action)
    {
        return action.StartsWith(value: "./", comparisonType: StringComparison.Ordinal);
    }

    private static bool HasKey(string line, string key)
    {
        return line.StartsWith(value: key + ":", comparisonType: StringComparison.Ordinal);
    }

    [GeneratedRegex(PinnedActionPattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex PinnedAction();
}
