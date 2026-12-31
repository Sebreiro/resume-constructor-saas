using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Projects;

/// <summary>
/// Proofs that the database stays behind the data access layer: only the DAL project references an EF Core
/// package, and only the provider class of DAL and the test host factory name the namespace of the database
/// engine's driver.
/// </summary>
public sealed partial class PackageReferenceTests
{
    /// <summary>
    /// The project file of DAL is the only file that holds a package reference whose name contains
    /// <c>EntityFrameworkCore</c>. That covers EF Core itself and every package built on it, whatever its name
    /// starts with, such as the Identity stores and the key store of Data Protection. The files read are the
    /// project files of the product projects and the shared build files (<c>Directory.*.props</c> and
    /// <c>Directory.*.targets</c>), which add package references to every project. A test project is not a
    /// product project.
    /// </summary>
    [Fact]
    public void PackageReferences_InProductProjects_NameEfCoreOnlyInDal()
    {
        IEnumerable<string> projectFiles = SolutionProject.ReadAll()
                .Where(predicate: project => !project.IsTestProject)
                .Select(selector: project => project.ProjectFile);

        projectFiles.Concat(second: _sharedBuildFilePatterns.SelectMany(selector: SharedBuildFiles))
                .Where(predicate: ReferencesNameThatContainsEfCore)
                .Select(selector: InSolution)
                .ShouldBe(expected: [DalProjectFile]);
    }

    /// <summary>
    /// No source file of the solution names the namespace <c>Microsoft.Data.Sqlite</c> outside a comment, in a
    /// using directive or in a qualified name, except the provider class of DAL and the shared test host
    /// factory. A change of the database engine therefore changes one production class.
    /// </summary>
    [Fact]
    public void SqliteNamespace_InTheSolution_IsUsedOnlyByTheProviderClassAndTheTestFactory()
    {
        RepositoryFiles.Find(directory: RepositoryFiles.SolutionDirectory, pattern: "*.cs")
                .Where(predicate: file => File.ReadLines(path: file).Any(predicate: NamesTheSqliteNamespace))
                .Select(selector: InSolution)
                .Except(second: _sqliteFiles, comparer: StringComparer.Ordinal)
                .ShouldBeEmpty();
    }

    private const string EfCoreContainedName = "EntityFrameworkCore";
    private const string DalProjectFile = "ResumeConstructor.Core.DAL/ResumeConstructor.Core.DAL.csproj";

    private static readonly string[] _sharedBuildFilePatterns = ["Directory.*.props", "Directory.*.targets"];

    private static readonly string[] _referenceElements = ["PackageReference", "GlobalPackageReference"];

    private static readonly string[] _referenceAttributes = ["Include", "Update"];

    private static readonly string[] _sqliteFiles =
    [
        "ResumeConstructor.Core.DAL/Persistence/DatabaseProvider.cs",
        "ResumeConstructor.Core.IntegrationTests/Infrastructure/ResumeApiFactory.cs",
    ];

    private static string InSolution(string file)
    {
        return Path.GetRelativePath(relativeTo: RepositoryFiles.SolutionDirectory, path: file)
                .Replace(oldChar: '\\', newChar: '/');
    }

    private static IReadOnlyList<string> SharedBuildFiles(string pattern)
    {
        return RepositoryFiles.Find(directory: RepositoryFiles.SolutionDirectory, pattern: pattern);
    }

    private static bool ReferencesNameThatContainsEfCore(string file)
    {
        return XDocument.Load(uri: file)
                .Descendants()
                .Where(predicate: element => _referenceElements.Contains(
                        value: element.Name.LocalName,
                        comparer: StringComparer.Ordinal))
                .SelectMany(selector: PackageNames)
                .Any(predicate: name => name.Contains(
                        value: EfCoreContainedName,
                        comparisonType: StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> PackageNames(XElement reference)
    {
        return _referenceAttributes
                .Select(selector: attribute => reference.Attribute(name: attribute)?.Value)
                .OfType<string>()
                .SelectMany(selector: names => names.Split(
                        separator: ';',
                        options: StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static bool NamesTheSqliteNamespace(string line)
    {
        string text = line.TrimStart();
        return !text.StartsWith(value: "//", comparisonType: StringComparison.Ordinal)
                && !text.StartsWith(value: "/*", comparisonType: StringComparison.Ordinal)
                && !text.StartsWith(value: '*')
                && SqliteNamespace().IsMatch(input: text);
    }

    [GeneratedRegex("\\bMicrosoft\\.Data\\.Sqlite\\b", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex SqliteNamespace();
}
