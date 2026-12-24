using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Sources;

/// <summary>Proofs that the test methods of every test project follow the one naming pattern.</summary>
public sealed partial class TestNameTests
{
    /// <summary>
    /// Every method marked as a fact or a theory is named <c>Method_State_Expected</c>: three parts joined by
    /// underscores, the first starting with a capital letter and the others with a capital letter or a digit.
    /// </summary>
    [Fact]
    public void TestMethods_InEveryTestProject_AreNamedMethodStateExpected()
    {
        List<string> wrong = [];
        foreach (string file in TestSourceFiles())
        {
            wrong.AddRange(collection: TestMethodNames(file: file)
                    .Where(predicate: name => !ThreeParts().IsMatch(input: name))
                    .Select(selector: name => $"{RepositoryFiles.Relative(path: file)}: {name}"));
        }

        wrong.ShouldBeEmpty();
    }

    private static IEnumerable<string> TestSourceFiles()
    {
        return SolutionProject.ReadAll()
                .Where(predicate: project => project.IsTestProject)
                .SelectMany(selector: project => RepositoryFiles.Find(directory: project.Directory, pattern: "*.cs"));
    }

    private static IEnumerable<string> TestMethodNames(string file)
    {
        bool marked = false;
        foreach (string line in File.ReadLines(path: file).Select(selector: line => line.Trim()))
        {
            if (line.StartsWith(value: "[Fact", comparisonType: StringComparison.Ordinal)
                    || line.StartsWith(value: "[Theory", comparisonType: StringComparison.Ordinal))
            {
                marked = true;
                continue;
            }

            Match declaration = MethodDeclaration().Match(input: line);
            if (marked && declaration.Success)
            {
                marked = false;
                yield return declaration.Groups[groupname: "name"].Value;
            }
        }
    }

    [GeneratedRegex("^public .*?(?<name>[A-Za-z0-9_]+)(<[^>]*>)?\\(", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex MethodDeclaration();

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*(_[A-Z0-9][A-Za-z0-9]*){2}$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex ThreeParts();
}
