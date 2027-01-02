using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored job with its roles and their bullets.</summary>
public sealed class JobResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="JobResponseDto"/> class.</summary>
    /// <param name="id">The id of the job.</param>
    /// <param name="version">The version of the job.</param>
    /// <param name="createdAt">The moment the job was made.</param>
    /// <param name="company">The name of the company.</param>
    /// <param name="description">
    /// The description of the company in one line; <see langword="null"/> when there is none.
    /// </param>
    /// <param name="roles">The roles in their order, at least one.</param>
    public JobResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string company,
            string? description,
            IReadOnlyList<RoleResponseDto> roles)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Company = company;
        Description = description;
        Roles = roles;
    }

    /// <summary>Gets the id of the job, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the version of the job, which the next edit or deletion names. A change of a role or of a bullet does not
    /// raise it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the job was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the company.</summary>
    public string Company { get; private set; }

    /// <summary>
    /// Gets the description of the company in one line; <see langword="null"/> when there is none, and the member is
    /// then left out of the answer.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>Gets the roles in their order, at least one.</summary>
    public IReadOnlyList<RoleResponseDto> Roles { get; private set; }
}
