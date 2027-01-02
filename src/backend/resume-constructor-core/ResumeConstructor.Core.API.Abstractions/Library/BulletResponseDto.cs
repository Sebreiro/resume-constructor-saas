using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored bullet of a role.</summary>
public sealed class BulletResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="BulletResponseDto"/> class.</summary>
    /// <param name="id">The id of the bullet.</param>
    /// <param name="version">The version of the bullet.</param>
    /// <param name="createdAt">The moment the bullet was made.</param>
    /// <param name="runs">The text of the bullet in its stored form, at least one run.</param>
    public BulletResponseDto(Guid id, int version, DateTimeOffset createdAt, IReadOnlyList<TextRunResponseDto> runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Runs = runs;
    }

    /// <summary>Gets the id of the bullet, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the bullet, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the bullet was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the text of the bullet in its stored form, at least one run.</summary>
    public IReadOnlyList<TextRunResponseDto> Runs { get; private set; }
}
