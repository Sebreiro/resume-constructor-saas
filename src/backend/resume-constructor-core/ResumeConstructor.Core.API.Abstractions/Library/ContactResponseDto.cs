using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored contact.</summary>
public sealed class ContactResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ContactResponseDto"/> class.</summary>
    /// <param name="id">The id of the contact.</param>
    /// <param name="version">The version of the contact.</param>
    /// <param name="createdAt">The moment the contact was made.</param>
    /// <param name="type">What the contact is.</param>
    /// <param name="value">The e-mail address, the phone number or the link address.</param>
    /// <param name="label">
    /// The label of a contact of the type <see cref="ContactType.Other"/>; otherwise <see langword="null"/>.
    /// </param>
    public ContactResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            ContactType type,
            string value,
            string? label)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Type = type;
        Value = value;
        Label = label;
    }

    /// <summary>Gets the id of the contact, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the contact, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the contact was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets what the contact is.</summary>
    public ContactType Type { get; private set; }

    /// <summary>Gets the e-mail address, the phone number or the link address.</summary>
    public string Value { get; private set; }

    /// <summary>
    /// Gets the label of a contact of the type <see cref="ContactType.Other"/>; otherwise <see langword="null"/>, and
    /// the member is then left out of the answer.
    /// </summary>
    public string? Label { get; private set; }
}
