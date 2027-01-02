using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored role of a job with its bullets.</summary>
public sealed class RoleResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="RoleResponseDto"/> class.</summary>
    /// <param name="id">The id of the role.</param>
    /// <param name="version">The version of the role.</param>
    /// <param name="createdAt">The moment the role was made.</param>
    /// <param name="title">The title.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>.</param>
    /// <param name="end">
    /// The end in the same form; <see langword="null"/> for a role the person still holds.
    /// </param>
    /// <param name="location">The place of work; <see langword="null"/> when there is none.</param>
    /// <param name="bullets">The bullets in their order.</param>
    public RoleResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            string start,
            string? end,
            string? location,
            IReadOnlyList<BulletResponseDto> bullets)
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

    /// <summary>Gets the id of the role, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the role, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the role was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>. It is no moment and has no time zone.</summary>
    public string Start { get; private set; }

    /// <summary>
    /// Gets the end in the same form; <see langword="null"/> for a role the person still holds, and the member is then
    /// left out of the answer.
    /// </summary>
    public string? End { get; private set; }

    /// <summary>
    /// Gets the place of work; <see langword="null"/> when there is none, and the member is then left out of the
    /// answer.
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>Gets the bullets in their order.</summary>
    public IReadOnlyList<BulletResponseDto> Bullets { get; private set; }
}
