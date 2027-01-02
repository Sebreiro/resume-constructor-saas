using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// The one way from checked values to the store and back. Broken rules are told first, then the id of the library is
/// compared when the request names one, and only then is the store asked; it answers the rest: the account, the item
/// or its parent, and the version or the list.
/// <para>
/// The store can run a change several times, when another save came in between. So the seed of a new item is taken
/// from <see cref="NewSeed"/> before the change is asked for, and every try makes the same item.
/// </para>
/// <para>It writes no log line, so no name, no contact and no text of an item reaches a log through it.</para>
/// </summary>
internal sealed class LibraryChangeRunner
{
    /// <summary>Initializes a new instance of the <see cref="LibraryChangeRunner"/> class.</summary>
    /// <param name="store">The port that changes the library of an account.</param>
    /// <param name="timeProvider">The clock, which gives the ids and the times of creation of new items.</param>
    public LibraryChangeRunner(ILibraryStore store, TimeProvider timeProvider)
    {
        _store = store;
        _timeProvider = timeProvider;
    }

    /// <summary>Gives the result of a use case that refused its values.</summary>
    /// <typeparam name="T">The type of what the use case answers.</typeparam>
    /// <param name="errors">The broken rules, at least one.</param>
    /// <returns>The result.</returns>
    internal static LibraryResultDto<T> Invalid<T>(IReadOnlyList<LibraryFieldErrorDto> errors)
            where T : class
    {
        return new LibraryResultDto<T>(outcome: LibraryOutcome.Invalid, item: null, errors: errors);
    }

    /// <summary>Gives the result of a use case that ended with nothing to show.</summary>
    /// <typeparam name="T">The type of what the use case answers.</typeparam>
    /// <param name="outcome">How it ended.</param>
    /// <returns>The result.</returns>
    internal static LibraryResultDto<T> Ended<T>(LibraryOutcome outcome)
            where T : class
    {
        return new LibraryResultDto<T>(outcome: outcome, item: null, errors: []);
    }

