using System;
using System.Collections.Generic;
using System.Linq;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// The rows of one resume beside the outline of the library: it finds the row of an item or makes the missing one, and
/// it looks up in the outline what the ids of a change are.
/// </summary>
internal sealed class ResumePlaces
{
    /// <summary>Initializes a new instance of the <see cref="ResumePlaces"/> class.</summary>
    /// <param name="resume">The resume.</param>
    /// <param name="items">Its rows about items, at most one for each item.</param>
    /// <param name="sections">Its rows about fixed sections, at most one for each section.</param>
    /// <param name="outline">Every item of the library that is not deleted.</param>
    /// <exception cref="ArgumentException">Two rows are about one item or one section.</exception>
    internal ResumePlaces(
            Resume resume,
            IEnumerable<ResumeItem> items,
            IEnumerable<ResumeSection> sections,
            IEnumerable<OutlineItem> outline)
    {
        _resume = resume;
        _items = items.ToDictionary(keySelector: row => row.ItemId);
        _sections = sections.ToDictionary(keySelector: row => row.Section);
        _outline = outline.ToDictionary(keySelector: item => item.Id);
    }

    /// <summary>Gets every row about an item, in any order.</summary>
    internal IReadOnlyList<ResumeItem> Items => [.. _items.Values];

    /// <summary>Gets every row about a fixed section, in any order.</summary>
    internal IReadOnlyList<ResumeSection> Sections => [.. _sections.Values];

    /// <summary>Gets the rows about items that were made since the resume was loaded.</summary>
    internal IReadOnlyList<ResumeItem> AddedItems => _addedItems;

    /// <summary>Gets the rows about fixed sections that were made since the resume was loaded.</summary>
    internal IReadOnlyList<ResumeSection> AddedSections => _addedSections;

    /// <summary>Tells whether every id names an item of the library that is not deleted.</summary>
    /// <param name="itemIds">The ids.</param>
    /// <returns>True when the outline has all of them.</returns>
    internal bool HoldsAll(IReadOnlyList<Guid> itemIds)
    {
        return itemIds.All(predicate: _outline.ContainsKey);
    }

    /// <summary>Finds the rows of items and makes the missing ones, which have no word and no place yet.</summary>
    /// <param name="itemIds">The ids of the items.</param>
    /// <param name="rowIds">An id for each of them, which its row gets when it has none yet.</param>
    /// <returns>The row of each item, in the order of the ids.</returns>
    /// <exception cref="ArgumentException">There are not as many row ids as items.</exception>
    internal IReadOnlyList<ResumeItem> RowsOf(IReadOnlyList<Guid> itemIds, IReadOnlyList<Guid> rowIds)
    {
        CheckCount(rowIds: rowIds, entries: itemIds.Count);
        return [.. itemIds.Select(selector: (itemId, index) => RowOf(itemId: itemId, rowId: rowIds[index]))];
    }

    private readonly Resume _resume;
    private readonly Dictionary<Guid, ResumeItem> _items;
    private readonly Dictionary<FixedSection, ResumeSection> _sections;
    private readonly Dictionary<Guid, OutlineItem> _outline;
    private readonly List<ResumeItem> _addedItems = [];
    private readonly List<ResumeSection> _addedSections = [];

    private static void CheckCount(IReadOnlyList<Guid> rowIds, int entries)
    {
        if (rowIds.Count != entries)
        {
            throw new ArgumentException(
                    message: $"A change with {entries} entries needs as many row ids, and not {rowIds.Count}.",
                    paramName: nameof(rowIds));
        }
    }

    private ResumeItem RowOf(Guid itemId, Guid rowId)
    {
        if (_items.TryGetValue(key: itemId, value: out ResumeItem? row))
        {
            return row;
        }

        var added = new ResumeItem(id: rowId, resume: _resume, itemId: itemId);
        _items.Add(key: itemId, value: added);
        _addedItems.Add(item: added);
        return added;
    }
}
