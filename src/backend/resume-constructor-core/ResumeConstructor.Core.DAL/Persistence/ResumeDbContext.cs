using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.ChangeLog;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The EF Core context of the service. Every entity of the data access layer has a mapping class in this
/// assembly, and the context applies them all, so a new entity is added with its mapping class and a migration.
/// The one entity set the context names is the key ring of ASP.NET Core Data Protection, because the key store of
/// Data Protection asks its context for it; every other entity is reached through <c>Set</c>. Every
/// <see cref="DateTimeOffset"/> of the model is stored as UTC ticks. A context has at most one owner: the account
/// whose user data it reads and saves. <see cref="OwnedContexts"/> opens one with an owner. A context without an
/// owner serves the tables that are read before a user is known, and it reads and saves no row of user data.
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
    /// Saves the changes after <see cref="OwnerCheck"/> looked at every row of user data among them and
    /// <see cref="ChangeCapture"/> added their record. The form without parameters calls this one.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Whether the saved rows count as unchanged afterwards.</param>
    /// <returns>The number of rows that were written.</returns>
    /// <exception cref="InvalidOperationException">A row belongs to another account than the owner.</exception>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareSave();
        return base.SaveChanges(acceptAllChangesOnSuccess: acceptAllChangesOnSuccess);
    }

    /// <summary>
    /// Saves the changes after <see cref="OwnerCheck"/> looked at every row of user data among them and
    /// <see cref="ChangeCapture"/> added their record. The form with the token alone calls this one.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Whether the saved rows count as unchanged afterwards.</param>
    /// <param name="cancellationToken">A token that cancels the save.</param>
    /// <returns>A task whose result is the number of rows that were written.</returns>
    /// <exception cref="InvalidOperationException">A row belongs to another account than the owner.</exception>
    public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
    {
        PrepareSave();
        return base.SaveChangesAsync(
                acceptAllChangesOnSuccess: acceptAllChangesOnSuccess,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Gets the id of the account the context was opened for, or nothing for a context without an owner. The filter
    /// <see cref="OwnerFilter"/> reads it at every query and <see cref="OwnerCheck"/> at every save.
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
    /// Says what the next save of the context is: the change of a user that <see cref="ChangeCapture"/> records. It
    /// counts for one save.
    /// </summary>
    /// <param name="stamp">What the change says about itself.</param>
    /// <exception cref="InvalidOperationException">The context has a change that was not saved yet.</exception>
    internal void BeginChange(ChangeStamp stamp)
    {
        if (_stamp is not null)
        {
            throw new InvalidOperationException(message: "The context has a change that was not saved yet.");
        }

        _stamp = stamp;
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

    private ChangeStamp? _stamp;

    private void PrepareSave()
    {
        ChangeTracker.DetectChanges();
        OwnerCheck.Run(changes: ChangeTracker, ownerId: OwnerId);
        ChangeCapture.Run(changes: ChangeTracker, ownerId: OwnerId, stamp: _stamp);
        _stamp = null;
    }
}
