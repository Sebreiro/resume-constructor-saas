using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A migration that no build of the product has. Written into the history of a database, it makes that database look as
/// if a later build had changed it. No table changes.
/// </summary>
internal static class LaterMigration
{
    /// <summary>The name of the migration.</summary>
    internal const string Name = "99991231235959_Later";

    /// <summary>Writes the migration into the history of the database of a started host.</summary>
    /// <param name="factory">The host under test.</param>
    /// <returns>A task that completes when the row is stored.</returns>
    internal static async Task AddAsync(ResumeApiFactory factory)
    {
        await using var context = new HistoryContext(file: factory.Services.GetRequiredService<DatabaseFile>());
        context.Add(entity: new HistoryRow(migrationId: Name, productVersion: "99.0.0"));
        await context.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private sealed class HistoryContext : DbContext
    {
        public HistoryContext(DatabaseFile file)
        {
            _file = file;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            DatabaseProvider.Configure(builder: optionsBuilder, file: _file);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HistoryRow>(buildAction: history =>
            {
                history.ToTable(name: HistoryRepository.DefaultTableName);
                history.HasKey(keyExpression: row => row.MigrationId);
                history.Property(propertyExpression: row => row.ProductVersion);
            });
        }

        private readonly DatabaseFile _file;
    }
}
