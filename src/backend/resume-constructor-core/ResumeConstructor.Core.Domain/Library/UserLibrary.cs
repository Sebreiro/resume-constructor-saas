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
    /// <param name="profile">The profile of the account, or nothing when it has none yet.</param>
    /// <param name="items">The items of the account that are not deleted, in any order.</param>
    /// <exception cref="ArgumentException">
    /// The profile or an item belongs to another account, or an item is deleted.
    /// </exception>
    public UserLibrary(Guid accountId, Profile? profile, IEnumerable<LibraryItem> items)
    {
        if (profile is not null && profile.AccountId != accountId)
        {
            throw new ArgumentException(
                    message: "A library holds only the profile of its account.",
                    paramName: nameof(profile));
        }

        LibraryItem[] all = [.. items];
        if (all.Any(predicate: item => item.AccountId != accountId || item.DeletedAt is not null))
        {
            throw new ArgumentException(
                    message: "A library holds only the items of its account that are not deleted.",
                    paramName: nameof(items));
        }

        AccountId = accountId;
        Profile = profile;
        _list = new LibraryList(items: all);
    }

    /// <summary>Gets the id of the account that owns the library. It is the id of the library too.</summary>
    public Guid AccountId { get; }

    /// <summary>Gets the profile, or nothing when none was saved yet.</summary>
    public Profile? Profile { get; private set; }

    /// <summary>
    /// Gets the items that were added since the library was loaded, a parent before what stands under it.
    /// </summary>
    public IReadOnlyList<LibraryItem> AddedItems => _list.Added;

    /// <summary>Reads a list: the items of one kind under one parent, in their order.</summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <param name="parentId">
    /// The id of the item the list stands under, or nothing for a kind that stands directly in the library.
    /// </param>
    /// <returns>The items; none for an unknown parent.</returns>
    public IReadOnlyList<TItem> ListOf<TItem>(Guid? parentId)
            where TItem : LibraryItem
    {
        return _list.ListOf<TItem>(parentId: parentId);
    }

    /// <summary>
    /// Saves the profile. The first save makes it and names no version, because the user saw none. A profile that
    /// exists is changed only when its version is named, so one that was made meanwhile is never written over.
    /// </summary>
    /// <param name="version">The version the user saw, or nothing when there was no profile.</param>
    /// <param name="values">The values, all of them.</param>
    /// <returns>That the profile has the values, or why it has not.</returns>
    public LibraryChangeResult SaveProfile(int? version, ProfileValues values)
    {
        if (version != Profile?.Version)
        {
            return Refuse(outcome: LibraryChangeOutcome.VersionChanged);
        }

        if (Profile is not null)
        {
            return Done(hasChanged: Profile.Edit(values: values), item: null);
        }

        Profile = new Profile(accountId: AccountId, values: values);
        return Done(hasChanged: true, item: null);
    }

    /// <summary>Adds an item that stands directly in the library at the end of the items of its kind.</summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="values">The values of the item.</param>
    /// <returns>The item, or why it was not added.</returns>
    public LibraryChangeResult Add<TItem>(ItemSeed seed, RootValues<TItem> values)
            where TItem : LibraryItem
    {
        return AddTo(
                parentId: null,
                make: position => values.Make(seed: seed, accountId: AccountId, position: position));
    }

    /// <summary>
    /// Adds an item at the end of the items of its kind under its parent. The parent is looked up before the room is
    /// counted: an id that no item has, or one of another kind, is not found, also in a full library.
    /// </summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TParent">The kind of the item it stands under.</typeparam>
    /// <param name="parentId">The id of the parent.</param>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="values">The values of the item.</param>
    /// <returns>The item, or why it was not added.</returns>
    public LibraryChangeResult Add<TItem, TParent>(Guid parentId, ItemSeed seed, ChildValues<TItem, TParent> values)
            where TItem : LibraryItem
            where TParent : LibraryItem
    {
        return _list.Find<TParent>(id: parentId) is TParent parent
                ? AddTo(
                        parentId: parentId,
                        make: position => values.Make(seed: seed, parent: parent, position: position))
                : Refuse(outcome: LibraryChangeOutcome.NotFound);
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

        LibraryChangeResult result = AddTo(
                parentId: null,
                make: position => new Job(
                        seed: jobSeed,
                        accountId: AccountId,
                        position: position,
                        values: jobValues));
        Add(parentId: jobSeed.Id, seed: roleSeed, values: roleValues);
        return result;
    }

    /// <summary>Gives an item other values.</summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <param name="id">The id of the item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <returns>The item, or why it was not changed.</returns>
    public LibraryChangeResult Edit<TItem>(Guid id, int version, ItemValues<TItem> values)
            where TItem : LibraryItem
    {
        if (_list.Find<TItem>(id: id) is not TItem item)
        {
            return Refuse(outcome: LibraryChangeOutcome.NotFound);
        }

        return item.Version == version
                ? Done(hasChanged: values.ApplyTo(item: item), item: item)
                : Refuse(outcome: LibraryChangeOutcome.VersionChanged);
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
    /// The id of the item the list stands under, or nothing for a kind that stands directly in the library.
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

    private LibraryChangeResult AddTo<TItem>(Guid? parentId, Func<int, TItem> make)
            where TItem : LibraryItem
    {
        LibraryChangeOutcome room = _list.CheckRoom<TItem>(parentId: parentId, newItems: 1);
        if (room is not LibraryChangeOutcome.Done)
        {
            return Refuse(outcome: room);
        }

        TItem item = make(_list.NextPosition<TItem>(parentId: parentId));
        _list.Add(item: item);
        return Done(hasChanged: true, item: item);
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
