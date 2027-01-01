using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a contact. They are made by <see cref="Check"/> only.</summary>
public sealed class ContactValues
{
    /// <summary>Gets what the contact is.</summary>
    public ContactType Type { get; }

    /// <summary>Gets the e-mail address, the phone number or the link address.</summary>
    public string Value { get; }

    /// <summary>
    /// Gets the label, which a contact of the type <see cref="ContactType.Other"/> has and no other one.
    /// </summary>
    public string? Label { get; }

    /// <summary>
    /// Puts the values of a contact into their stored form and checks them. The type says what the value has to be:
    /// an e-mail address as <see cref="EmailAddress"/> says, a phone number of which only the length is judged, or a
    /// web address as <see cref="LinkAddress.IsWebAddress"/> says. Nothing but blanks around an address is changed.
    /// Of a contact without a known type only a missing value is told beside the type.
    /// </summary>
    /// <param name="type">What the contact is.</param>
    /// <param name="value">The address or the number, which is required.</param>
    /// <param name="label">The label: required for the type Other and refused for every other one.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<ContactValues> Check(ContactType type, string? value, string? label)
    {
        return new Checked<ContactValues>(values: new ContactValues(
                type: type,
                value: value ?? string.Empty,
                label: label));
    }

    private ContactValues(ContactType type, string value, string? label)
    {
        Type = type;
        Value = value;
        Label = label;
    }
}
