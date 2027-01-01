using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the contacts of a library. The caller names the account that owns it in each call.
/// </summary>
public interface IContactService
{
    /// <summary>Adds a contact at the end of the contacts. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the contact.</param>
    /// <param name="cancellationToken">A token that cancels the call before the contact is stored.</param>
    /// <returns>A task whose result is the stored contact, or why it was not added.</returns>
    Task<LibraryResultDto<ContactDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ContactValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Gives a contact other values. The values it already has are a success that stores nothing.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="contactId">The id of the contact.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored contact, or why it was not changed.</returns>
    Task<LibraryResultDto<ContactDto>> EditAsync(
            Guid accountId,
            Guid contactId,
            int version,
            ContactValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a contact.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="contactId">The id of the contact.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the contact is deleted, or why it is not.</returns>
    Task<LibraryResultDto<ContactDto>> DeleteAsync(
            Guid accountId,
            Guid contactId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the contacts into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all contacts in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the contacts have the order, or why they have not.</returns>
    Task<LibraryResultDto<ContactDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
