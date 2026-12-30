using System.IO;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>The database file of the service, as the full path that every part of the layer uses.</summary>
internal sealed class DatabaseFile
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseFile"/> class.</summary>
    /// <param name="fullPath">The path of the database file.</param>
    internal DatabaseFile(string fullPath)
    {
        FullPath = fullPath;
    }

    /// <summary>Gets the path of the database file.</summary>
    internal string FullPath { get; }

    /// <summary>
    /// Makes the database file from the configured path. A relative path is combined with the content root, and
    /// the result is always a full path, so the file does not depend on the folder the process was started in.
    /// </summary>
    /// <param name="configuredPath">The path as the configuration holds it, relative or full.</param>
    /// <param name="contentRootPath">The full path of the content root of the host.</param>
    /// <returns>The database file with its full path.</returns>
    internal static DatabaseFile Resolve(string configuredPath, string contentRootPath)
    {
        return new DatabaseFile(fullPath: Path.GetFullPath(path: configuredPath, basePath: contentRootPath));
    }
}
