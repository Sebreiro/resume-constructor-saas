using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>
/// The use cases of the resumes of an account. The caller names the account in each call. A resume that never existed,
/// a deleted one and one of another account all end as <see cref="LibraryOutcome.NotFound"/>. The outcomes and the
/// result are the ones of the library, which speak here of a resume in place of an item.
/// </summary>
public interface IResumeService
{
    /// <summary>Reads the resumes of an account, the newest first.</summary>
    /// <param name="accountId">The id of the account that owns the resumes.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is the list, which may be empty, or <see cref="LibraryOutcome.AccountGone"/>.
    /// </returns>
    Task<LibraryResultDto<ResumeListDto>> ListAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Reads one resume with all it says about the library.</summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the stored resume, or that the account has none with this id.</returns>
    Task<LibraryResultDto<ResumeDto>> ReadAsync(Guid accountId, Guid resumeId, CancellationToken cancellationToken);

    /// <summary>Makes a resume that says nothing about any item yet. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="name">The name as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the resume is stored.</param>
    /// <returns>
    /// A task whose result is the stored resume, or why it was not made. An account with as many resumes as it can have
    /// ends as <see cref="LibraryOutcome.ListFull"/>.
    /// </returns>
    Task<LibraryResultDto<ResumeDto>> CreateAsync(
            Guid accountId,
            Guid libraryId,
            string? name,
            CancellationToken cancellationToken);

    /// <summary>
    /// Puts items of the library in, or leaves them out. Every item it does not name stays as it is. It names a state,
    /// so the same call again changes nothing. Whether the parents of an item are in is not asked.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="isShown">True to put the items in, false to leave them out.</param>
    /// <param name="itemIds">The ids of the items: at least one, at most 500 and none twice.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>
    /// A task whose result is the whole stored resume, or why it was not changed. One item that is not in the library
    /// ends it as <see cref="LibraryOutcome.NotFound"/>, and no other item is changed then.
    /// </returns>
    Task<LibraryResultDto<ResumeDto>> ShowItemsAsync(
            Guid accountId,
            Guid resumeId,
            bool isShown,
            IReadOnlyList<Guid> itemIds,
            CancellationToken cancellationToken);
}
