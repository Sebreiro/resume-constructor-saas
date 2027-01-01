namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a role as a user typed them. Nothing in them is checked yet.</summary>
public sealed class RoleValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="RoleValuesDto"/> class.</summary>
    /// <param name="title">The title, which is required.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which is required.</param>
    /// <param name="end">The end in the same form, or nothing for a role the person still holds.</param>
    /// <param name="location">The place of work, which may be left out.</param>
    public RoleValuesDto(string? title, string? start, string? end, string? location)
    {
        Title = title;
        Start = start;
        End = end;
        Location = location;
    }

    /// <summary>Gets the title, which is required.</summary>
    public string? Title { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, which is required.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, or nothing for a role the person still holds.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the place of work, which may be left out.</summary>
    public string? Location { get; private set; }
}
