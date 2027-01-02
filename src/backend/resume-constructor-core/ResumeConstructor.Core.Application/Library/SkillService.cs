using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the skills of a skill group.</summary>
internal sealed class SkillService : ISkillService
{
    /// <summary>Initializes a new instance of the <see cref="SkillService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public SkillService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillDto>> AddAsync(
            Guid accountId,
            Guid skillGroupId,
            string? name,
            CancellationToken cancellationToken)
    {
        return _runner.AddUnderAsync<Skill, SkillGroup, SkillValues, SkillDto>(
                accountId: accountId,
                parentId: skillGroupId,
                action: ChangeAction.SkillAdded,
                values: SkillValues.Check(name: name),
                answer: (_, skill) => GroupedItemMapping.SkillOf(skill: skill),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillDto>> EditAsync(
            Guid accountId,
            Guid skillId,
            int version,
            string? name,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Skill, SkillValues, SkillDto>(
                accountId: accountId,
                id: skillId,
                version: version,
                action: ChangeAction.SkillEdited,
                values: SkillValues.Check(name: name),
                answer: (_, skill) => GroupedItemMapping.SkillOf(skill: skill),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillDto>> DeleteAsync(
            Guid accountId,
            Guid skillId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Skill, SkillDto>(
                accountId: accountId,
                action: ChangeAction.SkillDeleted,
                id: skillId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SkillDto>> ReorderAsync(
            Guid accountId,
            Guid skillGroupId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Skill, SkillDto>(
                accountId: accountId,
                action: ChangeAction.SkillsReordered,
                parentId: skillGroupId,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;
}
