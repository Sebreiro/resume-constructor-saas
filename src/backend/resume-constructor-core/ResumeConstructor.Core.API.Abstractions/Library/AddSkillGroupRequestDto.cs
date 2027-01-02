using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/skill-groups</c>: the name of a new skill group, and the library the form was
/// opened for.
/// </summary>
public sealed class AddSkillGroupRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddSkillGroupRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="name">
    /// The name of the group. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public AddSkillGroupRequestDto(Guid libraryId, string? name = null)
    {
        LibraryId = libraryId;
        Name = name;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the group is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the name of the group, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }
}
