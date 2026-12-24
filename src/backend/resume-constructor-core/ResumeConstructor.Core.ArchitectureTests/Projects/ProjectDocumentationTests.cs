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
/// Proofs that every project of the backend solution states its responsibility and its allowed dependencies in its
/// own document, and that the project files stay inside what the documents allow.
/// </summary>
public sealed partial class ProjectDocumentationTests
{
    /// <summary>Every project file below the solution folder is listed in the solution file.</summary>
    [Fact]
    public void ProjectFiles_OnDisk_AreListedInTheSolution()
    {
        IEnumerable<string> listed = SolutionProject.ReadAll().Select(selector: project => project.Name);

        RepositoryFiles.Find(directory: RepositoryFiles.SolutionDirectory, pattern: "*.csproj")
                .Select(selector: file => Path.GetFileNameWithoutExtension(path: file))
                .Except(second: listed, comparer: StringComparer.Ordinal)
                .ShouldBeEmpty();
    }

    /// <summary>
    /// Every project has <c>docs/README.md</c> with the Responsibility, Allowed dependencies and Rules sections.
    /// </summary>
    [Fact]
    public void Projects_InTheSolution_HaveDocsWithTheRequiredSections()
    {
        List<string> missing = [];
        foreach (SolutionProject project in SolutionProject.ReadAll())
        {
            if (!RepositoryFiles.Exists(path: project.DocsPath))
            {
                missing.Add(item: $"{project.Name}: docs/README.md");
                continue;
            }

            var document = new MarkdownDocument(filePath: project.DocsPath);
            missing.AddRange(collection: _sections
                    .Where(predicate: heading => document.Section(heading: heading) is null)
                    .Select(selector: heading => $"{project.Name}: ## {heading}"));
        }

        missing.ShouldBeEmpty();
    }

    /// <summary>
    /// A project references only the projects that the list items of the Allowed dependencies section of its own
    /// document name, so a new dependency between layers is always a visible change to a document. A project
    /// named in a sentence of that section, such as one the project must never reference, is not allowed by it.
    /// </summary>
    [Fact]
    public void ProjectReferences_InTheSolution_AreAllowedByTheProjectDocs()
    {
        List<string> notAllowed = [];
        foreach (SolutionProject project in SolutionProject.ReadAll())
        {
            HashSet<string> allowed = AllowedDependencies(project: project);
            notAllowed.AddRange(collection: project.References
                    .Where(predicate: reference => !allowed.Contains(item: reference))
                    .Select(selector: reference => $"{project.Name} -> {reference}"));
        }

        notAllowed.ShouldBeEmpty();
    }

    /// <summary>
    /// Only a test project and the composition root reference an implementation project; every other project
    /// depends on abstractions, on the domain or on a reusable package.
    /// </summary>
    [Fact]
    public void ProductionProjects_OtherThanTheHost_ReferenceNoImplementationProject()
    {
        SolutionProject.ReadAll()
                .Where(predicate: project => !project.IsTestProject && !IsHost(name: project.Name))
                .SelectMany(
                        collectionSelector: project => project.References.Where(predicate: IsImplementation),
                        resultSelector: (project, reference) => $"{project.Name} -> {reference}")
                .ShouldBeEmpty();
    }

    /// <summary>
    /// A project file references another project only as a project reference, which the tests above read: no
    /// project file references an assembly by its file.
    /// </summary>
    [Fact]
    public void ProjectFiles_InTheSolution_HaveNoAssemblyReference()
    {
        SolutionProject.ReadAll()
                .Where(predicate: project => XDocument.Load(uri: project.ProjectFile)
                        .Descendants(name: "Reference")
                        .Any())
                .Select(selector: project => project.Name)
                .ShouldBeEmpty();
    }

    /// <summary>
    /// The shared build files add one project reference to the projects, the analyzer edge, so no other
    /// reference reaches a project without being written in its project file.
    /// </summary>
    [Fact]
    public void SharedBuildFiles_OfTheSolution_ReferenceOnlyTheAnalyzerProject()
    {
        string[] references =
        [
            .. _sharedBuildFiles
                    .Select(selector: file => Path.Combine(path1: RepositoryFiles.SolutionDirectory, path2: file))
                    .SelectMany(selector: file => XDocument.Load(uri: file).Descendants(name: "ProjectReference"))
                    .Select(selector: element => element.Attribute(name: "Include")?.Value ?? string.Empty),
        ];

        references.ShouldBe(expected: [AnalyzerReference]);
    }

    private const string ProductPrefix = "ResumeConstructor.Core.";
    private const string AnalyzerReference =
            "$(MSBuildThisFileDirectory)packages/Sebreiro.CodeRules.Analyzers/Sebreiro.CodeRules.Analyzers.csproj";
    private const string HostName = ProductPrefix + "CompositionRoot";

    private static readonly string[] _sections = ["Responsibility", "Allowed dependencies", "Rules"];

    private static readonly string[] _sharedBuildFiles = ["Directory.Build.props", "Directory.Build.targets"];

    private static HashSet<string> AllowedDependencies(SolutionProject project)
    {
        string? section = RepositoryFiles.Exists(path: project.DocsPath)
                ? new MarkdownDocument(filePath: project.DocsPath).Section(heading: "Allowed dependencies")
                : null;
        IEnumerable<string> listItems = (section ?? string.Empty)
                .Split(separator: '\n')
                .Where(predicate: line => line.StartsWith(value: "- ", comparisonType: StringComparison.Ordinal));
        return new HashSet<string>(
                collection: listItems.SelectMany(
                        selector: line => DottedName().Matches(input: line).Select(selector: match => match.Value)),
                comparer: StringComparer.Ordinal);
    }

    private static bool IsHost(string name)
    {
        return string.Equals(a: name, b: HostName, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsImplementation(string name)
    {
        return name.StartsWith(value: ProductPrefix, comparisonType: StringComparison.Ordinal)
                && !name.EndsWith(value: ".Abstractions", comparisonType: StringComparison.Ordinal)
                && !name.EndsWith(value: ".Domain", comparisonType: StringComparison.Ordinal);
    }

    [GeneratedRegex("[A-Za-z][A-Za-z0-9]*(\\.[A-Za-z][A-Za-z0-9]*)+", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex DottedName();
}
