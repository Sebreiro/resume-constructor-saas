using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a kind that stands directly in the library. They know how to make its item.</summary>
/// <typeparam name="TItem">The kind of the item.</typeparam>
public abstract class RootValues<TItem> : ItemValues<TItem>
        where TItem : LibraryItem
{
    /// <summary>Makes an item with these values.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the item.</param>
    /// <param name="position">The place of the item among the items of its kind.</param>
    /// <returns>The item, which is in no library yet.</returns>
    internal abstract TItem Make(ItemSeed seed, Guid accountId, int position);

    private protected RootValues()
    {
    }
}
