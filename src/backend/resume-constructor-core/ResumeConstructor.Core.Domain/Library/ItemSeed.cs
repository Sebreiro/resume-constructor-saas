using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// What the caller gives for a new item, beside its values: the id and the time of its creation. The library gives
/// the rest, such as the owner and the position. The id is new: no item had it before, also no deleted one.
/// </summary>
public sealed record ItemSeed
{
    /// <summary>Creates a seed.</summary>
    /// <param name="id">The id of the new item.</param>
    /// <param name="createdAt">The moment the item is made.</param>
    public ItemSeed(Guid id, DateTimeOffset createdAt)
    {
        Id = id;
        CreatedAt = createdAt;
    }

    /// <summary>Gets the id of the new item.</summary>
    public Guid Id { get; }

    /// <summary>Gets the moment the item is made.</summary>
    public DateTimeOffset CreatedAt { get; }
}
