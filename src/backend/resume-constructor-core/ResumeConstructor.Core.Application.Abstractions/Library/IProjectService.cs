using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the projects of a library. The caller names the account that owns it in each call.
/// </summary>
public interface IProjectService
{
    /// <summary>Adds a project at the end of the projects. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the project.</param>
    /// <param name="cancellationToken">A token that cancels the call before the project is stored.</param>
    /// <returns>A task whose result is the stored project, or why it was not added.</returns>
    Task<LibraryResultDto<ProjectDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ProjectValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a project other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="projectId">The id of the project.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored project, or why it was not changed.</returns>
    Task<LibraryResultDto<ProjectDto>> EditAsync(
            Guid accountId,
            Guid projectId,
            int version,
            ProjectValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a project.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="projectId">The id of the project.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the project is deleted, or why it is not.</returns>
    Task<LibraryResultDto<ProjectDto>> DeleteAsync(
            Guid accountId,
            Guid projectId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the projects into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all projects in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<ProjectDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
