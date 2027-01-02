using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored bullet of a role.</summary>
public sealed class BulletDto
{
    /// <summary>Initializes a new instance of the <see cref="BulletDto"/> class.</summary>
    /// <param name="id">The id of the bullet.</param>
    /// <param name="version">The version of the bullet, which the next edit or deletion names.</param>
    /// <param name="runs">The text of the bullet in its stored form, at least one run.</param>
    public BulletDto(Guid id, int version, IReadOnlyList<TextRunDto> runs)
    {
        Id = id;
        Version = version;
        Runs = runs;
    }

    /// <summary>Gets the id of the bullet.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the bullet, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the text of the bullet in its stored form, at least one run.</summary>
    public IReadOnlyList<TextRunDto> Runs { get; private set; }
}
