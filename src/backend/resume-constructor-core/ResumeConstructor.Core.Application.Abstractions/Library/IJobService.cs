using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The use cases of the jobs of a library. The caller names the account that owns it in each call.</summary>
public interface IJobService
{
    /// <summary>
    /// Adds a job with its first role at the end of the jobs, in one save. The ids of both are made here.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="job">The values of the job.</param>
    /// <param name="role">The values of its first role. The path of a broken one starts with <c>role.</c>.</param>
    /// <param name="cancellationToken">A token that cancels the call before the job is stored.</param>
    /// <returns>A task whose result is the stored job with its role, or why it was not added.</returns>
    Task<LibraryResultDto<JobDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            JobValuesDto job,
            RoleValuesDto role,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a job other values. Its roles stay as they are. The values it already has are a success that stores
    /// nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="jobId">The id of the job.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored job with everything under it, or why it was not changed.</returns>
    Task<LibraryResultDto<JobDto>> EditAsync(
            Guid accountId,
            Guid jobId,
            int version,
            JobValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a job with its roles and their bullets.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="jobId">The id of the job.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the job is deleted, or why it is not.</returns>
    Task<LibraryResultDto<JobDto>> DeleteAsync(
            Guid accountId,
            Guid jobId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the jobs into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all jobs in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the jobs have the order, or why they have not.</returns>
    Task<LibraryResultDto<JobDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
