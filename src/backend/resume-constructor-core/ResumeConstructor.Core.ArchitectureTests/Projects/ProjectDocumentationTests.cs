using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
            if (!File.Exists(path: project.DocsPath))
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
    /// A project references only the projects that the Allowed dependencies section of its own document names, so
    /// a new dependency between layers is always a visible change to a document.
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

    private const string ProductPrefix = "ResumeConstructor.Core.";
    private const string HostName = ProductPrefix + "CompositionRoot";

    private static readonly string[] _sections = ["Responsibility", "Allowed dependencies", "Rules"];

    private static HashSet<string> AllowedDependencies(SolutionProject project)
    {
        string? section = File.Exists(path: project.DocsPath)
                ? new MarkdownDocument(filePath: project.DocsPath).Section(heading: "Allowed dependencies")
                : null;
        return new HashSet<string>(
                collection: DottedName().Matches(input: section ?? string.Empty).Select(selector: match => match.Value),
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
