namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a contact as a user typed them. Nothing in them is checked yet.</summary>
public sealed class ContactValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="ContactValuesDto"/> class.</summary>
    /// <param name="type">What the contact is, which says what the value has to be.</param>
    /// <param name="value">The e-mail address, the phone number or the link address, which is required.</param>
    /// <param name="label">
    /// The label, which the type <see cref="ContactType.Other"/> needs and every other type refuses.
    /// </param>
    public ContactValuesDto(ContactType type, string? value, string? label)
    {
        Type = type;
        Value = value;
        Label = label;
    }

    /// <summary>Gets what the contact is, which says what the value has to be.</summary>
    public ContactType Type { get; private set; }

    /// <summary>Gets the e-mail address, the phone number or the link address, which is required.</summary>
    public string? Value { get; private set; }

    /// <summary>
    /// Gets the label, which the type <see cref="ContactType.Other"/> needs and every other type refuses.
    /// </summary>
    public string? Label { get; private set; }
}
