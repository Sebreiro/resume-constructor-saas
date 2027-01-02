using System;

namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>
/// One place in an order of the sections. It names either a fixed section or, by its id, a section the user made:
/// exactly one of the two. A place that names none or both is refused by the use case, so a caller hands it on as it
/// came.
/// </summary>
public sealed class SectionPlaceDto
{
    /// <summary>Initializes a new instance of the <see cref="SectionPlaceDto"/> class.</summary>
    /// <param name="section">The fixed section, or nothing when the place names one the user made.</param>
    /// <param name="itemId">The id of the section the user made, or nothing when the place names a fixed one.</param>
    public SectionPlaceDto(FixedSection? section, Guid? itemId)
    {
        Section = section;
        ItemId = itemId;
    }

    /// <summary>Gets the fixed section, or nothing when the place names one the user made.</summary>
    public FixedSection? Section { get; private set; }

    /// <summary>
    /// Gets the id of the section the user made, which is an item of the library, or nothing when the place names a
    /// fixed one.
    /// </summary>
    public Guid? ItemId { get; private set; }
}
