using System;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The EF Core context of the service. Every entity of the data access layer has a mapping class in this
/// assembly, and the context applies them all, so a new entity is added with its mapping class and a migration.
/// The one entity set the context names is the key ring of ASP.NET Core Data Protection, because the key store of
/// Data Protection asks its context for it; every other entity is reached through <c>Set</c>. Every
/// <see cref="DateTimeOffset"/> of the model is stored as UTC ticks. A context has at most one owner: the account
/// whose user data it reads. <see cref="OwnedContexts"/> opens one with an owner. A context without an owner serves
/// the tables that are read before a user is known, and it reads no row of user data.
/// </summary>
internal sealed class ResumeDbContext : DbContext, IDataProtectionKeyContext
{
    /// <summary>Initializes a new instance of the <see cref="ResumeDbContext"/> class.</summary>
    /// <param name="options">The options of the context, which name the database to open.</param>
    public ResumeDbContext(DbContextOptions<ResumeDbContext> options)
            : base(options: options)
    {
    }

    /// <summary>
    /// Gets the keys of ASP.NET Core Data Protection, stored in the table <c>data_protection_key</c>. The key
    /// store of Data Protection reads and writes them here, so every host on the same database has the same keys.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys
    {
        get { return Set<DataProtectionKey>(); }
    }

    /// <summary>
    /// Gets the id of the account the context was opened for, or nothing for a context without an owner. The filter
    /// <see cref="OwnerFilter"/> reads it at every query.
    /// </summary>
    internal Guid? OwnerId { get; private set; }

    /// <summary>
    /// Gives the context its owner, once. Only <see cref="OwnedContexts"/> calls it, before it hands the context out.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <exception cref="InvalidOperationException">The context has an owner already.</exception>
    internal void SetOwner(Guid accountId)
    {
        if (OwnerId is not null)
        {
            throw new InvalidOperationException(message: "The context has an owner already.");
        }

        OwnerId = accountId;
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

    /// <summary>
    /// Builds the model from every mapping class of this assembly and then gives every entity with user data the
    /// filter on its owner.
    /// </summary>
    /// <param name="modelBuilder">The builder of the model.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(assembly: typeof(ResumeDbContext).Assembly);
        OwnerFilter.Apply(modelBuilder: modelBuilder, context: this);
    }
}
