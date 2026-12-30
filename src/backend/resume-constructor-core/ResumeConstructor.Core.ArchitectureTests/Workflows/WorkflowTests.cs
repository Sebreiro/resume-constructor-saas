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
/// Proofs of the CI workflow rules: every job is bounded and read-only, every action is pinned to a commit, no
/// job uses a container, and the frontend workflows run the app's own package scripts with the pinned toolchain
/// when a file they depend on changes. The tests read the text of the files, not parsed YAML, so one test keeps
/// the files in the plain style the others can read. A line that is only a comment counts for nothing.
/// </summary>
public sealed partial class WorkflowTests
{
    /// <summary>
    /// Every workflow grants only read access to the repository contents and no write access to anything, and
    /// every job that runs steps has a timeout of its own, not only a timeout on a step, and runs on the pinned
    /// runner image.
    /// </summary>
    [Fact]
    public void Workflows_EveryJob_HasTimeoutReadOnlyPermissionsAndPinnedRunner()
    {
        List<string> problems = [];
        foreach (string file in WorkflowFiles())
        {
            string name = RepositoryFiles.Relative(path: file);
            string[] lines = Lines(file: file);
            if (!Active(file: file).Contains(value: ReadOnlyPermissions, comparisonType: StringComparison.Ordinal))
            {
                problems.Add(item: $"{name}: no top-level read-only permissions");
            }

            if (lines.Any(predicate: line => WriteGrant().IsMatch(input: line)))
            {
                problems.Add(item: $"{name}: a write permission");
            }

            string[] runners = JobKeys(file: file, key: "runs-on");
            if (!runners.All(predicate: IsPinnedRunner)
                    || runners.Length != lines.Count(predicate: line => HasKey(line: line, key: "runs-on")))
            {
                problems.Add(item: $"{name}: a runner other than {PinnedRunner}, or a runner that is not a job key");
            }

            if (runners.Length != JobKeys(file: file, key: "timeout-minutes").Length)
            {
                problems.Add(item: $"{name}: a job without a timeout of its own");
            }
        }

        problems.ShouldBeEmpty();
    }

    /// <summary>
    /// The workflow and action files are written in the plain style these tests read: the extension is
    /// <c>.yml</c>, no key is quoted and no mapping is written in braces on one line.
    /// </summary>
    [Fact]
    public void WorkflowFiles_Everywhere_UseThePlainStyleTheTestsRead()
    {
        List<string> unread = [];
        foreach (string file in RepositoryFiles.Find(directory: GitHubDirectory, pattern: "*.yml"))
        {
            unread.AddRange(collection: Lines(file: file)
                    .Where(predicate: line => UnreadStyle().IsMatch(input: line))
                    .Select(selector: line => $"{RepositoryFiles.Relative(path: file)}: {line}"));
        }

        WorkflowFiles().ShouldNotBeEmpty();
        RepositoryFiles.Find(directory: GitHubDirectory, pattern: "*.yaml").ShouldBeEmpty();
        unread.ShouldBeEmpty();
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
            string text = Active(file: Path.Combine(path1: WorkflowDirectory, path2: workflow));
            text.ShouldContain(expected: "uses: ./.github/actions/setup-frontend", customMessage: workflow);
            text.ShouldContain(expected: "working-directory: src/frontend/user-app", customMessage: workflow);
            text.ShouldContain(expected: script, customMessage: workflow);
        }

        string entry = Active(file: Path.Combine(path1: WorkflowDirectory, path2: "frontend.yml"));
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
        string text = Active(file: file);

