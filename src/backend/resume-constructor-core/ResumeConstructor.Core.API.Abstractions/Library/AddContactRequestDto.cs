using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/contacts</c>: every value of a new contact, and the library the form was opened
/// for.
/// </summary>
public sealed class AddContactRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddContactRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="type">What the contact is.</param>
    /// <param name="value">
    /// The e-mail address, the phone number or the link address. It is required: a body that leaves it out gets a field
    /// error, as one with a blank value does.
    /// </param>
    /// <param name="label">
    /// The label, which the type <see cref="ContactType.Other"/> needs and every other type refuses.
    /// </param>
    public AddContactRequestDto(Guid libraryId, ContactType type, string? value = null, string? label = null)
    {
        LibraryId = libraryId;
        Type = type;
        Value = value;
        Label = label;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the contact is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets what the contact is, which says what the value has to be.</summary>
    public ContactType Type { get; private set; }

    /// <summary>
    /// Gets the e-mail address, the phone number or the link address, which is required. A link address starts with
    /// <c>https://</c> or <c>http://</c>.
    /// </summary>
    public string? Value { get; private set; }

    /// <summary>
    /// Gets the label of a contact of the type <see cref="ContactType.Other"/>, which holds at most 200 characters;
    /// otherwise <see langword="null"/>.
    /// </summary>
    public string? Label { get; private set; }
}
