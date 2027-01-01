using System;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// A bad sample for <see cref="OwnedModelCheck"/>: the table <c>open_note</c> has the column, the keys and the delete
/// rule of user data, and no filter on its owner. The model is only read; no database is opened.
/// </summary>
internal sealed class SampleWithoutFilterContext : DbContext
{
    /// <inheritdoc />
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        DatabaseProvider.Configure(builder: optionsBuilder, file: new DatabaseFile(fullPath: "never-opened.db"));
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Owner>().ToTable(name: "account");
        modelBuilder.Entity<OpenNote>(buildAction: note =>
        {
            note.ToTable(name: "open_note");
            note.HasKey(keyExpression: row => new { row.AccountId, row.Id });
            note.Property(propertyExpression: row => row.AccountId).HasColumnName(name: "account_id");
            note.HasOne<Owner>()
                    .WithMany()
                    .HasForeignKey(foreignKeyExpression: row => row.AccountId)
                    .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        });
    }

    private sealed class Owner
    {
        public Guid Id { get; private set; }
    }

    private sealed class OpenNote : IOwnedEntity
    {
        public Guid Id { get; private set; }

        public Guid AccountId { get; private set; }
    }
}
