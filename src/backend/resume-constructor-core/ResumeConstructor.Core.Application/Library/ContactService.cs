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
    public async Task<LibraryResultDto<ContactDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        Checked<ContactValues> contact = Check(values: values);
        if (contact.Values is not ContactValues contactValues)
        {
            return Invalid(contact: contact);
        }

        if (libraryId != accountId)
        {
            return LibraryChangeRunner.Ended<ContactDto>(outcome: LibraryOutcome.NotFound);
        }

        ItemSeed seed = _runner.NewSeed();
        return await ChangeAsync(
                accountId: accountId,
                action: ChangeAction.ContactAdded,
                change: library => library.AddContact(seed: seed, values: contactValues),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ContactDto>> EditAsync(
            Guid accountId,
            Guid contactId,
            int version,
            ContactValuesDto values,
            CancellationToken cancellationToken)
    {
        Checked<ContactValues> contact = Check(values: values);
        if (contact.Values is not ContactValues contactValues)
        {
            return Invalid(contact: contact);
        }

        return await ChangeAsync(
                accountId: accountId,
                action: ChangeAction.ContactEdited,
                change: library => library.EditContact(id: contactId, version: version, values: contactValues),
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

    private static LibraryResultDto<ContactDto> Invalid(Checked<ContactValues> contact)
    {
        return LibraryChangeRunner.Invalid<ContactDto>(
                errors: LibraryFieldPaths.ErrorsOf(violations: contact.Violations));
    }

    private Task<LibraryResultDto<ContactDto>> ChangeAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, LibraryChangeResult> change,
            CancellationToken cancellationToken)
    {
        return _runner.ChangeItemAsync<Contact, ContactDto>(
                accountId: accountId,
                action: action,
                change: change,
                answer: (_, contact) => LibraryMapping.ContactOf(contact: contact),
                cancellationToken: cancellationToken);
    }
}
