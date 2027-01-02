using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// The rows of one resume beside the outline of the library: it finds the row of an item or makes the missing one, and
/// it looks up in the outline what the ids of a change are. It does the work of both orders: a whole list is asked of
/// the outline and not of the rows, because an item can be without one.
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

    /// <summary>
    /// Tells whether ids are an order of one whole list: the items of one kind under one parent, each once. The first
    /// id names the list. An id that is no item, or is an own section, is found before the list is compared.
    /// </summary>
    /// <param name="itemIds">The ids in the new order.</param>
    /// <returns>The reason against the order, or <see cref="ResumeChangeOutcome.Done"/> when there is none.</returns>
    internal ResumeChangeOutcome CheckItemOrder(IReadOnlyList<Guid> itemIds)
    {
        if (!HoldsAll(itemIds: itemIds) || itemIds.Any(predicate: IsOwnSection))
        {
            return ResumeChangeOutcome.NotFound;
        }

        if (itemIds.Count == 0)
        {
            return ResumeChangeOutcome.OrderChanged;
        }

        OutlineItem first = _outline[itemIds[0]];
        return CheckWhole(
                named: itemIds,
                list: _outline.Values
                        .Where(predicate: item => item.Kind == first.Kind && item.ParentId == first.ParentId)
                        .Select(selector: item => item.Id));
    }

    /// <summary>Gives each item of a whole list its place, from 1 on.</summary>
    /// <param name="itemIds">The ids in the new order, as <see cref="CheckItemOrder"/> let them pass.</param>
    /// <param name="rowIds">An id for each of them, which its row gets when it has none yet.</param>
    /// <returns>True when an item had another place or none before.</returns>
    internal bool PlaceItems(IReadOnlyList<Guid> itemIds, IReadOnlyList<Guid> rowIds)
    {
        IReadOnlyList<ResumeItem> rows = RowsOf(itemIds: itemIds, rowIds: rowIds);
        bool hasMoved = false;
        for (int index = 0; index < rows.Count; index++)
        {
            hasMoved |= rows[index].MoveTo(position: index + 1);
        }

        return hasMoved;
    }

    /// <summary>
    /// Tells whether entries are an order of all sections: every fixed one and every own one of the library, each once.
    /// An id that is no own section is found before the sections are compared.
    /// </summary>
    /// <param name="places">The sections in the new order.</param>
    /// <returns>The reason against the order, or <see cref="ResumeChangeOutcome.Done"/> when there is none.</returns>
    internal ResumeChangeOutcome CheckSectionOrder(IReadOnlyList<SectionPlace> places)
    {
        if (places.Any(predicate: place => place.ItemId is Guid itemId && !IsOwnSection(itemId: itemId)))
        {
            return ResumeChangeOutcome.NotFound;
        }

        return CheckWhole(
                named: places,
                list:
                [
                    .. _fixedSections.Select(selector: SectionPlace.OfFixed),
                    .. _outline.Keys.Where(predicate: IsOwnSection).Select(selector: SectionPlace.OfOwn),
                ]);
    }

    /// <summary>
    /// Gives each section its place in one sequence from 1 on: a fixed one in its own row, an own one in the row about
    /// the item.
    /// </summary>
    /// <param name="places">The sections in the new order, as <see cref="CheckSectionOrder"/> let them pass.</param>
    /// <param name="rowIds">An id for each of them, which its row gets when it has none yet.</param>
    /// <returns>True when a section had another place or none before.</returns>
    /// <exception cref="ArgumentException">There are not as many row ids as sections.</exception>
    internal bool PlaceSections(IReadOnlyList<SectionPlace> places, IReadOnlyList<Guid> rowIds)
    {
        CheckCount(rowIds: rowIds, entries: places.Count);
        bool hasMoved = false;
        for (int index = 0; index < places.Count; index++)
        {
            hasMoved |= PlaceSection(place: places[index], rowId: rowIds[index], position: index + 1);
        }

        return hasMoved;
    }

    private static readonly FixedSection[] _fixedSections =
    [
        .. Enum.GetValues<FixedSection>().Where(predicate: section => section is not FixedSection.Unknown),
    ];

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

    private static ResumeChangeOutcome CheckWhole<T>(IReadOnlyList<T> named, IEnumerable<T> list)
    {
        HashSet<T> whole = [.. list];
        return named.Count == whole.Count && whole.SetEquals(other: named)
                ? ResumeChangeOutcome.Done
                : ResumeChangeOutcome.OrderChanged;
    }

    private bool IsOwnSection(Guid itemId)
    {
        return _outline.TryGetValue(key: itemId, value: out OutlineItem? item)
                && item.Kind is LibraryItemKind.CustomSection;
    }

    private bool PlaceSection(SectionPlace place, Guid rowId, int position)
    {
        if (place.ItemId is Guid itemId)
        {
            return RowOf(itemId: itemId, rowId: rowId).MoveTo(position: position);
        }

        return place.Section is FixedSection section
                && RowOf(section: section, rowId: rowId).MoveTo(position: position);
    }

    private ResumeSection RowOf(FixedSection section, Guid rowId)
    {
        if (_sections.TryGetValue(key: section, value: out ResumeSection? row))
        {
            return row;
        }

        var added = new ResumeSection(id: rowId, resume: _resume, section: section);
        _sections.Add(key: section, value: added);
        _addedSections.Add(item: added);
        return added;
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
