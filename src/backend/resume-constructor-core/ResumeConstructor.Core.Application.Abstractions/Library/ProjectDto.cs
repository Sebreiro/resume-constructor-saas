using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored project.</summary>
public sealed class ProjectDto
{
    /// <summary>Initializes a new instance of the <see cref="ProjectDto"/> class.</summary>
    /// <param name="id">The id of the project.</param>
    /// <param name="version">The version of the project, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the project was made, which no edit changes.</param>
    /// <param name="name">The name.</param>
    /// <param name="link">The address of a web page, or nothing.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</param>
    /// <param name="end">The end in the same form, or nothing.</param>
    /// <param name="runs">The text in its stored form, or nothing.</param>
    public ProjectDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string name,
            string? link,
            string? start,
            string? end,
            IReadOnlyList<TextRunDto>? runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the id of the project.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the project, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the project was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the address of a web page, or nothing.</summary>
    public string? Link { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, or nothing.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the text in its stored form, or nothing.</summary>
    public IReadOnlyList<TextRunDto>? Runs { get; private set; }
}
