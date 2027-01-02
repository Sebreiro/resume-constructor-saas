using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// One resume with what it says about the library, and the one place that decides what may change in it. Each change
/// either does what it was asked for or answers why not and leaves everything as it was.
/// <para>
/// An item has three states in a resume: it was put in, it was left out, or the resume has no word on it. An item
/// without a row is one the resume says nothing about, and no change takes a word back. What a resume shows is not
/// decided here: a child that is put in under a parent that is not is stored as it was asked for.
/// </para>
/// </summary>
public sealed class UserResume
{
    /// <summary>Initializes a new instance of the <see cref="UserResume"/> class.</summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resume">The resume, which is not deleted.</param>
    /// <param name="items">Every row of the resume about an item, in any order.</param>
    /// <param name="sections">Every row of the resume about a fixed section, in any order.</param>
    /// <param name="outline">Every item of the library of the account that is not deleted, in any order.</param>
    /// <exception cref="ArgumentException">
    /// The resume is deleted or belongs to another account, a row belongs to another account or another resume, or two
    /// rows are about one item or one section.
    /// </exception>
    public UserResume(
            Guid accountId,
            Resume resume,
            IEnumerable<ResumeItem> items,
            IEnumerable<ResumeSection> sections,
            IEnumerable<OutlineItem> outline)
    {
        if (resume.AccountId != accountId || resume.DeletedAt is not null)
        {
            throw new ArgumentException(
                    message: "A resume is one of its account that is not deleted.",
                    paramName: nameof(resume));
        }

        ResumeItem[] itemRows = [.. items];
        if (itemRows.Any(predicate: row => row.AccountId != accountId || row.ResumeId != resume.Id))
        {
            throw new ArgumentException(
                    message: "A resume holds only its own rows about items.",
                    paramName: nameof(items));
        }

        ResumeSection[] sectionRows = [.. sections];
        if (sectionRows.Any(predicate: row => row.AccountId != accountId || row.ResumeId != resume.Id))
        {
            throw new ArgumentException(
                    message: "A resume holds only its own rows about sections.",
                    paramName: nameof(sections));
        }

        Resume = resume;
        _places = new ResumePlaces(resume: resume, items: itemRows, sections: sectionRows, outline: outline);
    }

    /// <summary>Gets the resume itself: its name, its version and its times.</summary>
    public Resume Resume { get; }

    /// <summary>Gets what the resume says about items, in any order.</summary>
    public IReadOnlyList<ResumeItem> Items => _places.Items;

    /// <summary>Gets the places of the fixed sections, in any order.</summary>
    public IReadOnlyList<ResumeSection> Sections => _places.Sections;

    /// <summary>Gets the rows about items that were made since the resume was loaded.</summary>
    public IReadOnlyList<ResumeItem> AddedItems => _places.AddedItems;

    /// <summary>Gets the rows about fixed sections that were made since the resume was loaded.</summary>
    public IReadOnlyList<ResumeSection> AddedSections => _places.AddedSections;

    /// <summary>
    /// Makes a resume. It says nothing about any item and about any section. It is made without the outline of the
    /// library, so an item is ticked only after the resume was stored and read again.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="values">The checked name.</param>
    /// <param name="liveResumes">The number of resumes of the account that are not deleted.</param>
    /// <returns>The resume, or why it was not made.</returns>
    public static ResumeChangeResult Create(Guid accountId, ItemSeed seed, ResumeNameValues values, int liveResumes)
    {
        if (liveResumes >= ResumeLimits.MaxResumes)
        {
            return new ResumeChangeResult(resume: null, outcome: ResumeChangeOutcome.ListFull, hasChanged: false);
        }

        var made = new UserResume(
                accountId: accountId,
                resume: new Resume(seed: seed, accountId: accountId, values: values),
                items: [],
                sections: [],
                outline: []);
        return made.Done(hasChanged: true);
    }

    /// <summary>
    /// Puts items in, or leaves them out. Every id is looked up before the first row changes. A tick raises no version,
    /// because no text is lost by it, and the parents of an item are not asked for.
    /// </summary>
    /// <param name="isShown">True to put the items in, false to leave them out.</param>
    /// <param name="itemIds">The ids of the items.</param>
    /// <param name="rowIds">
    /// New ids, as many as there are items: an item that has no row yet gets the one at its place.
    /// </param>
    /// <returns>That the resume says so of every item, or why it does not.</returns>
    /// <exception cref="ArgumentException">There are not as many row ids as items.</exception>
    public ResumeChangeResult ShowItems(bool isShown, IReadOnlyList<Guid> itemIds, IReadOnlyList<Guid> rowIds)
    {
        if (!_places.HoldsAll(itemIds: itemIds))
        {
            return Refuse(outcome: ResumeChangeOutcome.NotFound);
        }

        bool hasChanged = false;
        foreach (ResumeItem row in _places.RowsOf(itemIds: itemIds, rowIds: rowIds))
        {
            hasChanged |= row.Show(isShown: isShown);
        }

        return Done(hasChanged: hasChanged);
    }

