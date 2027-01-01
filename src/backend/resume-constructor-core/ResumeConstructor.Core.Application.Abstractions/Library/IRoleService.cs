using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the roles of a job. The caller names the account that owns the library in each call.
/// </summary>
public interface IRoleService
{
    /// <summary>Adds a role at the end of the roles of a job. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="jobId">The id of the job.</param>
    /// <param name="values">The values of the role.</param>
    /// <param name="cancellationToken">A token that cancels the call before the role is stored.</param>
    /// <returns>A task whose result is the stored role, or why it was not added.</returns>
    Task<LibraryResultDto<RoleDto>> AddAsync(
            Guid accountId,
            Guid jobId,
            RoleValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a role other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="roleId">The id of the role.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored role with everything under it, or why it was not changed.</returns>
    Task<LibraryResultDto<RoleDto>> EditAsync(
            Guid accountId,
            Guid roleId,
            int version,
            RoleValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a role with its bullets. The only role of a job stays, as a job always has one.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="roleId">The id of the role.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the role is deleted, or why it is not.</returns>
    Task<LibraryResultDto<RoleDto>> DeleteAsync(
            Guid accountId,
            Guid roleId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the roles of a job into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="jobId">The id of the job the roles stand under.</param>
    /// <param name="ids">The ids of all these roles in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the roles have the order, or why they have not.</returns>
    Task<LibraryResultDto<RoleDto>> ReorderAsync(
            Guid accountId,
            Guid jobId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
