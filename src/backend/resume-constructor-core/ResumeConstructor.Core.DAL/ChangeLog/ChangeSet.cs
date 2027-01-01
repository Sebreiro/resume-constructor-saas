using System;
using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// One change that a user made, stored in the table <c>change_set</c>. Its entries tell what it did to each item. A
/// stored change never changes, so the class has no method that changes it, and only the deletion of the account
/// removes it.
/// </summary>
internal sealed class ChangeSet : IOwnedEntity
{
    /// <summary>Initializes a new instance of the <see cref="ChangeSet"/> class.</summary>
    /// <param name="accountId">The id of the account that owns what was changed.</param>
    /// <param name="id">The id of the change.</param>
    /// <param name="scope">What the change belongs to.</param>
    /// <param name="scopeId">The id of what it belongs to.</param>
    /// <param name="number">The number of the change inside its scope.</param>
    /// <param name="action">What the user did.</param>
    /// <param name="createdAt">The moment of the change.</param>
    public ChangeSet(
            Guid accountId,
            Guid id,
            ChangeScope scope,
            Guid scopeId,
            int number,
            ChangeAction action,
            DateTimeOffset createdAt)
    {
        AccountId = accountId;
        Id = id;
        Scope = scope;
        ScopeId = scopeId;
        Number = number;
        Action = action;
        CreatedAt = createdAt;
    }

    /// <inheritdoc />
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the change.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets what the change belongs to.</summary>
    public ChangeScope Scope { get; private set; }

    /// <summary>Gets the id of what the change belongs to: the id of the account for its library.</summary>
    public Guid ScopeId { get; private set; }

    /// <summary>Gets the number of the change inside its scope, which gives the changes their order.</summary>
    public int Number { get; private set; }

    /// <summary>Gets what the user did.</summary>
    public ChangeAction Action { get; private set; }

    /// <summary>Gets the moment of the change.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Gets the entries of the change, as far as they are loaded. An entry joins its change when both are in one
    /// context.
    /// </summary>
    public IReadOnlyList<ChangeEntry> Entries => _entries;

    private readonly List<ChangeEntry> _entries = [];

    [Obsolete(message: "For EF Core only.")]
    private ChangeSet()
    {
    }
}
