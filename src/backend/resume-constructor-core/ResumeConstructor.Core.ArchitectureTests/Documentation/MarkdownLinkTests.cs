using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Documentation;

/// <summary>Proofs that the documents of the repository link only to files that exist.</summary>
public sealed class MarkdownLinkTests
{
    /// <summary>
    /// Every relative link of every document points to a file or a folder that exists in the repository with the
    /// same spelling and casing, so a link that works on Windows also works on Linux.
    /// </summary>
    [Fact]
    public void RelativeLinks_InEveryDocument_PointToExistingFiles()
    {
        List<string> broken = [];
        foreach (string file in RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: "*.md"))
        {
            var document = new MarkdownDocument(filePath: file);
            broken.AddRange(collection: document.LinkedPaths()
                    .Where(predicate: target => !RepositoryFiles.Exists(path: target))
                    .Select(selector: target => Describe(file: file, target: target)));
        }

        broken.ShouldBeEmpty();
    }

    private static string Describe(string file, string target)
    {
        return $"{RepositoryFiles.Relative(path: file)} -> {RepositoryFiles.Relative(path: target)}";
    }
}
