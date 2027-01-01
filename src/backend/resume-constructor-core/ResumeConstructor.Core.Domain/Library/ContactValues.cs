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
        var reader = new ValueReader();
        string checkedValue = ReadValue(reader: reader, type: type, value: value);
        string? checkedLabel = ReadLabel(reader: reader, type: type, label: label);
        return reader.Answer(values: new ContactValues(type: type, value: checkedValue, label: checkedLabel));
    }

    private ContactValues(ContactType type, string value, string? label)
    {
        Type = type;
        Value = value;
        Label = label;
    }

    private static string ReadValue(ValueReader reader, ContactType type, string? value)
    {
        switch (type)
        {
            case ContactType.Email:
                return ReadEmail(reader: reader, value: value);
            case ContactType.Phone:
                return reader.ReadRequired(
                        field: LibraryField.ContactValue,
                        value: value,
                        limit: LibraryLimits.MaxPhoneLength);
            case ContactType.LinkedIn:
            case ContactType.GitHub:
            case ContactType.Website:
            case ContactType.Other:
                return ReadLink(reader: reader, value: value);
            default:
                reader.Refuse(field: LibraryField.ContactType, kind: RuleKind.Invalid);
                return ReadAddress(reader: reader, value: value);
        }
    }

    private static string ReadEmail(ValueReader reader, string? value)
    {
        string address = ReadAddress(reader: reader, value: value);
        bool isAddress = EmailAddress.IsAddress(value: address)
                && !SingleLineText.HoldsRefusedCharacter(value: address);
        if (address.Length > 0 && !isAddress)
        {
            reader.Refuse(field: LibraryField.ContactValue, kind: RuleKind.InvalidEmail);
        }

        return address;
    }

    private static string ReadLink(ValueReader reader, string? value)
    {
        string address = ReadAddress(reader: reader, value: value);
        if (address.Length > LinkAddress.MaxLength)
        {
            reader.Refuse(
                    field: LibraryField.ContactValue,
                    kind: RuleKind.TooLong,
                    limit: LinkAddress.MaxLength);
        }
        else if (address.Length > 0 && !LinkAddress.IsWebAddress(value: address))
        {
            reader.Refuse(field: LibraryField.ContactValue, kind: RuleKind.Invalid);
        }

        return address;
    }

    private static string ReadAddress(ValueReader reader, string? value)
    {
        string address = value?.Trim() ?? string.Empty;
        if (address.Length == 0)
        {
            reader.Refuse(field: LibraryField.ContactValue, kind: RuleKind.Required);
        }

        return address;
    }

    private static string? ReadLabel(ValueReader reader, ContactType type, string? label)
    {
        if (type is ContactType.Other)
        {
            return reader.ReadRequired(
                    field: LibraryField.ContactLabel,
                    value: label,
                    limit: LibraryLimits.MaxNameLength);
        }

        if (type is not ContactType.Unknown && !string.IsNullOrWhiteSpace(value: label))
        {
            reader.Refuse(field: LibraryField.ContactLabel, kind: RuleKind.Invalid);
        }

        return null;
    }
}
