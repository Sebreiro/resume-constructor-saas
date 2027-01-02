using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the skills of a skill group. The caller names the account that owns the library in each call.
/// </summary>
public interface ISkillService
{
    /// <summary>Adds a skill at the end of the skills of a skill group. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillGroupId">The id of the skill group.</param>
    /// <param name="name">The name as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the skill is stored.</param>
    /// <returns>A task whose result is the stored skill, or why it was not added.</returns>
    Task<LibraryResultDto<SkillDto>> AddAsync(
            Guid accountId,
            Guid skillGroupId,
            string? name,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a skill another name. The name it already has is a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillId">The id of the skill.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="name">The name as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored skill, or why it was not changed.</returns>
    Task<LibraryResultDto<SkillDto>> EditAsync(
            Guid accountId,
            Guid skillId,
            int version,
            string? name,
            CancellationToken cancellationToken);

    /// <summary>Deletes a skill. The last one can be deleted too: a skill group may be empty.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillId">The id of the skill.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the skill is deleted, or why it is not.</returns>
    Task<LibraryResultDto<SkillDto>> DeleteAsync(
            Guid accountId,
            Guid skillId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the skills of a skill group into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="skillGroupId">The id of the skill group the skills stand under.</param>
    /// <param name="ids">The ids of all these skills in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<SkillDto>> ReorderAsync(
            Guid accountId,
            Guid skillGroupId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
