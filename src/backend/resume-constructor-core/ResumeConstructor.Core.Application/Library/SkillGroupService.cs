using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the skill groups of a library.</summary>
internal sealed class SkillGroupService : ISkillGroupService
{
    /// <summary>Initializes a new instance of the <see cref="SkillGroupService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public SkillGroupService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillGroupDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            string? name,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<SkillGroup, SkillGroupValues, SkillGroupDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.SkillGroupAdded,
                values: SkillGroupValues.Check(name: name),
                answer: GroupedItemMapping.SkillGroupOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillGroupDto>> EditAsync(
            Guid accountId,
            Guid skillGroupId,
            int version,
            string? name,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<SkillGroup, SkillGroupValues, SkillGroupDto>(
                accountId: accountId,
                id: skillGroupId,
                version: version,
                action: ChangeAction.SkillGroupEdited,
                values: SkillGroupValues.Check(name: name),
                answer: GroupedItemMapping.SkillGroupOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillGroupDto>> DeleteAsync(
            Guid accountId,
            Guid skillGroupId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<SkillGroup, SkillGroupDto>(
                accountId: accountId,
                action: ChangeAction.SkillGroupDeleted,
                id: skillGroupId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillGroupDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<SkillGroup, SkillGroupDto>(
                accountId: accountId,
                action: ChangeAction.SkillGroupsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;
}
