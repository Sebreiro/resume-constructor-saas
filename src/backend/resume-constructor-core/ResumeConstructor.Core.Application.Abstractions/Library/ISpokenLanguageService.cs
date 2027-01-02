using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the spoken languages of a library. The caller names the account that owns it in each call.
/// </summary>
public interface ISpokenLanguageService
{
    /// <summary>Adds a spoken language at the end of the spoken languages. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the spoken language.</param>
    /// <param name="cancellationToken">A token that cancels the call before the spoken language is stored.</param>
    /// <returns>A task whose result is the stored spoken language, or why it was not added.</returns>
    Task<LibraryResultDto<SpokenLanguageDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            SpokenLanguageValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a spoken language other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="spokenLanguageId">The id of the spoken language.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored spoken language, or why it was not changed.</returns>
    Task<LibraryResultDto<SpokenLanguageDto>> EditAsync(
            Guid accountId,
            Guid spokenLanguageId,
            int version,
            SpokenLanguageValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a spoken language.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="spokenLanguageId">The id of the spoken language.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the spoken language is deleted, or why it is not.</returns>
    Task<LibraryResultDto<SpokenLanguageDto>> DeleteAsync(
            Guid accountId,
            Guid spokenLanguageId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the spoken languages into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all spoken languages in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<SpokenLanguageDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
