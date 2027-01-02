using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the roles of a job.</summary>
internal sealed class RoleService : IRoleService
{
    /// <summary>Initializes a new instance of the <see cref="RoleService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public RoleService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> AddAsync(
            Guid accountId,
            Guid jobId,
            RoleValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddUnderAsync<Role, Job, RoleValues, RoleDto>(
                accountId: accountId,
                parentId: jobId,
                action: ChangeAction.RoleAdded,
                values: Check(values: values),
                answer: LibraryMapping.RoleOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> EditAsync(
            Guid accountId,
            Guid roleId,
            int version,
            RoleValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Role, RoleValues, RoleDto>(
                accountId: accountId,
                id: roleId,
                version: version,
                action: ChangeAction.RoleEdited,
                values: Check(values: values),
                answer: LibraryMapping.RoleOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> DeleteAsync(
            Guid accountId,
            Guid roleId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Role, RoleDto>(
                accountId: accountId,
                action: ChangeAction.RoleDeleted,
                id: roleId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<RoleDto>> ReorderAsync(
            Guid accountId,
            Guid jobId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Role, RoleDto>(
                accountId: accountId,
                action: ChangeAction.RolesReordered,
                parentId: jobId,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<RoleValues> Check(RoleValuesDto values)
    {
        return RoleValues.Check(
                title: values.Title,
                start: values.Start,
                end: values.End,
                location: values.Location);
    }
}
