using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the education entries of a library. The caller names the account that owns it in each call.
/// </summary>
public interface IEducationService
{
    /// <summary>Adds an education entry at the end of the education entries. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the education entry.</param>
    /// <param name="cancellationToken">A token that cancels the call before the education entry is stored.</param>
    /// <returns>A task whose result is the stored education entry, or why it was not added.</returns>
    Task<LibraryResultDto<EducationDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            EducationValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives an education entry other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="educationId">The id of the education entry.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored education entry, or why it was not changed.</returns>
    Task<LibraryResultDto<EducationDto>> EditAsync(
            Guid accountId,
            Guid educationId,
            int version,
            EducationValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes an education entry.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="educationId">The id of the education entry.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the education entry is deleted, or why it is not.</returns>
    Task<LibraryResultDto<EducationDto>> DeleteAsync(
            Guid accountId,
            Guid educationId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the education entries into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all education entries in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<EducationDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
