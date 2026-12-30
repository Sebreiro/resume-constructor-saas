using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Sources;

/// <summary>
/// Proofs of the source rules that no analyzer checks: no hand-written file escapes the code rules by looking
/// generated or by switching a warning off, the one folder of generated code holds only what EF Core scaffolds,
/// feature folders are named in PascalCase, and the tests host the application through one factory.
/// </summary>
public sealed partial class SourceFileTests
{
    /// <summary>
    /// No source file of the solution outside the migrations folder of the DAL project has a generated-code file
    /// name or a generated-code header. The code rules skip generated code, and <c>partial</c> is allowed on a
    /// type that has a generated part, so a hand-written file that looked generated would escape both.
    /// </summary>
    [Fact]
    public void SourceFiles_OutsideTheMigrationsFolder_AreNotMarkedAsGenerated()
    {
        HandWrittenFiles()
                .Where(predicate: file => HasGeneratedName(file: file) || HasGeneratedHeader(file: file))
                .Select(selector: RepositoryFiles.Relative)
                .ShouldBeEmpty();
    }

    /// <summary>
    /// The <c>.editorconfig</c> files of the repository name <c>generated_code</c> exactly once: the solution's
    /// file marks the <c>*.cs</c> files of the migrations folder of the DAL project as generated. No other
    /// section and no other file marks code as generated or as hand-written.
    /// </summary>
    [Fact]
    public void EditorConfigFiles_InTheRepository_MarkOnlyTheMigrationsFolderAsGenerated()
    {
        string file = $"{RepositoryFiles.Relative(path: RepositoryFiles.SolutionDirectory)}/.editorconfig";

        RepositoryFiles.Find(directory: RepositoryFiles.Root, pattern: ".editorconfig")
                .SelectMany(selector: GeneratedCodeMentions)
                .ShouldBe(expected: [$"{file}: [{MigrationsFolder}*.cs] generated_code = true"]);
    }

    /// <summary>
    /// No source file of the solution outside the migrations folder of the DAL project switches a warning off
    /// with a pragma. An exemption is an attribute with a justification or a scoped section of
    /// <c>.editorconfig</c>.
    /// </summary>
    [Fact]
    public void SourceFiles_OutsideTheMigrationsFolder_DoNotDisableWarningsWithPragma()
    {
        HandWrittenFiles()
                .Where(predicate: file => File.ReadLines(path: file).Any(predicate: IsPragmaDisable))
                .Select(selector: RepositoryFiles.Relative)
                .ShouldBeEmpty();
    }

