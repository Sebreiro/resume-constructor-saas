using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the committed migration chain: every migration runs down to the empty database and up again, and
/// the model of the context holds no change that a migration is missing for.
/// </summary>
public sealed class MigrationChainTests
{
    /// <summary>
    /// The chain is migrated down to the empty database, which runs the <c>Down</c> method of every migration,
    /// and up again. After the way down no migration is applied and the status route answers <c>NotReady</c>;
    /// after the way up every migration is applied and the route answers <c>Ready</c> again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Migrate_DownAndUpAgain_RoundTrips()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        IMigrator migrator = context.GetService<IMigrator>();
        string[] chain = [.. context.Database.GetMigrations()];

        await migrator.MigrateAsync(
                targetMigration: Migration.InitialDatabase,
                cancellationToken: TestContext.Current.CancellationToken);
        IEnumerable<string> appliedAfterDown = await context.Database.GetAppliedMigrationsAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        string? statusAfterDown = await GetStatusAsync(client: client);
        await migrator.MigrateAsync(cancellationToken: TestContext.Current.CancellationToken);
        IEnumerable<string> appliedAfterUp = await context.Database.GetAppliedMigrationsAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        string? statusAfterUp = await GetStatusAsync(client: client);

        chain.ShouldNotBeEmpty();
        appliedAfterDown.ShouldBeEmpty();
        statusAfterDown.ShouldBe(expected: "NotReady");
        appliedAfterUp.ShouldBe(expected: chain);
        statusAfterUp.ShouldBe(expected: "Ready");
    }

    /// <summary>
    /// The context that the <c>dotnet ef</c> commands get from the design-time factory reports no pending model
    /// change: the committed migrations hold the whole model, so a forgotten migration fails this test.
    /// </summary>
    [Fact]
    public void CreateDbContext_AtDesignTime_HasNoPendingModelChanges()
    {
        var factory = new DesignTimeContextFactory();

        using ResumeDbContext context = factory.CreateDbContext(args: []);

        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    private static async Task<string?> GetStatusAsync(HttpClient client)
    {
        string body = await client.GetStringAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json: body);
        return document.RootElement.GetProperty(propertyName: "status").GetString();
    }
}
