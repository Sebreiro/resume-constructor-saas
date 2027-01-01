using System;
using System.Collections.Generic;
using System.Linq;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The library of one account, and the one place that decides what may change in it. Each change either does what it
/// was asked for or answers why not and leaves everything as it was. An edit and a deletion name the version the user
/// saw, and it is compared before anything is set. A deleted item is marked and never removed.
/// </summary>
public sealed class UserLibrary
{
    /// <summary>Initializes a new instance of the <see cref="UserLibrary"/> class.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="items">The items of the account that are not deleted, in any order.</param>
    /// <exception cref="ArgumentException">An item belongs to another account or is deleted.</exception>
    public UserLibrary(Guid accountId, IEnumerable<LibraryItem> items)
    {
        LibraryItem[] all = [.. items];
        if (all.Any(predicate: item => item.AccountId != accountId || item.DeletedAt is not null))
        {
            throw new ArgumentException(
                    message: "A library holds only the items of its account that are not deleted.",
                    paramName: nameof(items));
        }

        AccountId = accountId;
        _list = new LibraryList(items: all);
    }

    /// <summary>Gets the id of the account that owns the library. It is the id of the library too.</summary>
    public Guid AccountId { get; }

    /// <summary>
    /// Gets the items that were added since the library was loaded, a parent before what stands under it.
    /// </summary>
    public IReadOnlyList<LibraryItem> AddedItems => _list.Added;

    /// <summary>Reads a list: the items of one kind under one parent, in their order.</summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">
    /// The id of the job for roles and of the role for bullets; nothing for contacts and jobs.
    /// </param>
    /// <returns>The items; none for an unknown parent.</returns>
    public IReadOnlyList<TItem> ListOf<TItem>(Guid? parentId)
            where TItem : LibraryItem
    {
        return _list.ListOf<TItem>(parentId: parentId);
    }

    /// <summary>Adds a job with its first role at the end of the jobs.</summary>
    /// <param name="jobSeed">The id and the time of creation of the job.</param>
    /// <param name="jobValues">The values of the job.</param>
    /// <param name="roleSeed">The id and the time of creation of the role.</param>
    /// <param name="roleValues">The values of the role.</param>
    /// <returns>The job, or why it was not added.</returns>
    public LibraryChangeResult AddJob(
            ItemSeed jobSeed,
            JobValues jobValues,
            ItemSeed roleSeed,
            RoleValues roleValues)
    {
        LibraryChangeOutcome room = _list.CheckRoom<Job>(parentId: null, newItems: ItemsOfANewJob);
        if (room is not LibraryChangeOutcome.Done)
        {
            return Refuse(outcome: room);
        }

        var job = new Job(
                seed: jobSeed,
                accountId: AccountId,
                position: _list.NextPosition<Job>(parentId: null),
                values: jobValues);
        LibraryChangeResult result = Add(item: job);
        Add(item: NewRole(seed: roleSeed, job: job, values: roleValues));
        return result;
    }

    /// <summary>Adds a role at the end of the roles of a job.</summary>
    /// <param name="jobId">The id of the job.</param>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="values">The values of the role.</param>
    /// <returns>The role, or why it was not added.</returns>
    public LibraryChangeResult AddRole(Guid jobId, ItemSeed seed, RoleValues values)
    {
        if (_list.Find<Job>(id: jobId) is not Job job)
        {
            return Refuse(outcome: LibraryChangeOutcome.NotFound);
        }

        LibraryChangeOutcome room = _list.CheckRoom<Role>(parentId: jobId, newItems: 1);
        return room is LibraryChangeOutcome.Done
                ? Add(item: NewRole(seed: seed, job: job, values: values))
                : Refuse(outcome: room);
    }

    /// <summary>Gives a job other values.</summary>
    /// <param name="id">The id of the job.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <returns>The job, or why it was not changed.</returns>
    public LibraryChangeResult EditJob(Guid id, int version, JobValues values)
    {
        return Edit<Job>(id: id, version: version, edit: job => job.Edit(values: values));
    }

