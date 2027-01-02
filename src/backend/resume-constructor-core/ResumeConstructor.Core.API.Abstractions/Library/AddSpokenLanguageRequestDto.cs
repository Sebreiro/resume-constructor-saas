using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/spoken-languages</c>: every value of a new spoken language, and the library the
/// form was opened for.
/// </summary>
public sealed class AddSpokenLanguageRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddSpokenLanguageRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="name">
    /// The name of the language. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="level">The level. It is required: a body that leaves it out gets a field error.</param>
    public AddSpokenLanguageRequestDto(Guid libraryId, string? name = null, LanguageLevel? level = null)
    {
        LibraryId = libraryId;
        Name = name;
        Level = level;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the spoken language is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the name of the language, which is required and holds at most 200 characters. It is free text and no
    /// language code.
    /// </summary>
    public string? Name { get; private set; }

    /// <summary>
    /// Gets the level, which is required; <see langword="null"/> when the body leaves it out. It is one of the seven
    /// steps of <see cref="LanguageLevel"/> and never a word of the user.
    /// </summary>
    public LanguageLevel? Level { get; private set; }
}