        text.ShouldContain(expected: "package_json_file: src/frontend/user-app/package.json");
        text.ShouldContain(expected: "node-version-file: src/frontend/user-app/.node-version");
        text.ShouldContain(expected: "run: pnpm install --frozen-lockfile");
        Lines(file: file)
                .Where(predicate: line => HasKey(line: line, key: "node-version") || HasKey(line: line, key: "version"))
                .ShouldBeEmpty();
    }

    /// <summary>
    /// The frontend entry workflow runs on a push to <c>main</c> and on pull requests, both limited to the same
    /// paths: the app, the frontend workflows, the actions they use, these workflow tests, which the frontend
    /// rule matrix cites, and what the e2e tests start the real backend from: the backend solution folder,
    /// <c>global.json</c> and the .NET setup action. Like the backend entry workflow, it cancels the older run of
    /// a pull request.
    /// </summary>
    [Fact]
    public void FrontendWorkflow_Entry_HasTriggersPathFilterAndConcurrency()
    {
        string frontend = Active(file: Path.Combine(path1: WorkflowDirectory, path2: "frontend.yml"));
        string backend = Active(file: Path.Combine(path1: WorkflowDirectory, path2: "backend.yml"));
        string paths = string.Concat(values: _frontendPaths.Select(selector: path => $"      - {path}\n"));
        string triggers = "on:\n  push:\n    branches:\n      - main\n    paths:\n" + paths
                + "  pull_request:\n    paths:\n" + paths + "\n";

        frontend.ShouldContain(expected: triggers, caseSensitivity: Case.Sensitive);
        frontend.ShouldContain(expected: ConcurrencyBlock, caseSensitivity: Case.Sensitive);
        backend.ShouldContain(expected: ConcurrencyBlock, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// The e2e workflow sets up .NET with the repository's own action before the step that runs the browser
    /// tests, because those tests start the real backend.
    /// </summary>
    [Fact]
    public void FrontendE2eWorkflow_Job_SetsUpDotnetBeforeTheTests()
    {
        string[] steps =
        [
            .. Lines(file: Path.Combine(path1: WorkflowDirectory, path2: E2eWorkflow))
                    .Select(selector: line => line.TrimStart(trimChars: _listMarker)),
        ];

        int setup = Array.IndexOf(array: steps, value: SetupDotnet);
        int tests = Array.IndexOf(array: steps, value: E2eScript);

        setup.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: $"{E2eWorkflow} has no step '{SetupDotnet}'");
        tests.ShouldBeGreaterThan(expected: setup, customMessage: $"{E2eWorkflow}: '{E2eScript}' is not after it");
    }

    /// <summary>
    /// No workflow and no local action uses a container: no file has a <c>services</c> key or a <c>container</c>
    /// key, and no line outside a comment names Docker, so no step runs a Docker command, a Docker action or a
    /// Dockerfile. No CI job needs Docker, a container or a database server.
    /// </summary>
    [Fact]
    public void Workflows_Everywhere_UseNoContainer()
    {
        List<string> containers = [];
        foreach (string file in RepositoryFiles.Find(directory: GitHubDirectory, pattern: "*.yml"))
        {
            containers.AddRange(collection: Lines(file: file)
                    .Where(predicate: UsesContainer)
                    .Select(selector: line => $"{RepositoryFiles.Relative(path: file)}: {line}"));
        }

        containers.ShouldBeEmpty();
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
    private const string JobIndent = "    ";
    private const string ReadOnlyPermissions = "\npermissions:\n  contents: read\n";
    private const string PermissionScopes =
            "permissions|actions|attestations|checks|contents|deployments|discussions|id-token|issues|models"
                    + "|packages|pages|pull-requests|security-events|statuses";
    private const string WriteGrantPattern = "^[\"']?(" + PermissionScopes + ")[\"']?\\s*:.*\\bwrite";
    private const string UnreadStylePattern = "^(-\\s*)?[\"'][^\"']+[\"']\\s*:|^-\\s*\\{|^(-\\s*)?[A-Za-z_-]+:\\s*\\{";
    private const string ConcurrencyBlock =
            "concurrency:\n"
                    + "  group: ci-${{ github.workflow }}-${{ github.event.pull_request.number || github.sha }}\n"
                    + "  cancel-in-progress: ${{ github.event_name == 'pull_request' }}\n";
    private const string PinnedActionPattern =
            "^[A-Za-z0-9_.-]+/[A-Za-z0-9_./-]+@[0-9a-f]{40}( # v[0-9]+(\\.[0-9]+)*)?$";
    private const string E2eWorkflow = "frontend-e2e.yml";
    private const string E2eScript = "run: pnpm run test:e2e --project=\"$BROWSER\"";
    private const string SetupDotnet = "uses: ./.github/actions/setup-dotnet";
    private const string DockerName = "docker";

    private static readonly char[] _listMarker = ['-', ' '];

    private static readonly string[] _engines = ["chromium", "firefox", "webkit"];

    private static readonly string[] _containerKeys = ["services", "container"];

    private static readonly string[] _frontendPaths =
    [
        "src/frontend/user-app/**",
        ".github/workflows/frontend.yml",
        ".github/workflows/frontend-*.yml",
        ".github/actions/setup-frontend/**",
        ".github/actions/upload-results/**",
        "src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Workflows/**",
        "src/backend/resume-constructor-core/**",
        "global.json",
        ".github/actions/setup-dotnet/**",
    ];

    private static readonly (string Workflow, string Script)[] _frontendScripts =
    [
        ("frontend-static.yml", "run: pnpm run check:static"),
        ("frontend-component.yml", "run: pnpm run test:component"),
        (E2eWorkflow, E2eScript),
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

    private static string[] ActiveLines(string file)
    {
        return
        [
            .. Read(file: file)
                    .Split(separator: '\n')
                    .Where(predicate: line => !line.TrimStart().StartsWith(value: '#')),
        ];
    }

    private static string Active(string file)
    {
        return string.Join(separator: '\n', value: ActiveLines(file: file));
    }

    private static string[] Lines(string file)
    {
        return [.. ActiveLines(file: file).Select(selector: line => line.Trim())];
    }

    private static string[] JobKeys(string file, string key)
    {
        return
        [
            .. ActiveLines(file: file)
                    .Where(predicate: line => line.StartsWith(
                            value: JobIndent + key + ":",
                            comparisonType: StringComparison.Ordinal))
                    .Select(selector: line => line.Trim()),
        ];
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

    private static bool UsesContainer(string line)
    {
        string entry = line.TrimStart(trimChars: _listMarker);

        return _containerKeys.Any(predicate: key => HasKey(line: entry, key: key))
                || line.Contains(value: DockerName, comparisonType: StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(PinnedActionPattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex PinnedAction();

    [GeneratedRegex(WriteGrantPattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex WriteGrant();

    [GeneratedRegex(UnreadStylePattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex UnreadStyle();
}