    /// <summary>
    /// The migrations folder of the DAL project, the one place where generated code is allowed, holds only the
    /// three kinds of file that EF Core scaffolds: a migration, its designer file and the one model snapshot. Any
    /// other file there, in a folder below it too, would escape the code rules.
    /// </summary>
    [Fact]
    public void MigrationsFolder_InTheDalProject_HoldsOnlyScaffoldedFiles()
    {
        IReadOnlyList<string> names = MigrationsFolderFileNames();

        names.Where(predicate: name => !IsScaffoldedName(name: name)).ShouldBeEmpty();
        names.Count(predicate: name => ModelSnapshot().IsMatch(input: name)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// Every folder below a project folder that holds source files is named in PascalCase. The compiler checks
    /// that a namespace follows its folder, but compares the two without regard to case.
    /// </summary>
    [Fact]
    public void SourceFolders_InEveryProject_AreNamedInPascalCase()
    {
        List<string> wrong = [];
        foreach (SolutionProject project in SolutionProject.ReadAll())
        {
            wrong.AddRange(collection: RepositoryFiles.Find(directory: project.Directory, pattern: "*.cs")
                    .Select(selector: file => Path.GetDirectoryName(path: file) ?? project.Directory)
                    .Distinct(comparer: StringComparer.Ordinal)
                    .Where(predicate: folder => !IsPascalCasePath(projectFolder: project.Directory, folder: folder))
                    .Select(selector: RepositoryFiles.Relative));
        }

        wrong.ShouldBeEmpty();
    }

    /// <summary>
    /// The only class of the solution that derives from the test host factory of ASP.NET Core is the shared
    /// factory of the integration tests, so every test host is built the same way.
    /// </summary>
    [Fact]
    public void TestHostFactories_InTheSolution_AreOnlyTheSharedFactory()
    {
        SourceFiles()
                .Where(predicate: file => FactorySubclass().IsMatch(input: File.ReadAllText(path: file)))
                .Select(selector: file => Path.GetFileName(path: file))
                .ShouldBe(expected: ["ResumeApiFactory.cs"]);
    }

    private const string MigrationsFolder = "ResumeConstructor.Core.DAL/Migrations/";

    private static readonly string[] _generatedSuffixes = [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs"];

    private static readonly string[] _generatedMarks = ["<auto-generated", "<autogenerated"];

    private static readonly char[] _separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private static IReadOnlyList<string> SourceFiles()
    {
        return RepositoryFiles.Find(directory: RepositoryFiles.SolutionDirectory, pattern: "*.cs");
    }

    private static IEnumerable<string> HandWrittenFiles()
    {
        return SourceFiles().Where(predicate: file => !IsInMigrationsFolder(file: file));
    }

    private static bool IsInMigrationsFolder(string file)
    {
        string path = Path.GetRelativePath(relativeTo: RepositoryFiles.SolutionDirectory, path: file)
                .Replace(oldChar: '\\', newChar: '/');
        return path.StartsWith(value: MigrationsFolder, comparisonType: StringComparison.Ordinal)
                && !path[MigrationsFolder.Length..].Contains(value: '/');
    }

    private static IReadOnlyList<string> MigrationsFolderFileNames()
    {
        string folder = Path.Combine(path1: RepositoryFiles.SolutionDirectory, path2: MigrationsFolder);
        return
        [
            .. Directory.EnumerateFiles(path: folder, searchPattern: "*", searchOption: SearchOption.AllDirectories)
                    .Select(selector: file => Path.GetRelativePath(relativeTo: folder, path: file)
                            .Replace(oldChar: '\\', newChar: '/'))
                    .Order(comparer: StringComparer.Ordinal),
        ];
    }

    private static bool IsScaffoldedName(string name)
    {
        return ScaffoldedMigration().IsMatch(input: name) || ModelSnapshot().IsMatch(input: name);
    }

    private static IEnumerable<string> GeneratedCodeMentions(string file)
    {
        string section = "[]";
        foreach (string line in File.ReadLines(path: file).Select(selector: line => line.Trim()))
        {
            if (line.StartsWith(value: '[') && line.EndsWith(value: ']'))
            {
                section = line;
            }

            if (line.Contains(value: "generated_code", comparisonType: StringComparison.OrdinalIgnoreCase))
            {
                yield return $"{RepositoryFiles.Relative(path: file)}: {section} {line}";
            }
        }
    }

    private static bool HasGeneratedName(string file)
    {
        string name = Path.GetFileName(path: file);
        return name.StartsWith(value: "TemporaryGeneratedFile_", comparisonType: StringComparison.OrdinalIgnoreCase)
                || _generatedSuffixes.Any(predicate: suffix => name.EndsWith(
                        value: suffix,
                        comparisonType: StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasGeneratedHeader(string file)
    {
        return File.ReadLines(path: file)
                .Select(selector: line => line.Trim())
                .TakeWhile(predicate: IsBlankOrComment)
                .Any(predicate: line => _generatedMarks.Any(predicate: mark => line.Contains(
                        value: mark,
                        comparisonType: StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsBlankOrComment(string line)
    {
        return line.Length == 0
                || line.StartsWith(value: "//", comparisonType: StringComparison.Ordinal)
                || line.StartsWith(value: "/*", comparisonType: StringComparison.Ordinal)
                || line.StartsWith(value: '*');
    }

    private static bool IsPragmaDisable(string line)
    {
        return line.TrimStart().StartsWith(value: "#pragma warning disable", comparisonType: StringComparison.Ordinal);
    }

    private static bool IsPascalCasePath(string projectFolder, string folder)
    {
        return Path.GetRelativePath(relativeTo: projectFolder, path: folder)
                .Split(separator: _separators, options: StringSplitOptions.RemoveEmptyEntries)
                .All(predicate: segment => IsCurrentFolder(segment: segment) || PascalCase().IsMatch(input: segment));
    }

    private static bool IsCurrentFolder(string segment)
    {
        return string.Equals(a: segment, b: ".", comparisonType: StringComparison.Ordinal);
    }

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex PascalCase();

    [GeneratedRegex(":\\s*WebApplicationFactory<", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex FactorySubclass();

    [GeneratedRegex("^[0-9]{14}_[A-Za-z0-9_]+(\\.Designer)?\\.cs$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex ScaffoldedMigration();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*ModelSnapshot\\.cs$", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex ModelSnapshot();
}
