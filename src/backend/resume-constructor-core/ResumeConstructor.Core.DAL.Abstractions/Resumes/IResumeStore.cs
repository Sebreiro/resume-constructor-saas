using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Abstractions.Resumes;

/// <summary>
/// Reads and changes the resumes of one account. The caller names the owner in each call, and no member reads or
/// writes anything of another account. A resume of another account and a deleted one are answered as one that does not
/// exist, and no member changes the library.
/// </summary>
public interface IResumeStore
{
    /// <summary>
    /// Reads the resumes of an account that are not deleted, without what they say about the library. The newest comes
    /// first, by the moment it was made; of two that were made at the same moment the one with the greater id comes
    /// first, in every read.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resumes.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the resumes, or nothing when no account has the id.</returns>
    Task<IReadOnlyList<Resume>?> ListAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Reads one resume with its rows.</summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the resume, or nothing when the account has no such resume.</returns>
    Task<StoredResume?> ReadAsync(Guid accountId, Guid resumeId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a resume. The store counts the resumes of the account that are not deleted, hands the number to the
    /// function, and stores the resume it made together with the record of the change, or nothing at all. The record
    /// has the action <see cref="ChangeAction.ResumeCreated"/>, and the resume the revision 1. When the save was beaten
    /// by another one, the store counts again and runs the function again, so the function can run several times: it
    /// has no effect outside its answer, and it makes no id and no time of its own. A refusal stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="create">
    /// The creation. It is given the number of resumes and the moment of the save, which is the time of the creation
    /// and of the record.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the resume is stored.</param>
    /// <returns>
    /// A task whose result is the one of the last run of the function with the stored resume, or nothing when no
    /// account has the id.
    /// </returns>
    Task<ResumeStoreResult?> CreateAsync(
            Guid accountId,
            Func<int, DateTimeOffset, ResumeChangeResult> create,
            CancellationToken cancellationToken);

    /// <summary>
    /// Changes a resume. The store reads the resume with its rows and the outline of the library, hands it to the
    /// change function, and stores what the function changed together with the record of the change, or nothing at all.
    /// When another save of the resume came in between, the store reads it again and runs the function again, so the
    /// function can run several times: it has no effect outside the resume it is given, and it makes no id and no time
    /// of its own. A refused change stores nothing. A change that changed nothing stores nothing either, no record of
    /// it, and still answers <see cref="ResumeChangeOutcome.Done"/> with the revision the resume had.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="action">What the user does, as the record of the change names it.</param>
    /// <param name="change">
    /// The change. It is given the resume and the moment of the save, which is the time of a deletion and of the
    /// record, and it answers the result of the one change it made on the resume.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>
    /// A task whose result is the one of the last run of the function with the stored resume. It is
    /// <see cref="ResumeChangeOutcome.NotFound"/> without a run when the account has no such resume, and nothing when
    /// no account has the id.
    /// </returns>
    Task<ResumeStoreResult?> ChangeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<UserResume, DateTimeOffset, ResumeChangeResult> change,
            CancellationToken cancellationToken);
}
