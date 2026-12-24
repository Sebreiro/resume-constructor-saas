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
    /// underscores, the first starting with a capital letter and the others with a capital letter or a digit. The
    /// check reads the source text: a test attribute that is not followed by a method declaration it can read is
    /// reported too, so a declaration written in an unusual form fails instead of being skipped.
    /// </summary>
    [Fact]
    public void TestMethods_InEveryTestProject_AreNamedMethodStateExpected()
    {
        List<string> wrong = [];
        int found = 0;
        foreach (string file in TestSourceFiles())
        {
            string[] names = [.. TestMethodNames(file: file)];
            found += names.Length;
            wrong.AddRange(collection: names
                    .Where(predicate: name => !ThreeParts().IsMatch(input: name))
                    .Select(selector: name => $"{RepositoryFiles.Relative(path: file)}: {name}"));
        }

        found.ShouldBeGreaterThan(expected: 0);
        wrong.ShouldBeEmpty();
    }

    private const string Modifiers =
            "((public|internal|private|protected|static|async|override|virtual|new|sealed)\\s+)*";
    private const string DeclarationPattern =
            "\\G\\[[^\\]\\n]*\\](\\s*\\[[^\\n]*\\])*\\s*" + Modifiers
                    + "\\S+\\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\\s*(<[^>(]*>)?\\s*\\(";

    private static IEnumerable<string> TestSourceFiles()
    {
        return SolutionProject.ReadAll()
                .Where(predicate: project => project.IsTestProject)
                .SelectMany(selector: project => RepositoryFiles.Find(directory: project.Directory, pattern: "*.cs"));
    }

    private static IEnumerable<string> TestMethodNames(string file)
    {
        string text = File.ReadAllText(path: file);
        foreach (Match attribute in TestAttribute().Matches(input: text))
        {
            Match declaration = TestDeclaration().Match(input: text, startat: attribute.Index);
            int line = text[..attribute.Index].Count(predicate: character => character == '\n') + 1;
            yield return declaration.Success
                    ? declaration.Groups[groupname: "name"].Value
                    : $"line {line}: no readable method declaration after the test attribute";
        }
    }

    [GeneratedRegex("\\[(Xunit\\.)?[A-Za-z]*(Fact|Theory)\\b", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex TestAttribute();

    [GeneratedRegex(DeclarationPattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex TestDeclaration();

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*(_[A-Z0-9][A-Za-z0-9]*){2}$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex ThreeParts();
}
