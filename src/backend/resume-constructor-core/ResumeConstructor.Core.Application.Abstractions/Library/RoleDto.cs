using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored role of a job, with its bullets.</summary>
public sealed class RoleDto
{
    /// <summary>Initializes a new instance of the <see cref="RoleDto"/> class.</summary>
    /// <param name="id">The id of the role.</param>
    /// <param name="version">The version of the role, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the role was made, which no edit changes.</param>
    /// <param name="title">The title.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>.</param>
    /// <param name="end">The end in the same form, or nothing for a role the person still holds.</param>
    /// <param name="location">The place of work, or nothing.</param>
    /// <param name="bullets">The bullets in their order.</param>
    public RoleDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            string start,
            string? end,
            string? location,
            IReadOnlyList<BulletDto> bullets)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Title = title;
        Start = start;
        End = end;
        Location = location;
        Bullets = bullets;
    }

    /// <summary>Gets the id of the role.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the role, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the role was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>.</summary>
    public string Start { get; private set; }

    /// <summary>Gets the end in the same form, or nothing for a role the person still holds.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the place of work, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>Gets the bullets in their order.</summary>
    public IReadOnlyList<BulletDto> Bullets { get; private set; }
}