    /// <summary>Gives a role other values.</summary>
    /// <param name="id">The id of the role.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <returns>The role, or why it was not changed.</returns>
    public LibraryChangeResult EditRole(Guid id, int version, RoleValues values)
    {
        return Edit<Role>(id: id, version: version, edit: role => role.Edit(values: values));
    }

    /// <summary>
    /// Deletes an item and everything under it: all of them are marked with one moment. The last role of a job is
    /// not deleted alone, because a job always has one.
    /// </summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <param name="id">The id of the item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="deletedAt">The moment of the deletion.</param>
    /// <returns>The marked item, or why it was not deleted.</returns>
    public LibraryChangeResult Delete<TItem>(Guid id, int version, DateTimeOffset deletedAt)
            where TItem : LibraryItem
    {
        if (_list.Find<TItem>(id: id) is not TItem item)
        {
            return Refuse(outcome: LibraryChangeOutcome.NotFound);
        }

        if (item.Version != version)
        {
            return Refuse(outcome: LibraryChangeOutcome.VersionChanged);
        }

        if (item is Role && _list.ListOf<Role>(parentId: item.ParentId).Count == 1)
        {
            return Refuse(outcome: LibraryChangeOutcome.LastRole);
        }

        _list.Delete(item: item, deletedAt: deletedAt);
        return Done(hasChanged: true, item: item);
    }

    /// <summary>
    /// Puts a list into another order. The ids must name exactly the items of the list. An order carries no version
    /// and raises none, because no text is lost by it.
    /// </summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">
    /// The id of the job for roles and of the role for bullets; nothing for contacts and jobs.
    /// </param>
    /// <param name="ids">The ids of the whole list in the new order, each once.</param>
    /// <returns>That the list has the order, or why it has not.</returns>
    public LibraryChangeResult Order<TItem>(Guid? parentId, IReadOnlyList<Guid> ids)
            where TItem : LibraryItem
    {
        IReadOnlyList<TItem> list = _list.ListOf<TItem>(parentId: parentId);
        HashSet<Guid> listed = [.. list.Select(selector: item => item.Id)];
        bool isParentMissing = parentId is Guid parent && _list.Find<LibraryItem>(id: parent) is null;
        if (isParentMissing || !ids.All(predicate: listed.Contains))
        {
            return Refuse(outcome: LibraryChangeOutcome.NotFound);
        }

        return ids.Count == list.Count && listed.SetEquals(other: ids)
                ? Done(hasChanged: LibraryList.Arrange(list: list, ids: ids), item: null)
                : Refuse(outcome: LibraryChangeOutcome.OrderChanged);
    }

    private const int ItemsOfANewJob = 2;

    private readonly LibraryList _list;

    private Role NewRole(ItemSeed seed, Job job, RoleValues values)
    {
        return new Role(
                seed: seed,
                job: job,
                position: _list.NextPosition<Role>(parentId: job.Id),
                values: values);
    }

    private LibraryChangeResult Add(LibraryItem item)
    {
        _list.Add(item: item);
        return Done(hasChanged: true, item: item);
    }

    private LibraryChangeResult Edit<TItem>(Guid id, int version, Func<TItem, bool> edit)
            where TItem : LibraryItem
    {
        if (_list.Find<TItem>(id: id) is not TItem item)
        {
            return Refuse(outcome: LibraryChangeOutcome.NotFound);
        }

        return item.Version == version
                ? Done(hasChanged: edit(item), item: item)
                : Refuse(outcome: LibraryChangeOutcome.VersionChanged);
    }

    private LibraryChangeResult Done(bool hasChanged, LibraryItem? item)
    {
        return new LibraryChangeResult(
                library: this,
                outcome: LibraryChangeOutcome.Done,
                hasChanged: hasChanged,
                item: item);
    }

    private LibraryChangeResult Refuse(LibraryChangeOutcome outcome)
    {
        return new LibraryChangeResult(library: this, outcome: outcome, hasChanged: false, item: null);
    }
}
