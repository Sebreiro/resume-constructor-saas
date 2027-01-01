using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the bullets of a role, of which only the shape exists.</summary>
internal sealed class BulletService : IBulletService
{
    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> AddAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<BulletDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> EditAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<BulletDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> DeleteAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<BulletDto>(outcome: LibraryOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> ReorderAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<BulletDto>(outcome: LibraryOutcome.Unknown));
    }
}
