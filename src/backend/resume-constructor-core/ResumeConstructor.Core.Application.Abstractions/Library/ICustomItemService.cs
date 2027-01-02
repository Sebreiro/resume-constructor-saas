using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the custom items of a custom section. The caller names the account that owns the library in each
/// call.
/// </summary>
public interface ICustomItemService
{
    /// <summary>Adds a custom item at the end of the custom items of a custom section. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customSectionId">The id of the custom section.</param>
    /// <param name="values">The values of the custom item.</param>
    /// <param name="cancellationToken">A token that cancels the call before the custom item is stored.</param>
    /// <returns>A task whose result is the stored custom item, or why it was not added.</returns>
    Task<LibraryResultDto<CustomItemDto>> AddAsync(
            Guid accountId,
            Guid customSectionId,
            CustomItemValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a custom item other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customItemId">The id of the custom item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored custom item, or why it was not changed.</returns>
    Task<LibraryResultDto<CustomItemDto>> EditAsync(
            Guid accountId,
            Guid customItemId,
            int version,
            CustomItemValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a custom item. The last one can be deleted too: a custom section may be empty.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customItemId">The id of the custom item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the custom item is deleted, or why it is not.</returns>
    Task<LibraryResultDto<CustomItemDto>> DeleteAsync(
            Guid accountId,
            Guid customItemId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the custom items of a custom section into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="customSectionId">The id of the custom section the custom items stand under.</param>
    /// <param name="ids">The ids of all these custom items in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<CustomItemDto>> ReorderAsync(
            Guid accountId,
            Guid customSectionId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
