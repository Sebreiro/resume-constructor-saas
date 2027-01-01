using System;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// A bad sample for <see cref="OwnedModelCheck"/>: two tables of user data without the column <c>account_id</c>. The
/// entity of <c>forgotten_note</c> does not name an owner at all, as when somebody forgets the interface. The entity
/// of <c>unmapped_note</c> names one, and its mapping leaves it out. The model is only read; no database is opened.
/// </summary>
internal sealed class SampleWithoutOwnerContext : DbContext
{
    /// <inheritdoc />
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        DatabaseProvider.Configure(builder: optionsBuilder, file: new DatabaseFile(fullPath: "never-opened.db"));
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ForgottenNote>().ToTable(name: "forgotten_note");
        modelBuilder.Entity<UnmappedNote>().ToTable(name: "unmapped_note");
        modelBuilder.Entity<UnmappedNote>().Ignore(propertyExpression: note => note.AccountId);
    }

    private sealed class ForgottenNote
    {
        public Guid Id { get; private set; }
    }

    private sealed class UnmappedNote : IOwnedEntity
    {
        public Guid Id { get; private set; }

        public Guid AccountId { get; private set; }
    }
}
