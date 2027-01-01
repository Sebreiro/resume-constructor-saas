using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of a library as a whole.</summary>
internal sealed class LibraryService : ILibraryService
{
    /// <summary>Initializes a new instance of the <see cref="LibraryService"/> class.</summary>
    /// <param name="store">The port that reads the library of an account.</param>
    public LibraryService(ILibraryStore store)
    {
        _store = store;
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<LibraryDto>> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        UserLibrary? library = await _store.ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        return library is null
                ? LibraryChangeRunner.Ended<LibraryDto>(outcome: LibraryOutcome.AccountGone)
                : new LibraryResultDto<LibraryDto>(
                        outcome: LibraryOutcome.Done,
                        item: LibraryMapping.LibraryOf(library: library),
                        errors: []);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ProfileDto>> SaveProfileAsync(
            Guid accountId,
            Guid libraryId,
            int? version,
            ProfileValuesDto values,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LibraryChangeRunner.Ended<ProfileDto>(outcome: LibraryOutcome.Unknown));
    }

    private readonly ILibraryStore _store;
}
