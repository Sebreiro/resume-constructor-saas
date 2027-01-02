using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the contacts of a library.</summary>
internal sealed class ContactService : IContactService
{
    /// <summary>Initializes a new instance of the <see cref="ContactService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public ContactService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<Contact, ContactValues, ContactDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.ContactAdded,
                values: Check(values: values),
                answer: (_, contact) => LibraryMapping.ContactOf(contact: contact),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> EditAsync(
            Guid accountId,
            Guid contactId,
            int version,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Contact, ContactValues, ContactDto>(
                accountId: accountId,
                id: contactId,
                version: version,
                action: ChangeAction.ContactEdited,
                values: Check(values: values),
                answer: (_, contact) => LibraryMapping.ContactOf(contact: contact),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> DeleteAsync(
            Guid accountId,
            Guid contactId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Contact, ContactDto>(
                accountId: accountId,
                action: ChangeAction.ContactDeleted,
                id: contactId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ContactDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Contact, ContactDto>(
                accountId: accountId,
                action: ChangeAction.ContactsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<ContactValues> Check(ContactValuesDto values)
    {
        return ContactValues.Check(
                type: LibraryMapping.StoredTypeOf(type: values.Type),
                value: values.Value,
                label: values.Label);
    }
}
