using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Documentation;

/// <summary>
/// Proofs of the documentation index tree: the root <c>AGENTS.md</c> is the entry point, each <c>CLAUDE.md</c> only
/// imports the <c>AGENTS.md</c> beside it, and every document is reached from the entry point by links.
/// </summary>
public sealed class AgentIndexTests
{
    /// <summary>
    /// Every <c>CLAUDE.md</c> is the single line <c>@AGENTS.md</c> and has an <c>AGENTS.md</c> beside it.
    /// </summary>
    [Fact]
    public void ClaudeFiles_Everywhere_OnlyImportTheAgentsFileBesideThem()
    {
        IReadOnlyList<string> claudeFiles = RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: "CLAUDE.md");

        claudeFiles.ShouldNotBeEmpty();
        foreach (string file in claudeFiles)
        {
            File.ReadAllText(path: file).Trim().ShouldBe(
                    expected: "@AGENTS.md",
                    customMessage: RepositoryFiles.Relative(path: file));
            RepositoryFiles.Exists(path: Sibling(file: file, name: "AGENTS.md")).ShouldBeTrue(
                    customMessage: RepositoryFiles.Relative(path: file));
        }
    }

    /// <summary>
    /// Every <c>AGENTS.md</c> has a <c>CLAUDE.md</c> beside it and uses plain links, never an <c>@</c> import,
    /// neither on a line of its own nor inside a sentence.
    /// </summary>
    [Fact]
    public void AgentsFiles_Everywhere_HaveClaudeFileAndNoImports()
    {
        IReadOnlyList<string> agentsFiles = RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: "AGENTS.md");

        agentsFiles.ShouldNotBeEmpty();
        foreach (string file in agentsFiles)
        {
            RepositoryFiles.Exists(path: Sibling(file: file, name: "CLAUDE.md")).ShouldBeTrue(
                    customMessage: RepositoryFiles.Relative(path: file));
            new MarkdownDocument(filePath: file).Imports()
                    .ShouldBeEmpty(customMessage: RepositoryFiles.Relative(path: file));
        }
    }

    /// <summary>
    /// Every document is reached from the root <c>AGENTS.md</c> by following links, so no document is left out of
    /// the index tree. The <c>CLAUDE.md</c> import files, the analyzer release tables and the files GitHub reads
    /// from <c>.github</c> are not documents of the tree.
    /// </summary>
    [Fact]
    public void Documents_Everywhere_AreReachedFromTheRootAgentsFile()
    {
        HashSet<string> reached = Reach(entryPoint: Path.Combine(path1: RepositoryFiles.Root, path2: "AGENTS.md"));

        RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: "*.md")
                .Where(predicate: file => !IsOutsideTheTree(file: file) && !reached.Contains(item: file))
                .Select(selector: RepositoryFiles.Relative)
                .ShouldBeEmpty();
    }

    private static readonly string[] _outsideTheTree =
    [
        "CLAUDE.md",
        "AnalyzerReleases.Shipped.md",
        "AnalyzerReleases.Unshipped.md",
    ];

    private static HashSet<string> Reach(string entryPoint)
    {
        var reached = new HashSet<string>(comparer: StringComparer.Ordinal) { entryPoint };
        var pending = new Queue<string>();
        pending.Enqueue(item: entryPoint);
        while (pending.Count > 0)
        {
            var document = new MarkdownDocument(filePath: pending.Dequeue());
            foreach (string target in document.LinkedPaths().Where(predicate: IsDocument))
            {
                if (reached.Add(item: target))
                {
                    pending.Enqueue(item: target);
                }
            }
        }

        return reached;
    }

    private static bool IsDocument(string path)
    {
        return path.EndsWith(value: ".md", comparisonType: StringComparison.Ordinal)
                && RepositoryFiles.Exists(path: path);
    }

    private static bool IsOutsideTheTree(string file)
    {
        return _outsideTheTree.Contains(value: Path.GetFileName(path: file), comparer: StringComparer.Ordinal)
                || RepositoryFiles.Relative(path: file).StartsWith(
                        value: ".github/",
                        comparisonType: StringComparison.Ordinal);
    }

    private static string Sibling(string file, string name)
    {
        string directory = Path.GetDirectoryName(path: file)
                ?? throw new InvalidOperationException(message: $"The file {file} has no folder.");
        return Path.Combine(path1: directory, path2: name);
    }
}
