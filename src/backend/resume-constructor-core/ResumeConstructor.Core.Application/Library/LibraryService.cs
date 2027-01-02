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
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public LibraryService(ILibraryStore store, LibraryChangeRunner runner)
    {
        _store = store;
        _runner = runner;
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
    public async Task<LibraryResultDto<ProfileDto>> SaveProfileAsync(
            Guid accountId,
            Guid libraryId,
            int? version,
            ProfileValuesDto values,
            CancellationToken cancellationToken)
    {
        Checked<ProfileValues> profile = ProfileValues.Check(fullName: values.FullName, location: values.Location);
        if (profile.Values is not ProfileValues profileValues)
        {
            return LibraryChangeRunner.Invalid<ProfileDto>(
                    errors: LibraryFieldPaths.ErrorsOf(violations: profile.Violations));
        }

        if (libraryId != accountId)
        {
            return LibraryChangeRunner.Ended<ProfileDto>(outcome: LibraryOutcome.NotFound);
        }

        return await _runner.ChangeAsync(
                accountId: accountId,
                action: ChangeAction.ProfileSaved,
                change: (library, _) => library.SaveProfile(version: version, values: profileValues),
                answer: result => LibraryMapping.ProfileOf(library: result.Library),
                cancellationToken: cancellationToken);
    }

    private readonly ILibraryStore _store;
    private readonly LibraryChangeRunner _runner;
}
