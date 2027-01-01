using System;

namespace ResumeConstructor.Core.Domain.Ownership;

/// <summary>
/// A stored row that belongs to one account. Every kind of user data implements it, so the data access layer can keep
/// the rows of one account apart from those of every other one. The owner of a row never changes.
/// </summary>
public interface IOwnedEntity
{
    /// <summary>Gets the id of the account that owns the row.</summary>
    Guid AccountId { get; }
}
