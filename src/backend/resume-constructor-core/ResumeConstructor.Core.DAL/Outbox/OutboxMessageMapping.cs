using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;

namespace ResumeConstructor.Core.DAL.Outbox;

/// <summary>
/// Maps <see cref="OutboxMessage"/> to the table <c>outbox_message</c>. Every table, column, key, index and
/// foreign key is named here, in snake_case. The index on the state and the due time answers the question of the
/// queue, "which pending rows are due". The rows of an account are deleted with the account. The table has no
/// column for a token, a link or an address.
/// </summary>
internal sealed class OutboxMessageMapping : IEntityTypeConfiguration<OutboxMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable(name: "outbox_message");
        builder.HasKey(keyExpression: message => message.Id).HasName(name: "pk_outbox_message");
        builder.HasIndex(indexExpression: message => new { message.State, message.DueAt })
                .HasDatabaseName(name: "ix_outbox_message_state_due_at");
        builder.HasIndex(indexExpression: message => message.AccountId)
                .HasDatabaseName(name: "ix_outbox_message_account_id");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: message => message.AccountId)
                .HasConstraintName(name: "fk_outbox_message_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        ConfigureColumns(builder: builder);
    }

    private const int LanguageMaxLength = 16;

    private static void ConfigureColumns(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.Property(propertyExpression: message => message.Id).HasColumnName(name: "id");
        builder.Property(propertyExpression: message => message.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: message => message.Kind).HasColumnName(name: "kind");
        builder.Property(propertyExpression: message => message.Language)
                .HasColumnName(name: "language")
                .HasMaxLength(maxLength: LanguageMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: message => message.State).HasColumnName(name: "state");
        builder.Property(propertyExpression: message => message.CreatedAt).HasColumnName(name: "created_at");
        builder.Property(propertyExpression: message => message.DueAt).HasColumnName(name: "due_at");
        builder.Property(propertyExpression: message => message.TakenAt).HasColumnName(name: "taken_at");
        builder.Property(propertyExpression: message => message.Attempts).HasColumnName(name: "attempts");
    }
}
