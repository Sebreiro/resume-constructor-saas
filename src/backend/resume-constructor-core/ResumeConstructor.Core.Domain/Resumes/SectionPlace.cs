using System;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// One entry of an order of the sections: either a fixed section or an own one. It is made by <see cref="OfFixed"/> and
/// <see cref="OfOwn"/> only, so it never names both and never none. Two entries for one section are equal.
/// </summary>
public sealed record SectionPlace
{
    /// <summary>Gets the fixed section, or nothing for an own one.</summary>
    public FixedSection? Section { get; }

    /// <summary>Gets the id of the own section, which is an item of the library, or nothing for a fixed one.</summary>
    public Guid? ItemId { get; }

    /// <summary>Names a fixed section.</summary>
    /// <param name="section">The section.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The value is no section.</exception>
    public static SectionPlace OfFixed(FixedSection section)
    {
        if (section is FixedSection.Unknown || !Enum.IsDefined(value: section))
        {
            throw new ArgumentOutOfRangeException(
                    paramName: nameof(section),
                    actualValue: section,
                    message: "An order names a section of a resume.");
        }

        return new SectionPlace(section: section, itemId: null);
    }

    /// <summary>Names an own section.</summary>
    /// <param name="itemId">The id of the section in the library.</param>
    /// <returns>The entry.</returns>
    public static SectionPlace OfOwn(Guid itemId)
    {
        return new SectionPlace(section: null, itemId: itemId);
    }

    private SectionPlace(FixedSection? section, Guid? itemId)
    {
        Section = section;
        ItemId = itemId;
    }
}
