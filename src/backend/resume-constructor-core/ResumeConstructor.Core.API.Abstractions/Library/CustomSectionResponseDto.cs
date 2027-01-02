using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored custom section with its items.</summary>
public sealed class CustomSectionResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="CustomSectionResponseDto"/> class.</summary>
    /// <param name="id">The id of the section.</param>
    /// <param name="version">The version of the section.</param>
    /// <param name="createdAt">The moment the section was made.</param>
    /// <param name="title">The title of the section.</param>
    /// <param name="items">The items in their order. The list may be empty.</param>
    public CustomSectionResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            IReadOnlyList<CustomItemResponseDto> items)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Title = title;
        Items = items;
    }

    /// <summary>Gets the id of the section, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the version of the section, which the next edit or deletion names. A change of an item does not raise it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the section was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title of the section.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the items in their order. The list may be empty and is never missing.</summary>
    public IReadOnlyList<CustomItemResponseDto> Items { get; private set; }
}
