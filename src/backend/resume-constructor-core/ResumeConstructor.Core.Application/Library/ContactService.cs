using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the contacts of a library, of which only the shape exists.</summary>
internal sealed class ContactService : IContactService
{
    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        return NotBuilt();
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> EditAsync(
            Guid accountId,
            Guid contactId,
            int version,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        return NotBuilt();
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> DeleteAsync(
            Guid accountId,
            Guid contactId,
            int version,
            CancellationToken cancellationToken)
    {
        return NotBuilt();
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return NotBuilt();
    }

    private static Task<LibraryResultDto<ContactDto>> NotBuilt()
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<ContactDto>(outcome: LibraryOutcome.Unknown));
    }
}
