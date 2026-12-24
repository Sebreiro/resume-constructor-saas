using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Documentation;

/// <summary>Proofs that every decision record follows the one template of the repository.</summary>
public sealed partial class DecisionRecordTests
{
    /// <summary>
    /// Every file in a <c>decisions</c> folder is named <c>NNNN-short-name.md</c>, has one <c>Status:</c> line that
    /// starts with Proposed, Accepted, Superseded or Deprecated, and has the Context, Decision and Consequences
    /// sections, none of them empty.
    /// </summary>
    [Fact]
    public void DecisionRecords_Everywhere_FollowTheTemplate()
    {
        IReadOnlyList<string> records = DecisionRecords();

        records.ShouldNotBeEmpty();
        foreach (string file in records)
        {
            string name = RepositoryFiles.Relative(path: file);
            var document = new MarkdownDocument(filePath: file);
            FileName().IsMatch(input: Path.GetFileName(path: file)).ShouldBeTrue(customMessage: name);
            string[] statusLines = [.. document.Text.Split(separator: '\n').Where(predicate: IsStatusLine)];
            statusLines.Length.ShouldBe(expected: 1, customMessage: name);
            Status().IsMatch(input: statusLines[0]).ShouldBeTrue(customMessage: $"{name}: {statusLines[0]}");
            foreach (string heading in _sections)
            {
                document.Section(heading: heading).ShouldNotBeNullOrWhiteSpace(
                        customMessage: $"{name}: ## {heading}");
            }
        }
    }

    /// <summary>The number of a decision record is used once in its folder.</summary>
    [Fact]
    public void DecisionRecords_InOneFolder_HaveUniqueNumbers()
    {
        DecisionRecords()
                .GroupBy(keySelector: FolderAndNumber, comparer: StringComparer.Ordinal)
                .Where(predicate: group => group.Count() > 1)
                .Select(selector: group => RepositoryFiles.Relative(path: group.First()))
                .ShouldBeEmpty();
    }

    private static readonly string[] _sections = ["Context", "Decision", "Consequences"];

    private static bool IsStatusLine(string line)
    {
        return line.StartsWith(value: "Status: ", comparisonType: StringComparison.Ordinal);
    }

    private static string FolderAndNumber(string file)
    {
        return Path.GetDirectoryName(path: file) + "/" + Path.GetFileName(path: file)[..4];
    }

    private static IReadOnlyList<string> DecisionRecords()
    {
        return
        [
            .. RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: "*.md")
                    .Where(predicate: file => string.Equals(
                            a: Path.GetFileName(path: Path.GetDirectoryName(path: file)),
                            b: "decisions",
                            comparisonType: StringComparison.Ordinal)),
        ];
    }

    [GeneratedRegex("^[0-9]{4}-[a-z0-9]+(-[a-z0-9]+)*\\.md$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex FileName();

    [GeneratedRegex("^Status: (Proposed|Accepted|Superseded|Deprecated)\\b", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex Status();
}
