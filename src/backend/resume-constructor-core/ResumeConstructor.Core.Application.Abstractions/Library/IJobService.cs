using System;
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
}
