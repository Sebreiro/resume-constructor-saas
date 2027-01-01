using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the roles of a job, of which only the shape exists.</summary>
internal sealed class RoleService : IRoleService
{
    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> AddAsync(
            Guid accountId,
            Guid jobId,
            RoleValuesDto values,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<RoleDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> EditAsync(
            Guid accountId,
            Guid roleId,
            int version,
            RoleValuesDto values,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<RoleDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> DeleteAsync(
            Guid accountId,
            Guid roleId,
            int version,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<RoleDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> ReorderAsync(
            Guid accountId,
            Guid jobId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<RoleDto>(outcome: LibraryOutcome.Unknown));
    }
}
