using System;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>A resume as the list of resumes names it, without what it says about items and sections.</summary>
public sealed class ResumeListItemResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeListItemResponseDto"/> class.</summary>
    /// <param name="id">The id of the resume.</param>
    /// <param name="name">The name of the resume.</param>
    /// <param name="version">The version of the resume.</param>
    /// <param name="createdAt">The moment the resume was made.</param>
    public ResumeListItemResponseDto(Guid id, string name, int version, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Version = version;
        CreatedAt = createdAt;
    }

    /// <summary>Gets the id of the resume, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the name of the resume. Two resumes may have the same name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the version of the resume, which the next rename or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the resume was made. No change of the resume changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
