namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>PUT /api/resumes/{resumeId}</c>: the name of the resume, and the version the user saw. What the
/// resume says about items and sections is not part of it and stays as it is.
/// </summary>
public sealed class RenameResumeRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="RenameResumeRequestDto"/> class.</summary>
    /// <param name="version">The version of the resume the user saw.</param>
    /// <param name="name">
    /// The name of the resume. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public RenameResumeRequestDto(int version, string? name = null)
    {
        Version = version;
        Name = name;
    }

    /// <summary>Gets the version of the resume the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

    /// <summary>
    /// Gets the name of the resume, which is required and holds at most 200 characters. Another resume may have the
    /// same name.
    /// </summary>
    public string? Name { get; private set; }
}