    /// <summary>Makes the id and the time of creation of a new item from the clock.</summary>
    /// <returns>The seed, whose id is a version 7 Guid.</returns>
    internal ItemSeed NewSeed()
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: now), createdAt: now);
    }

    /// <summary>
    /// Adds an item that stands directly in the library. Broken rules are told before the id of the library is
    /// compared, and a refused request makes no id.
    /// </summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TValues">The type of its values.</typeparam>
    /// <typeparam name="TDto">The type of what the use case answers.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">The id of the library the request names.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="values">The checked values.</param>
    /// <param name="answer">Gives the stored item for the answer, read from the library after the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the added item, or why nothing was stored.</returns>
    internal async Task<LibraryResultDto<TDto>> AddAsync<TItem, TValues, TDto>(
            Guid accountId,
            Guid libraryId,
            ChangeAction action,
            Checked<TValues> values,
            Func<UserLibrary, TItem, TDto> answer,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TValues : RootValues<TItem>
            where TDto : class
    {
        if (values.Values is not TValues accepted)
        {
            return Refused<TValues, TDto>(values: values);
        }

        if (libraryId != accountId)
        {
            return Ended<TDto>(outcome: LibraryOutcome.NotFound);
        }

        ItemSeed seed = NewSeed();
        return await ChangeItemAsync(
                accountId: accountId,
                action: action,
                change: library => library.Add<TItem>(seed: seed, values: accepted),
                answer: answer,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Adds an item under another one. The library is the one of the account, so the request names only the parent.
    /// </summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TParent">The kind of the item it stands under.</typeparam>
    /// <typeparam name="TValues">The type of its values.</typeparam>
    /// <typeparam name="TDto">The type of what the use case answers.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="parentId">The id of the parent.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="values">The checked values.</param>
    /// <param name="answer">Gives the stored item for the answer, read from the library after the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the added item, or why nothing was stored.</returns>
    internal async Task<LibraryResultDto<TDto>> AddUnderAsync<TItem, TParent, TValues, TDto>(
            Guid accountId,
            Guid parentId,
            ChangeAction action,
            Checked<TValues> values,
            Func<UserLibrary, TItem, TDto> answer,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TParent : LibraryItem
            where TValues : ChildValues<TItem, TParent>
            where TDto : class
    {
        if (values.Values is not TValues accepted)
        {
            return Refused<TValues, TDto>(values: values);
        }

        ItemSeed seed = NewSeed();
        return await ChangeItemAsync(
                accountId: accountId,
                action: action,
                change: library => library.Add<TItem, TParent>(parentId: parentId, seed: seed, values: accepted),
                answer: answer,
                cancellationToken: cancellationToken);
    }

    /// <summary>Gives an item of any kind other values.</summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TValues">The type of its values.</typeparam>
    /// <typeparam name="TDto">The type of what the use case answers.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="id">The id of the item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="values">The checked values, all of them.</param>
    /// <param name="answer">Gives the stored item for the answer, read from the library after the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the edited item, or why nothing was stored.</returns>
    internal async Task<LibraryResultDto<TDto>> EditAsync<TItem, TValues, TDto>(
            Guid accountId,
            Guid id,
            int version,
            ChangeAction action,
            Checked<TValues> values,
            Func<UserLibrary, TItem, TDto> answer,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TValues : ItemValues<TItem>
            where TDto : class
    {
        if (values.Values is not TValues accepted)
        {
            return Refused<TValues, TDto>(values: values);
        }

        return await ChangeItemAsync(
                accountId: accountId,
                action: action,
                change: library => library.Edit<TItem>(id: id, version: version, values: accepted),
                answer: answer,
                cancellationToken: cancellationToken);
    }

    /// <summary>Adds or edits an item.</summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TDto">The type of what the use case answers.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="change">The change, which can run several times.</param>
    /// <param name="answer">Gives the stored item for the answer, read from the library after the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored item, or why nothing was stored.</returns>
    internal Task<LibraryResultDto<TDto>> ChangeItemAsync<TItem, TDto>(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, LibraryChangeResult> change,
            Func<UserLibrary, TItem, TDto> answer,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TDto : class
    {
        return ChangeAsync(
                accountId: accountId,
                action: action,
                change: (library, _) => change(library),
                answer: result => result.Item is TItem item ? answer(result.Library, item) : null,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deletes an item and everything under it. The moment of the deletion is the one the store gives to the save.
    /// </summary>
    /// <typeparam name="TItem">The kind of the item.</typeparam>
    /// <typeparam name="TDto">The type of what the other use cases of the kind answer.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="id">The id of the item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the item is deleted, or why it is not.</returns>
    internal Task<LibraryResultDto<TDto>> DeleteAsync<TItem, TDto>(
            Guid accountId,
            ChangeAction action,
            Guid id,
            int version,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TDto : class
    {
        return ChangeAsync<TDto>(
                accountId: accountId,
                action: action,
                change: (library, now) => library.Delete<TItem>(id: id, version: version, deletedAt: now),
                answer: _ => null,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Puts a list into another order, for every kind of item. The ids are checked before the store is asked: there
    /// is at least one, none stands twice, and there are not more than a list can hold.
    /// </summary>
    /// <typeparam name="TItem">The kind of the items.</typeparam>
    /// <typeparam name="TDto">The type of what the other use cases of the kind answer.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="parentId">The id of the item the list stands under, or nothing for a kind without a parent.</param>
    /// <param name="ids">The ids of the whole list in the new order.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the list has the order, or why it has not.</returns>
    internal async Task<LibraryResultDto<TDto>> ReorderAsync<TItem, TDto>(
            Guid accountId,
            ChangeAction action,
            Guid? parentId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
            where TItem : LibraryItem
            where TDto : class
    {
        if (CheckIds(ids: ids) is LibraryFieldErrorDto error)
        {
            return Invalid<TDto>(errors: [error]);
        }

        return await ChangeAsync<TDto>(
                accountId: accountId,
                action: action,
                change: (library, _) => library.Order<TItem>(parentId: parentId, ids: ids),
                answer: _ => null,
                cancellationToken: cancellationToken);
    }

    /// <summary>Changes the library of an account.</summary>
    /// <typeparam name="TDto">The type of what the use case answers.</typeparam>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="change">The change with the moment of the save; it can run several times.</param>
    /// <param name="answer">Gives what the use case answers for a change that is done.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the answer, or why nothing was stored.</returns>
    internal async Task<LibraryResultDto<TDto>> ChangeAsync<TDto>(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
            Func<LibraryChangeResult, TDto?> answer,
            CancellationToken cancellationToken)
            where TDto : class
    {
        LibraryChangeResult? result = await _store.ChangeAsync(
                accountId: accountId,
                action: action,
                change: change,
                cancellationToken: cancellationToken);
        if (result is null)
        {
            return Ended<TDto>(outcome: LibraryOutcome.AccountGone);
        }

        return result.Outcome is LibraryChangeOutcome.Done
                ? new LibraryResultDto<TDto>(outcome: LibraryOutcome.Done, item: answer(result), errors: [])
                : Ended<TDto>(outcome: OutcomeOf(outcome: result.Outcome));
    }

    private readonly ILibraryStore _store;
    private readonly TimeProvider _timeProvider;

    private static LibraryResultDto<TDto> Refused<TValues, TDto>(Checked<TValues> values)
            where TValues : class
            where TDto : class
    {
        return Invalid<TDto>(errors: LibraryFieldPaths.ErrorsOf(violations: values.Violations));
    }

    private static LibraryFieldErrorDto? CheckIds(IReadOnlyList<Guid> ids)
    {
        if (ids.Count > LibraryLimits.MaxItemsInList)
        {
            return new LibraryFieldErrorDto(
                    path: LibraryFieldPaths.Ids,
                    kind: FieldErrorKind.TooLong,
                    limit: LibraryLimits.MaxItemsInList);
        }

        bool isOrder = ids.Count > 0 && ids.Distinct().Count() == ids.Count;
        return isOrder
                ? null
                : new LibraryFieldErrorDto(path: LibraryFieldPaths.Ids, kind: FieldErrorKind.Invalid, limit: null);
    }

    private static LibraryOutcome OutcomeOf(LibraryChangeOutcome outcome)
    {
        return outcome switch
        {
            LibraryChangeOutcome.Done => LibraryOutcome.Done,
            LibraryChangeOutcome.NotFound => LibraryOutcome.NotFound,
            LibraryChangeOutcome.VersionChanged => LibraryOutcome.ItemChanged,
            LibraryChangeOutcome.OrderChanged => LibraryOutcome.OrderChanged,
            LibraryChangeOutcome.LastRole => LibraryOutcome.LastRole,
            LibraryChangeOutcome.ListFull => LibraryOutcome.ListFull,
            LibraryChangeOutcome.LibraryFull => LibraryOutcome.LibraryFull,
            LibraryChangeOutcome.Unknown => throw new ArgumentOutOfRangeException(paramName: nameof(outcome)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(outcome)),
        };
    }
}
