using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the bullets of a role. The caller names the account that owns the library in each call.
/// </summary>
public interface IBulletService
{
    /// <summary>Adds a bullet at the end of the bullets of a role. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="roleId">The id of the role.</param>
    /// <param name="runs">
    /// The runs of the text as the user typed them. No list and an empty one are a missing text, and a run that is
    /// nothing is a wrong one.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the bullet is stored.</param>
    /// <returns>A task whose result is the stored bullet, or why it was not added.</returns>
    Task<LibraryResultDto<BulletDto>> AddAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a bullet another text. The text it already has is a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="bulletId">The id of the bullet.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="runs">
    /// The runs of the text as the user typed them. No list and an empty one are a missing text, and a run that is
    /// nothing is a wrong one.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored bullet, or why it was not changed.</returns>
    Task<LibraryResultDto<BulletDto>> EditAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken);

    /// <summary>Deletes a bullet.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="bulletId">The id of the bullet.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the bullet is deleted, or why it is not.</returns>
    Task<LibraryResultDto<BulletDto>> DeleteAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the bullets of a role into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="roleId">The id of the role the bullets stand under.</param>
    /// <param name="ids">The ids of all these bullets in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the bullets have the order, or why they have not.</returns>
    Task<LibraryResultDto<BulletDto>> ReorderAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
