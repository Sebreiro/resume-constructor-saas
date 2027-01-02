using System;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Reads whether the database file opens and holds every committed migration and no other. A migration that this build
/// does not know comes from a later build, whose rows this one may be unable to read. Each call makes a short-lived
/// context, and neither question makes a missing file. The one exception is a file that is deleted between the
/// two questions: the second one then makes an empty file, and the answer is still that the database is not ready.
/// Every answer that the database is not ready has its reason in one log line: the error of the database, a file that
/// cannot be opened, a missing migration, or the name of an unknown one.
/// </summary>
internal sealed class DatabaseStatusReader : IDatabaseStatusReader
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseStatusReader"/> class.</summary>
    /// <param name="contexts">The factory that makes a short-lived context.</param>
    /// <param name="logger">The logger for the reason why the database is not ready.</param>
    public DatabaseStatusReader(IDbContextFactory<ResumeDbContext> contexts, ILogger<DatabaseStatusReader> logger)
    {
        _contexts = contexts;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                    cancellationToken: cancellationToken);
            if (!await context.Database.CanConnectAsync(cancellationToken: cancellationToken))
            {
                DalLog.DatabaseUnopened(logger: _logger);
                return false;
            }

            string[] applied =
            [
                .. await context.Database.GetAppliedMigrationsAsync(cancellationToken: cancellationToken),
            ];
            if (UnknownMigration.FindNewest(context: context, applied: applied) is string unknown)
            {
                DalLog.MigrationUnknown(logger: _logger, migration: unknown);
                return false;
            }

            if (context.Database.GetMigrations()
                    .Except(second: applied, comparer: StringComparer.OrdinalIgnoreCase)
                    .Any())
            {
                DalLog.MigrationMissing(logger: _logger);
                return false;
            }

            return true;
        }
        catch (DbException exception)
        {
            DalLog.DatabaseUnreadable(logger: _logger, exception: exception);
            return false;
        }
    }

    private readonly IDbContextFactory<ResumeDbContext> _contexts;
    private readonly ILogger<DatabaseStatusReader> _logger;
}
