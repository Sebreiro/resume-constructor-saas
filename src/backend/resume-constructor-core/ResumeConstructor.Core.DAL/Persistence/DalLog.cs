using System;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>The data access layer's own log messages, source-generated with fixed event ids.</summary>
internal static partial class DalLog
{
    /// <summary>The event id of the error line that names a database file that cannot be made or opened.</summary>
    internal const int DatabaseUnavailableEventId = 2000;

    /// <summary>The event id of the line that tells of a save of a library that another save beat.</summary>
    internal const int LibrarySaveBeatenEventId = 2001;

    /// <summary>The event id of the error line of a database that fails when it is asked whether it is ready.</summary>
    internal const int DatabaseUnreadableEventId = 2002;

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

    /// <summary>
    /// Logs that a save of a library was not stored and is made again, because another save came in between. The line
    /// names neither the account nor an item, and it holds no exception.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="attempt">The number of the try that was beaten.</param>
    [LoggerMessage(
            EventId = LibrarySaveBeatenEventId,
            Level = LogLevel.Information,
            Message = "The try {Attempt} to save a library was beaten and is made again")]
    internal static partial void LibrarySaveBeaten(ILogger logger, int attempt);

    /// <summary>
    /// Logs why the database is not ready. The one who asked gets only the answer that it is not, so this line is the
    /// one place that holds the error.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure that the database engine reported.</param>
    [LoggerMessage(
            EventId = DatabaseUnreadableEventId,
            Level = LogLevel.Error,
            Message = "The database failed when it was asked whether it is ready")]
    internal static partial void DatabaseUnreadable(ILogger logger, Exception exception);
}
