namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/roles/{roleId}</c>: every value of the role, and the version the user saw. A value
/// that the body leaves out is removed.
/// </summary>
public sealed class EditRoleRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditRoleRequestDto"/> class.</summary>
    /// <param name="version">The version of the role the user saw.</param>
    /// <param name="title">
    /// The title. It is required: a body that leaves it out gets a field error, as one with a blank title does.
    /// </param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>. It is required in the same way as the title.
    /// </param>
    /// <param name="end">
    /// The end in the same form. It is left out for a role the person still holds.
    /// </param>
    /// <param name="location">The place of work. A role may leave it out.</param>
    public EditRoleRequestDto(
            int version,
            string? title = null,
            string? start = null,
            string? end = null,
            string? location = null)
    {
        Version = version;
        Title = title;
        Start = start;
        End = end;
        Location = location;
    }

    /// <summary>
    /// Gets the version of the role the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the title, which is required and holds at most 200 characters.</summary>
    public string? Title { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, which is required. It is no moment and has no time zone.
    /// </summary>
    public string? Start { get; private set; }

    /// <summary>
    /// Gets the end in the same form, which is not before the start; <see langword="null"/> for a role the person
    /// still holds.
    /// </summary>
    public string? End { get; private set; }

    /// <summary>
    /// Gets the place of work, which holds at most 200 characters; otherwise <see langword="null"/>.
    /// </summary>
    public string? Location { get; private set; }
}
