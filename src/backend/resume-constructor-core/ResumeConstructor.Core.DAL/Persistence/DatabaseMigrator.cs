using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Brings the database file up to date when the host starts, before the first request: it makes the folder of
/// the file when it is missing and applies every committed migration that the file does not hold yet. The
/// migrations are the only thing that makes or changes the schema. A start that cannot migrate fails.
/// </summary>
internal sealed class DatabaseMigrator : IHostedService
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseMigrator"/> class.</summary>
    /// <param name="contexts">The factory that makes a short-lived context.</param>
    /// <param name="file">The database file to make and migrate.</param>
    public DatabaseMigrator(IDbContextFactory<ResumeDbContext> contexts, DatabaseFile file)
    {
        _contexts = contexts;
        _file = file;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(path: Path.GetDirectoryName(path: _file.FullPath) ?? _file.FullPath);
        await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                cancellationToken: cancellationToken);
        await context.Database.MigrateAsync(cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private readonly IDbContextFactory<ResumeDbContext> _contexts;
    private readonly DatabaseFile _file;
}
