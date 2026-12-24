using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ResumeConstructor.Core.ArchitectureTests.Infrastructure;

/// <summary>
/// The files of the repository as the tests see them. Folders that hold tool state or build output are left out:
/// every folder whose name starts with a dot, other than <c>.github</c>, and the build and package folders.
/// </summary>
internal static class RepositoryFiles
{
    /// <summary>Gets the absolute path of the repository root, the folder that holds <c>global.json</c>.</summary>
    internal static string Root { get; } = FindRoot();

    /// <summary>Gets the absolute path of the backend solution folder.</summary>
    internal static string SolutionDirectory { get; } = Path.Combine(
            path1: Root,
            path2: "src",
            path3: "backend",
            path4: "resume-constructor-core");

    /// <summary>Finds the files below a folder whose name matches a pattern, in ordinal order.</summary>
    /// <param name="directory">The absolute path of the folder to search.</param>
    /// <param name="pattern">The file name pattern, such as <c>*.md</c>.</param>
    /// <returns>The absolute paths of the files found.</returns>
    internal static IReadOnlyList<string> Find(string directory, string pattern)
    {
        List<string> found = [];
        var pending = new Stack<string>();
        pending.Push(item: directory);
        while (pending.Count > 0)
        {
            string current = pending.Pop();
            found.AddRange(collection: Directory.EnumerateFiles(path: current, searchPattern: pattern));
            foreach (string child in Directory.EnumerateDirectories(path: current))
            {
                if (!IsSkipped(folderName: Path.GetFileName(path: child)))
                {
                    pending.Push(item: child);
                }
            }
        }

        found.Sort(comparer: StringComparer.Ordinal);
        return found;
    }

    /// <summary>Tells whether a path exists inside the repository with exactly this spelling and casing.</summary>
    /// <param name="path">The absolute path of a file or a folder.</param>
    /// <returns><see langword="true"/> when every segment of the path exists as written.</returns>
    internal static bool Exists(string path)
    {
        string relative = Path.GetRelativePath(relativeTo: Root, path: path);
        if (string.Equals(a: relative, b: ".", comparisonType: StringComparison.Ordinal))
        {
            return true;
        }

        if (relative.StartsWith(value: "..", comparisonType: StringComparison.Ordinal)
                || Path.IsPathRooted(path: relative))
        {
            return false;
        }

        string current = Root;
        foreach (string segment in relative.Split(
                separator: _separators,
                options: StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Directory.Exists(path: current) || !HasEntry(directory: current, name: segment))
            {
                return false;
            }

            current = Path.Combine(path1: current, path2: segment);
        }

        return true;
    }

    /// <summary>Turns an absolute path into a path relative to the repository root, with forward slashes.</summary>
    /// <param name="path">The absolute path of a file or a folder.</param>
    /// <returns>The path relative to the repository root.</returns>
    internal static string Relative(string path)
    {
        return Path.GetRelativePath(relativeTo: Root, path: path).Replace(oldChar: '\\', newChar: '/');
    }

    private static readonly char[] _separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private static readonly string[] _skippedFolders =
    [
        "bin",
        "obj",
        "node_modules",
        "dist",
        "coverage",
        "artifacts",
        "TestResults",
        "test-results",
        "playwright-report",
        "blob-report",
    ];

    private static string FindRoot()
    {
        var current = new DirectoryInfo(path: AppContext.BaseDirectory);
        while (current is not null
                && !File.Exists(path: Path.Combine(path1: current.FullName, path2: "global.json")))
        {
            current = current.Parent;
        }

        return current?.FullName
                ?? throw new InvalidOperationException(message: "No folder above the test output holds global.json.");
    }

    private static bool IsSkipped(string folderName)
    {
        bool toolFolder = folderName.StartsWith(value: '.')
                && !string.Equals(a: folderName, b: ".github", comparisonType: StringComparison.Ordinal);
        return toolFolder || _skippedFolders.Contains(value: folderName, comparer: StringComparer.Ordinal);
    }

    private static bool HasEntry(string directory, string name)
    {
        return Directory.EnumerateFileSystemEntries(path: directory)
                .Select(selector: entry => Path.GetFileName(path: entry))
                .Contains(value: name, comparer: StringComparer.Ordinal);
    }
}
