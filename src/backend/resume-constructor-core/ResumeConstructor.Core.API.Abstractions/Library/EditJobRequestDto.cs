namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/jobs/{jobId}</c>: every value of the job itself, and the version the user saw. Its
/// roles are not part of it and stay as they are.
/// </summary>
public sealed class EditJobRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditJobRequestDto"/> class.</summary>
    /// <param name="version">The version of the job the user saw.</param>
    /// <param name="company">
    /// The name of the company. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="description">
    /// The description of the company in one line. A body that leaves it out removes the stored one.
    /// </param>
    public EditJobRequestDto(int version, string? company = null, string? description = null)
    {
        Version = version;
        Company = company;
        Description = description;
    }

    /// <summary>
    /// Gets the version of the job the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the name of the company, which is required and holds at most 200 characters.</summary>
    public string? Company { get; private set; }

    /// <summary>
    /// Gets the description of the company in one line, which holds at most 300 characters; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public string? Description { get; private set; }
}
