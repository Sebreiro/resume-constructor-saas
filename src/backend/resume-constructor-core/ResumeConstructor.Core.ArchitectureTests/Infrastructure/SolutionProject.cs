using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ResumeConstructor.Core.ArchitectureTests.Infrastructure;

/// <summary>One project of the backend solution: its name, its folder and the projects it references.</summary>
internal sealed class SolutionProject
{
    /// <summary>Gets the project name, which is also the name of its folder and of its project file.</summary>
    internal string Name { get; }

    /// <summary>Gets the absolute path of the project file.</summary>
    internal string ProjectFile { get; }

    /// <summary>Gets the absolute path of the project folder.</summary>
    internal string Directory { get; }

    /// <summary>Gets the absolute path of the project's own document, <c>docs/README.md</c>.</summary>
    internal string DocsPath { get; }

    /// <summary>Gets a value indicating whether the project is a test project.</summary>
    internal bool IsTestProject { get; }

    /// <summary>
    /// Gets the names of the projects the project file references. The analyzer edge that the shared build files
    /// add to every project is not part of this list.
    /// </summary>
    internal IReadOnlyList<string> References { get; }

    /// <summary>Reads the projects the solution file lists.</summary>
    /// <returns>The projects of the solution, in the order of the solution file.</returns>
    internal static IReadOnlyList<SolutionProject> ReadAll()
    {
        string solutionPath = Path.Combine(path1: RepositoryFiles.SolutionDirectory, path2: SolutionFileName);
        return
        [
            .. XDocument.Load(uri: solutionPath)
                    .Descendants(name: "Project")
                    .Select(selector: element => element.Attribute(name: "Path")?.Value)
                    .OfType<string>()
                    .Select(selector: path => new SolutionProject(
                            projectFile: Path.GetFullPath(path: path, basePath: RepositoryFiles.SolutionDirectory))),
        ];
    }

    private const string SolutionFileName = "ResumeConstructor.Core.slnx";

    private SolutionProject(string projectFile)
    {
        ProjectFile = projectFile;
        Name = Path.GetFileNameWithoutExtension(path: projectFile);
        Directory = Path.GetDirectoryName(path: projectFile)
                ?? throw new InvalidOperationException(message: $"The project file {projectFile} has no folder.");
        DocsPath = Path.Combine(path1: Directory, path2: "docs", path3: "README.md");
        IsTestProject = Name.EndsWith(value: "Tests", comparisonType: StringComparison.Ordinal);
        References =
        [
            .. XDocument.Load(uri: projectFile)
                    .Descendants(name: "ProjectReference")
                    .Select(selector: element => element.Attribute(name: "Include")?.Value)
                    .OfType<string>()
                    .SelectMany(selector: include => include.Split(
                            separator: ';',
                            options: StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Select(selector: include => include.Replace(oldChar: '\\', newChar: '/'))
                    .Select(selector: include => Path.GetFileNameWithoutExtension(path: include)),
        ];
    }
}
