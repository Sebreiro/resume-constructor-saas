using System;
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The one place in production code that names the database engine. A change of the engine changes this class
/// and the migrations, and nothing else.
/// </summary>
internal static class DatabaseProvider
{
    /// <summary>
    /// Points the context options at the database file. The connection string is built from the path by the
    /// engine's own builder, so no character of the path is read as a connection setting. EF Core writes a line at
    /// <c>Error</c> for every save and every command that fails, before the code around it can decide: a save that
    /// another one beat is made again and is then stored. Those two lines are written at <c>Debug</c> here. An error
    /// that stays is thrown on, and the one who catches it at the end writes it.
    /// </summary>
    /// <param name="builder">The options builder of the context.</param>
    /// <param name="file">The database file to open.</param>
    internal static void Configure(DbContextOptionsBuilder builder, DatabaseFile file)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = file.FullPath };
        builder.UseSqlite(connectionString: connection.ConnectionString);
        builder.ConfigureWarnings(warningsConfigurationBuilderAction: warnings => warnings.Log(
                (CoreEventId.SaveChangesFailed, LogLevel.Debug),
                (RelationalEventId.CommandError, LogLevel.Debug)));
    }

    /// <summary>
    /// Tells whether the database refused a save because a row with the same key, or with the same value in a unique
    /// index, is stored already.
    /// </summary>
    /// <param name="error">The error of the save.</param>
    /// <returns>True when the key or the value is taken.</returns>
    internal static bool IsKeyTaken(DbUpdateException error)
    {
        return error.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: PrimaryKeyConstraint or UniqueConstraint,
        };
    }

    /// <summary>
    /// Tells whether the database refused a save because a row names another one that is not stored, or not any more.
    /// </summary>
    /// <param name="error">The error of the save.</param>
    /// <returns>True when a foreign key points at nothing.</returns>
    internal static bool IsNamedRowMissing(DbUpdateException error)
    {
        return error.InnerException is SqliteException { SqliteExtendedErrorCode: ForeignKeyConstraint };
    }

    /// <summary>
    /// Names why the database did not store a save, for a log line: the extended result code of the engine, or the type
    /// of the error when the engine gave none. The name holds nothing of the rows.
    /// </summary>
    /// <param name="error">The error of the save.</param>
    /// <returns>The name.</returns>
    internal static string CauseOf(DbUpdateException error)
    {
        Exception cause = error.InnerException ?? error;
        return cause is SqliteException engine
                ? string.Create(
                        provider: CultureInfo.InvariantCulture,
                        handler: $"{nameof(SqliteException)} {engine.SqliteExtendedErrorCode}")
                : cause.GetType().Name;
    }

    /// <summary>The extended result code SQLITE_CONSTRAINT_FOREIGNKEY of the engine.</summary>
    private const int ForeignKeyConstraint = 787;

    /// <summary>The extended result code SQLITE_CONSTRAINT_PRIMARYKEY of the engine.</summary>
    private const int PrimaryKeyConstraint = 1555;

    /// <summary>The extended result code SQLITE_CONSTRAINT_UNIQUE of the engine.</summary>
    private const int UniqueConstraint = 2067;
}
