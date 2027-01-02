using System;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// One place in the order of the sections. It names either a fixed section by its name or a custom section by its id:
/// exactly one of the two members is there, and a place with none or with both is answered with a field error.
/// </summary>
public sealed class SectionPlaceRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="SectionPlaceRequestDto"/> class.</summary>
    /// <param name="section">The fixed section; <see langword="null"/> when the place names a custom one.</param>
    /// <param name="itemId">
    /// The id of the custom section; <see langword="null"/> when the place names a fixed one.
    /// </param>
    public SectionPlaceRequestDto(FixedSection? section = null, Guid? itemId = null)
    {
        Section = section;
        ItemId = itemId;
    }

    /// <summary>
    /// Gets the fixed section; <see langword="null"/> when the body leaves it out. A word that is no section is
    /// refused before the place is read.
    /// </summary>
    public FixedSection? Section { get; private set; }

    /// <summary>
    /// Gets the id of the custom section in the library; <see langword="null"/> when the body leaves it out.
    /// </summary>
    public Guid? ItemId { get; private set; }
}
