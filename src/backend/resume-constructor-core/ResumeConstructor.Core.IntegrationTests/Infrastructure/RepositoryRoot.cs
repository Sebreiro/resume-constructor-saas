using System;
using System.IO;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The repository root as the integration tests see it: the first folder above the test output that holds
/// <c>global.json</c>. A test reads a committed file of another part of the repository through it, such as the
/// copy of the published contract in the web app.
/// </summary>
internal static class RepositoryRoot
{
    /// <summary>Gets the absolute path of the repository root.</summary>
    internal static string FullPath { get; } = Find();

    /// <summary>Turns a path relative to the repository root into an absolute path.</summary>
    /// <param name="relativePath">The path of a file or a folder, relative to the repository root.</param>
    /// <returns>The absolute path.</returns>
    internal static string PathOf(string relativePath)
    {
        return Path.GetFullPath(path: relativePath, basePath: FullPath);
    }

    private static string Find()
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
}
