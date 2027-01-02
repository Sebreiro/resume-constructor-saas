using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the custom sections of a library. The caller names the account that owns it in each call.
/// </summary>
public interface ICustomSectionService
{
    /// <summary>Adds a custom section without items at the end of the custom sections. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="title">The title as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the custom section is stored.</param>
    /// <returns>A task whose result is the stored custom section, or why it was not added.</returns>
    Task<LibraryResultDto<CustomSectionDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            string? title,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a custom section another title. The title it already has is a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customSectionId">The id of the custom section.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="title">The title as the user typed it, which is required.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored custom section with its items, or why it was not changed.</returns>
    Task<LibraryResultDto<CustomSectionDto>> EditAsync(
            Guid accountId,
            Guid customSectionId,
            int version,
            string? title,
            CancellationToken cancellationToken);

    /// <summary>Deletes a custom section with its items.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customSectionId">The id of the custom section.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the custom section is deleted, or why it is not.</returns>
    Task<LibraryResultDto<CustomSectionDto>> DeleteAsync(
            Guid accountId,
            Guid customSectionId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the custom sections into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all custom sections in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<CustomSectionDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
