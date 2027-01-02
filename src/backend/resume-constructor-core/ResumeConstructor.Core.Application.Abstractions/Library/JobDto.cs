using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored job, with its roles and their bullets.</summary>
public sealed class JobDto
{
    /// <summary>Initializes a new instance of the <see cref="JobDto"/> class.</summary>
    /// <param name="id">The id of the job.</param>
    /// <param name="version">The version of the job, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the job was made, which no edit changes.</param>
    /// <param name="company">The name of the company.</param>
    /// <param name="description">The description of the company in one line, or nothing.</param>
    /// <param name="roles">The roles in their order, at least one.</param>
    public JobDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string company,
            string? description,
            IReadOnlyList<RoleDto> roles)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Company = company;
        Description = description;
        Roles = roles;
    }

    /// <summary>Gets the id of the job.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the job, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the job was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the company.</summary>
    public string Company { get; private set; }

    /// <summary>Gets the description of the company in one line, or nothing.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the roles in their order, at least one.</summary>
    public IReadOnlyList<RoleDto> Roles { get; private set; }
}
