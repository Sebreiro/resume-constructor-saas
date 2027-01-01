using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A way to reach the person: an e-mail address, a phone number or a link. It has no parent.</summary>
public sealed class Contact : LibraryItem
{
    /// <summary>Gets what the contact is.</summary>
    public ContactType Type { get; private set; }

    /// <summary>Gets the e-mail address, the phone number or the link address.</summary>
    public string Value { get; private set; }

    /// <summary>Gets the label of a contact of the type <see cref="ContactType.Other"/>; no other one has it.</summary>
    public string? Label { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Contact"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the contact.</param>
    /// <param name="position">The place of the contact among the contacts.</param>
    /// <param name="values">The checked values.</param>
    internal Contact(ItemSeed seed, Guid accountId, int position, ContactValues values)
            : base(kind: LibraryItemKind.Contact, seed: seed, accountId: accountId, parentId: null, position: position)
    {
        Type = values.Type;
        Value = values.Value;
        Label = values.Label;
    }

    /// <summary>Gives the contact other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(ContactValues values)
    {
        if (Type == values.Type
                && string.Equals(a: Value, b: values.Value, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Label, b: values.Label, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Type = values.Type;
        Value = values.Value;
        Label = values.Label;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Contact()
    {
        Value = string.Empty;
    }
}
