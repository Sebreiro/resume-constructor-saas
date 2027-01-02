using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// The build from before the migration <c>LibrarySections</c>, as far as the database sees it: a model that knows only
/// the contacts, the jobs, the roles and the bullets. It fails on a stored item of any other kind, as that build did.
/// </summary>
internal static class EarlierBuild
{
    /// <summary>Makes the opener of contexts with that model, on the database file of a host.</summary>
    /// <param name="factory">The host under test.</param>
    /// <returns>The opener, as the store of the libraries takes it.</returns>
    internal static OwnedContexts ContextsOf(ResumeApiFactory factory)
    {
        var builder = new DbContextOptionsBuilder<ResumeDbContext>();
        DatabaseProvider.Configure(builder: builder, file: factory.Services.GetRequiredService<DatabaseFile>());
        builder.ReplaceService<IModelCustomizer, FirstKindsOnly>();
        return new OwnedContexts(contexts: new Contexts(options: builder.Options));
    }

    private sealed class Contexts : IDbContextFactory<ResumeDbContext>
    {
        public Contexts(DbContextOptions<ResumeDbContext> options)
        {
            _options = options;
        }

        public ResumeDbContext CreateDbContext()
        {
            return new ResumeDbContext(options: _options);
        }

        private readonly DbContextOptions<ResumeDbContext> _options;
    }

    /// <summary>Builds the model of the product and takes the later kinds of items out of it.</summary>
    private sealed class FirstKindsOnly : RelationalModelCustomizer
    {
        public FirstKindsOnly(ModelCustomizerDependencies dependencies)
                : base(dependencies: dependencies)
        {
        }

        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder: modelBuilder, context: context);
            IMutableEntityType[] laterKinds =
            [
                .. modelBuilder.Model.GetEntityTypes().Where(predicate: type =>
                        type.ClrType.IsSubclassOf(c: typeof(LibraryItem)) && !_kinds.Contains(value: type.ClrType)),
            ];
            foreach (IMutableEntityType kind in laterKinds)
            {
                modelBuilder.Model.RemoveEntityType(entityType: kind);
            }
        }

        private static readonly Type[] _kinds = [typeof(Contact), typeof(Job), typeof(Role), typeof(Bullet)];
    }
}
