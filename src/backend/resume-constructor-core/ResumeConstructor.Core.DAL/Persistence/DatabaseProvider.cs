using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The one place in production code that names the database engine. A change of the engine changes this class
/// and the migrations, and nothing else.
/// </summary>
internal static class DatabaseProvider
{
    /// <summary>
    /// Points the context options at the database file. The connection string is built from the path by the
    /// engine's own builder, so no character of the path is read as a connection setting.
    /// </summary>
    /// <param name="builder">The options builder of the context.</param>
    /// <param name="file">The database file to open.</param>
    internal static void Configure(DbContextOptionsBuilder builder, DatabaseFile file)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = file.FullPath };
        builder.UseSqlite(connectionString: connection.ConnectionString);
    }
}
