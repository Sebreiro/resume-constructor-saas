using System;
using System.Collections.Generic;
using System.Linq;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The items of one library that are not deleted, read as lists: a list is the items of one kind under one parent, by
/// position and then by id.
/// </summary>
internal sealed class LibraryList
{
    /// <summary>Initializes a new instance of the <see cref="LibraryList"/> class.</summary>
    /// <param name="items">The items, in any order.</param>
    internal LibraryList(IEnumerable<LibraryItem> items)
    {
        _items = [.. items];
    }

    /// <summary>Gets the items that were added since the library was loaded, in the order of their adding.</summary>
    internal IReadOnlyList<LibraryItem> Added => _added;

    /// <summary>Finds an item of a kind.</summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <param name="id">The id of the item.</param>
    /// <returns>The item, or nothing when no item of the kind has the id.</returns>
    internal TItem? Find<TItem>(Guid id)
            where TItem : LibraryItem
    {
        return _items.OfType<TItem>().FirstOrDefault(predicate: item => item.Id == id);
    }

    /// <summary>Reads a list.</summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">The id of the item they stand under, or nothing for a kind without a parent.</param>
    /// <returns>The items in their order.</returns>
    internal IReadOnlyList<TItem> ListOf<TItem>(Guid? parentId)
            where TItem : LibraryItem
    {
        return
        [
            .. _items.OfType<TItem>()
                    .Where(predicate: item => item.ParentId == parentId)
                    .OrderBy(keySelector: item => item.Position)
                    .ThenBy(keySelector: item => item.Id),
        ];
    }

    /// <summary>Gives the position of a new item at the end of a list.</summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">The id of the item they stand under, or nothing for a kind without a parent.</param>
    /// <returns>The highest position of the list plus one.</returns>
    internal int NextPosition<TItem>(Guid? parentId)
            where TItem : LibraryItem
    {
        IReadOnlyList<TItem> list = ListOf<TItem>(parentId: parentId);
        return list.Count == 0 ? 1 : list[^1].Position + 1;
    }

    /// <summary>Tells why a list takes no more items.</summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">The id of the item they stand under, or nothing for a kind without a parent.</param>
    /// <param name="newItems">The number of items the library has to take in all.</param>
    /// <returns>The reason, or <see cref="LibraryChangeOutcome.Done"/> when there is room.</returns>
    internal LibraryChangeOutcome CheckRoom<TItem>(Guid? parentId, int newItems)
            where TItem : LibraryItem
    {
        if (ListOf<TItem>(parentId: parentId).Count >= LibraryLimits.MaxItemsInList)
        {
            return LibraryChangeOutcome.ListFull;
        }

        return _items.Count + newItems > LibraryLimits.MaxItemsInLibrary
                ? LibraryChangeOutcome.LibraryFull
                : LibraryChangeOutcome.Done;
    }

    /// <summary>Puts a new item into the library.</summary>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentException">An item of the library has the id already.</exception>
    internal void Add(LibraryItem item)
    {
        if (Find<LibraryItem>(id: item.Id) is not null)
        {
            throw new ArgumentException(
                    message: $"The library already holds an item with the id {item.Id}.",
                    paramName: nameof(item));
        }

        _items.Add(item: item);
        _added.Add(item: item);
    }

    /// <summary>
    /// Marks an item and everything under it as deleted with one moment and leaves them out from then on.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="deletedAt">The moment of the deletion.</param>
    internal void Delete(LibraryItem item, DateTimeOffset deletedAt)
    {
        foreach (LibraryItem child in ListOf<LibraryItem>(parentId: item.Id))
        {
            Delete(item: child, deletedAt: deletedAt);
        }

        item.MarkDeleted(deletedAt: deletedAt);
        _items.Remove(item: item);
    }

    /// <summary>
    /// Puts the items of a list into another order. The positions the list has are given to the items in the new
    /// order, so an item that keeps its place keeps its position. Two items that had one position get two.
    /// </summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="list">The list in its present order.</param>
    /// <param name="ids">The ids of exactly the items of the list, in the new order.</param>
    /// <returns>True when an item moved.</returns>
    internal static bool Arrange<TItem>(IReadOnlyList<TItem> list, IReadOnlyList<Guid> ids)
            where TItem : LibraryItem
    {
        int[] positions = [.. list.Select(selector: item => item.Position)];
        var items = list.ToDictionary(keySelector: item => item.Id);
        bool hasMoved = false;
        int last = int.MinValue;
        for (int index = 0; index < positions.Length; index++)
        {
            last = index == 0 ? positions[index] : Math.Max(val1: positions[index], val2: last + 1);
            hasMoved |= items[ids[index]].MoveTo(position: last);
        }

        return hasMoved;
    }

    private readonly List<LibraryItem> _items;
    private readonly List<LibraryItem> _added = [];
}
