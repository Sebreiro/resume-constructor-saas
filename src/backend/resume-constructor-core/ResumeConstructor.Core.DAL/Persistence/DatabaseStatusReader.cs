using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Reads whether the database file opens and holds every committed migration. Each call makes a short-lived
/// context, and neither question makes a missing file. The one exception is a file that is deleted between the
/// two questions: the second one then makes an empty file, and the answer is still that the database is not ready.
/// An error of the database is the same answer, and its reason goes to the log.
/// </summary>
internal sealed class DatabaseStatusReader : IDatabaseStatusReader
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseStatusReader"/> class.</summary>
    /// <param name="contexts">The factory that makes a short-lived context.</param>
    /// <param name="logger">The logger for the error of a database that fails.</param>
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
                return false;
            }

            IEnumerable<string> pendingMigrations = await context.Database.GetPendingMigrationsAsync(
                    cancellationToken: cancellationToken);
            return !pendingMigrations.Any();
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
