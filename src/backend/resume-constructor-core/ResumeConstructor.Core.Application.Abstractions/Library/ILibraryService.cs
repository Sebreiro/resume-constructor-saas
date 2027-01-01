using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The use cases of a library as a whole. The caller names the account that owns it in each call.</summary>
public interface ILibraryService
{
    /// <summary>Reads the whole library of an account. An account that saved nothing yet has an empty one.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is <see cref="LibraryOutcome.Done"/> with the library, or
    /// <see cref="LibraryOutcome.AccountGone"/>.
    /// </returns>
    Task<LibraryResultDto<LibraryDto>> ReadAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the profile of an account. The first save makes it. The values it already has are a success that stores
    /// nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="version">
    /// The version the user saw, or nothing when there was no profile. A profile that was made or changed meanwhile
    /// ends the save as <see cref="LibraryOutcome.ItemChanged"/>.
    /// </param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the profile is stored.</param>
    /// <returns>A task whose result is the stored profile, or why it was not saved.</returns>
    Task<LibraryResultDto<ProfileDto>> SaveProfileAsync(
            Guid accountId,
            Guid libraryId,
            int? version,
            ProfileValuesDto values,
            CancellationToken cancellationToken);
}
