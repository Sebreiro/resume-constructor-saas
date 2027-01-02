using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored custom section, with its items.</summary>
public sealed class CustomSectionDto
{
    /// <summary>Initializes a new instance of the <see cref="CustomSectionDto"/> class.</summary>
    /// <param name="id">The id of the custom section.</param>
    /// <param name="version">The version of the custom section, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the custom section was made, which no edit changes.</param>
    /// <param name="title">The title.</param>
    /// <param name="items">The items in their order, none for an empty custom section.</param>
    public CustomSectionDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            IReadOnlyList<CustomItemDto> items)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Title = title;
        Items = items;
    }

    /// <summary>Gets the id of the custom section.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the custom section, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the custom section was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the items in their order, none for an empty custom section.</summary>
    public IReadOnlyList<CustomItemDto> Items { get; private set; }
}
