namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/contacts/{contactId}</c>: every value of the contact, and the version the user saw.
/// </summary>
public sealed class EditContactRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditContactRequestDto"/> class.</summary>
    /// <param name="version">The version of the contact the user saw.</param>
    /// <param name="type">What the contact is.</param>
    /// <param name="value">
    /// The e-mail address, the phone number or the link address. It is required: a body that leaves it out gets a field
    /// error, as one with a blank value does.
    /// </param>
    /// <param name="label">
    /// The label, which the type <see cref="ContactType.Other"/> needs and every other type refuses.
    /// </param>
    public EditContactRequestDto(int version, ContactType type, string? value = null, string? label = null)
    {
        Version = version;
        Type = type;
        Value = value;
        Label = label;
    }

    /// <summary>
    /// Gets the version of the contact the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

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
