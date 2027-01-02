using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Abstractions.Library;

/// <summary>
/// Reads and changes the library of one account. The caller names the owner in each call, and no member reads or
/// writes anything of another account. An account that never saved anything has an empty library.
/// </summary>
public interface ILibraryStore
{
    /// <summary>Reads the whole library of an account: the profile and every item that is not deleted.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the library, or nothing when no account has the id.</returns>
    Task<UserLibrary?> ReadAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the library of an account. The store reads the library, hands it to the change function, and stores
    /// what the function changed together with the record of the change, or nothing at all. When another save of the
    /// library came in between, the store reads it again and runs the function again, so the function can run
    /// several times: it has no effect outside the library it is given, and it makes no id and no time of its own.
    /// A refused change stores nothing. A change that changed nothing stores nothing either, no record of it, and
    /// still answers <see cref="LibraryChangeOutcome.Done"/>.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="action">What the user does, as the record of the change names it.</param>
    /// <param name="change">
    /// The change. It is given the library and the moment of the save, which is the time of a deletion and of the
    /// record, and it answers the result of the one change it made on the library.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>
    /// A task whose result is the one of the last run of the function, or nothing when no account has the id.
    /// </returns>
    Task<LibraryChangeResult?> ChangeAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
            CancellationToken cancellationToken);
}
