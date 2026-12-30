using System;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>The data access layer's own log messages, source-generated with fixed event ids.</summary>
internal static partial class DalLog
{
    /// <summary>The event id of the error line that names a database file that cannot be made or opened.</summary>
    internal const int DatabaseUnavailableEventId = 2000;

    /// <summary>
    /// Logs that the database file cannot be made or opened, with its full path. The path goes to the log only,
    /// for the operator; no HTTP response holds it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure that the file system or the database engine reported.</param>
    /// <param name="path">The full path of the database file.</param>
    [LoggerMessage(
            EventId = DatabaseUnavailableEventId,
            Level = LogLevel.Error,
            Message = "The database file {Path} cannot be made or opened")]
    internal static partial void DatabaseUnavailable(ILogger logger, Exception exception, string path);
}
