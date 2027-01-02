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

    /// <summary>The event id of the error line of a database that is not ready because it cannot be opened.</summary>
    internal const int DatabaseUnopenedEventId = 2003;

    /// <summary>The event id of the error line of a database that is not ready because it lacks a migration.</summary>
    internal const int MigrationMissingEventId = 2004;

    /// <summary>The event id of the line that tells of a try to change an account that was not stored.</summary>
    internal const int AccountWriteBeatenEventId = 2005;

    /// <summary>The event id of the error line of a database that holds a migration this build does not know.</summary>
    internal const int MigrationUnknownEventId = 2006;

    /// <summary>The event id of the line that tells of a save of a resume that another save beat.</summary>
    internal const int ResumeSaveBeatenEventId = 2007;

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

    /// <summary>
    /// Logs that the database is not ready because it cannot be opened, also when its file is missing. The database
    /// library answers that question without an error, so the line has none.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    [LoggerMessage(
            EventId = DatabaseUnopenedEventId,
            Level = LogLevel.Error,
            Message = "The database cannot be opened, so it is not ready")]
    internal static partial void DatabaseUnopened(ILogger logger);

    /// <summary>Logs that the database is not ready because a committed migration is not applied.</summary>
    /// <param name="logger">The logger to write to.</param>
    [LoggerMessage(
            EventId = MigrationMissingEventId,
            Level = LogLevel.Error,
            Message = "The database lacks a migration, so it is not ready")]
    internal static partial void MigrationMissing(ILogger logger);

    /// <summary>
    /// Logs that a try to change an account was not stored, because another request came in between or because the
    /// database refused it. The line names no account and no value, and it holds no exception.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="attempt">The number of the try.</param>
    /// <param name="cause">The kind of the error: a code of Identity or what the provider names.</param>
    [LoggerMessage(
            EventId = AccountWriteBeatenEventId,
            Level = LogLevel.Information,
            Message = "The try {Attempt} to change an account was not stored: {Cause}")]
    internal static partial void AccountWriteBeaten(ILogger logger, int attempt, string cause);

    /// <summary>
    /// Logs that the database is not ready because a later build changed it. The name of the migration says which one,
    /// and it holds nothing of a user.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="migration">The newest migration in the database that this build does not know.</param>
    [LoggerMessage(
            EventId = MigrationUnknownEventId,
            Level = LogLevel.Error,
            Message = "The database holds the migration {Migration}, which this build does not know, "
                    + "so it is not ready")]
    internal static partial void MigrationUnknown(ILogger logger, string migration);

    /// <summary>
    /// Logs that a save of a resume was not stored and is made again, because another save came in between. The line
    /// names neither the account nor the resume, and it holds no exception.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="attempt">The number of the try that was beaten.</param>
    [LoggerMessage(
            EventId = ResumeSaveBeatenEventId,
            Level = LogLevel.Information,
            Message = "The try {Attempt} to save a resume was beaten and is made again")]
    internal static partial void ResumeSaveBeaten(ILogger logger, int attempt);
}
