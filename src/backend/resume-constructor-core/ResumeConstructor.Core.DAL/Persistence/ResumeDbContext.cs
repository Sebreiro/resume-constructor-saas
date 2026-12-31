using System;
using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The EF Core context of the service. It names no entity itself: every entity of the data access layer has a
/// mapping class in this assembly, and the context applies them all, so a new entity is added with its mapping
/// class and a migration. Every <see cref="DateTimeOffset"/> of the model is stored as UTC ticks.
/// </summary>
internal sealed class ResumeDbContext : DbContext
{
    /// <summary>Initializes a new instance of the <see cref="ResumeDbContext"/> class.</summary>
    /// <param name="options">The options of the context, which name the database to open.</param>
    public ResumeDbContext(DbContextOptions<ResumeDbContext> options)
            : base(options: options)
    {
    }

    /// <summary>
    /// Sets the time convention of the model: every <see cref="DateTimeOffset"/> property, nullable ones and
    /// those of library types included, is stored through <see cref="UtcTicksConverter"/>.
    /// </summary>
    /// <param name="configurationBuilder">The builder of the conventions of the model.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
    }

    /// <summary>Builds the model from every mapping class of this assembly.</summary>
    /// <param name="modelBuilder">The builder of the model.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(assembly: typeof(ResumeDbContext).Assembly);
    }
}