    /// <summary>
    /// Puts a list of items into another order for this resume only. The ids must name exactly the items of one list,
    /// put in or not: the items of one kind under one parent. Each gets its place from 1 on, and no word on its tick.
    /// Own sections are no such list; their order is the one of <see cref="OrderSections"/>.
    /// </summary>
    /// <param name="itemIds">The ids of the whole list in the new order, each once.</param>
    /// <param name="rowIds">
    /// New ids, as many as there are items: an item that has no row yet gets the one at its place.
    /// </param>
    /// <returns>That the list has the order, or why it has not.</returns>
    /// <exception cref="ArgumentException">There are not as many row ids as items.</exception>
    public ResumeChangeResult OrderItems(IReadOnlyList<Guid> itemIds, IReadOnlyList<Guid> rowIds)
    {
        ResumeChangeOutcome outcome = _places.CheckItemOrder(itemIds: itemIds);
        return outcome is ResumeChangeOutcome.Done
                ? Done(hasChanged: _places.PlaceItems(itemIds: itemIds, rowIds: rowIds))
                : Refuse(outcome: outcome);
    }

    /// <summary>
    /// Puts the sections into another order. The entries must name every fixed section and every own section of the
    /// library, each once. The places of both count in one sequence from 1 on.
    /// </summary>
    /// <param name="places">The sections in the new order.</param>
    /// <param name="rowIds">
    /// New ids, as many as there are sections: a section that has no row yet gets the one at its place.
    /// </param>
    /// <returns>That the sections have the order, or why they have not.</returns>
    /// <exception cref="ArgumentException">There are not as many row ids as sections.</exception>
    public ResumeChangeResult OrderSections(IReadOnlyList<SectionPlace> places, IReadOnlyList<Guid> rowIds)
    {
        ResumeChangeOutcome outcome = _places.CheckSectionOrder(places: places);
        return outcome is ResumeChangeOutcome.Done
                ? Done(hasChanged: _places.PlaceSections(places: places, rowIds: rowIds))
                : Refuse(outcome: outcome);
    }

    /// <summary>Gives the resume another name. The name it has changes nothing and raises no version.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The checked name.</param>
    /// <returns>That the resume has the name, or why it has not.</returns>
    public ResumeChangeResult Rename(int version, ResumeNameValues values)
    {
        ResumeChangeOutcome outcome = CheckVersion(version: version);
        return outcome is ResumeChangeOutcome.Done
                ? Done(hasChanged: Resume.Rename(values: values))
                : Refuse(outcome: outcome);
    }

    /// <summary>
    /// Deletes the resume: it is marked with the moment, and its rows stay. A resume that was deleted before is not
    /// found, and it keeps its first moment.
    /// </summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="deletedAt">The moment of the deletion.</param>
    /// <returns>That the resume is deleted, or why it is not.</returns>
    public ResumeChangeResult Delete(int version, DateTimeOffset deletedAt)
    {
        ResumeChangeOutcome outcome = CheckVersion(version: version);
        if (outcome is not ResumeChangeOutcome.Done)
        {
            return Refuse(outcome: outcome);
        }

        Resume.MarkDeleted(deletedAt: deletedAt);
        return Done(hasChanged: true);
    }

    private readonly ResumePlaces _places;

    /// <summary>Tells why a change of this version is refused, or that it is not.</summary>
    private ResumeChangeOutcome CheckVersion(int version)
    {
        if (Resume.DeletedAt is not null)
        {
            return ResumeChangeOutcome.NotFound;
        }

        return Resume.Version == version ? ResumeChangeOutcome.Done : ResumeChangeOutcome.VersionChanged;
    }

    private ResumeChangeResult Done(bool hasChanged)
    {
        return new ResumeChangeResult(resume: this, outcome: ResumeChangeOutcome.Done, hasChanged: hasChanged);
    }

    private ResumeChangeResult Refuse(ResumeChangeOutcome outcome)
    {
        return new ResumeChangeResult(resume: this, outcome: outcome, hasChanged: false);
    }
}
