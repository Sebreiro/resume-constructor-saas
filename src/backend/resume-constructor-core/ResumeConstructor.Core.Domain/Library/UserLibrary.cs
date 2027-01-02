using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Text;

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
    /// The id of the job for roles and of the role for bullets; nothing for contacts and jobs.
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
        AddRole(jobId: jobSeed.Id, seed: roleSeed, values: roleValues);
        return result;
    }

    /// <summary>Adds a role at the end of the roles of a job.</summary>
    /// <param name="jobId">The id of the job.</param>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="values">The values of the role.</param>
    /// <returns>The role, or why it was not added.</returns>
    public LibraryChangeResult AddRole(Guid jobId, ItemSeed seed, RoleValues values)
    {
        return _list.Find<Job>(id: jobId) is Job job
                ? AddTo(
                        parentId: jobId,
                        make: position => new Role(seed: seed, job: job, position: position, values: values))
                : Refuse(outcome: LibraryChangeOutcome.NotFound);
    }

    /// <summary>Adds a bullet at the end of the bullets of a role.</summary>
    /// <param name="roleId">The id of the role.</param>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="text">The text of the bullet.</param>
    /// <returns>The bullet, or why it was not added.</returns>
    public LibraryChangeResult AddBullet(Guid roleId, ItemSeed seed, FormattedText text)
    {
        return _list.Find<Role>(id: roleId) is Role role
                ? AddTo(
                        parentId: roleId,
                        make: position => new Bullet(seed: seed, role: role, position: position, text: text))
                : Refuse(outcome: LibraryChangeOutcome.NotFound);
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
        return Edit<TItem>(id: id, version: version, edit: values.ApplyTo);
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

    /// <summary>Gives a bullet another text.</summary>
    /// <param name="id">The id of the bullet.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="text">The text, as a whole.</param>
    /// <returns>The bullet, or why it was not changed.</returns>
    public LibraryChangeResult EditBullet(Guid id, int version, FormattedText text)
    {
        return Edit<Bullet>(id: id, version: version, edit: bullet => bullet.Edit(text: text));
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
