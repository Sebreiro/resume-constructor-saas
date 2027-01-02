using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Brings the database file up to date when the host starts, before the first request: it makes the folder of
/// the file when it is missing and applies every committed migration that the file does not hold yet. The
/// migrations are the only thing that makes or changes the schema. A start that cannot migrate fails: when the
/// file cannot be made or opened, one error line names its full path, and the failure is passed on, so the host
/// does not start. A database that a later build changed is left as it is, also when it lacks a migration of this one:
/// one error line names the unknown migration, and the host starts, so it can answer that it is not ready.
/// </summary>
internal sealed class DatabaseMigrator : IHostedService
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseMigrator"/> class.</summary>
    /// <param name="contexts">The factory that makes a short-lived context.</param>
    /// <param name="file">The database file to make and migrate.</param>
    /// <param name="logger">The logger that gets the error line of a file that cannot be used.</param>
    public DatabaseMigrator(
            IDbContextFactory<ResumeDbContext> contexts,
            DatabaseFile file,
            ILogger<DatabaseMigrator> logger)
    {
        _contexts = contexts;
        _file = file;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(path: Path.GetDirectoryName(path: _file.FullPath) ?? _file.FullPath);
            await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                    cancellationToken: cancellationToken);
            if (UnknownMigration.FindNewest(
                    context: context,
                    applied: await context.Database.GetAppliedMigrationsAsync(cancellationToken: cancellationToken))
                    is string unknown)
            {
                DalLog.MigrationUnknown(logger: _logger, migration: unknown);
                return;
            }

            await context.Database.MigrateAsync(cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException)
        {
            DalLog.DatabaseUnavailable(logger: _logger, exception: exception, path: _file.FullPath);
            throw;
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private readonly IDbContextFactory<ResumeDbContext> _contexts;
    private readonly DatabaseFile _file;
    private readonly ILogger<DatabaseMigrator> _logger;
}
