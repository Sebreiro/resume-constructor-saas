using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the bullets of a role.</summary>
internal sealed class BulletService : IBulletService
{
    /// <summary>Initializes a new instance of the <see cref="BulletService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public BulletService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> AddAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        return _runner.AddUnderAsync<Bullet, Role, BulletValues, BulletDto>(
                accountId: accountId,
                parentId: roleId,
                action: ChangeAction.BulletAdded,
                values: Check(runs: runs),
                answer: (_, bullet) => LibraryMapping.BulletOf(bullet: bullet),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> EditAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Bullet, BulletValues, BulletDto>(
                accountId: accountId,
                id: bulletId,
                version: version,
                action: ChangeAction.BulletEdited,
                values: Check(runs: runs),
                answer: (_, bullet) => LibraryMapping.BulletOf(bullet: bullet),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> DeleteAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Bullet, BulletDto>(
                accountId: accountId,
                action: ChangeAction.BulletDeleted,
                id: bulletId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> ReorderAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Bullet, BulletDto>(
                accountId: accountId,
                action: ChangeAction.BulletsReordered,
                parentId: roleId,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<BulletValues> Check(IReadOnlyList<TextRunDto?>? runs)
    {
        return BulletValues.Check(runs: TextRunMapping.RunsOf(runs: runs));
    }
}
