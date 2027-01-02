using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the skill groups of a library. The caller names the account that owns it in each call.
/// </summary>
public interface ISkillGroupService
{
    /// <summary>Adds a skill group without skills at the end of the skill groups. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="name">The name as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the skill group is stored.</param>
    /// <returns>A task whose result is the stored skill group, or why it was not added.</returns>
    Task<LibraryResultDto<SkillGroupDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            string? name,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a skill group another name. The name it already has is a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillGroupId">The id of the skill group.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="name">The name as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored skill group with its skills, or why it was not changed.</returns>
    Task<LibraryResultDto<SkillGroupDto>> EditAsync(
            Guid accountId,
            Guid skillGroupId,
            int version,
            string? name,
            CancellationToken cancellationToken);

    /// <summary>Deletes a skill group with its skills.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillGroupId">The id of the skill group.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the skill group is deleted, or why it is not.</returns>
    Task<LibraryResultDto<SkillGroupDto>> DeleteAsync(
            Guid accountId,
            Guid skillGroupId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the skill groups into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all skill groups in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<SkillGroupDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
