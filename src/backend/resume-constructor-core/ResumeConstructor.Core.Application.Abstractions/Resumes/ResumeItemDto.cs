using System;

namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>What a resume says about one item of the library.</summary>
public sealed class ResumeItemDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeItemDto"/> class.</summary>
    /// <param name="itemId">The id of the item in the library.</param>
    /// <param name="isShown">Whether the user put the item in, or nothing when nobody decided it.</param>
    /// <param name="position">The place of the item, or nothing when it has none of its own.</param>
    public ResumeItemDto(Guid itemId, bool? isShown, int? position)
    {
        ItemId = itemId;
        IsShown = isShown;
        Position = position;
    }

    /// <summary>Gets the id of the item in the library, where it may be deleted by now.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the user put the item in: false when the user left it out, and nothing when
    /// nobody decided it.
    /// </summary>
    public bool? IsShown { get; private set; }

    /// <summary>
    /// Gets the place of the item in its list, from 1 on, or nothing when it has none of its own. The place of a
    /// section the user made counts in one sequence with the places of the fixed sections.
    /// </summary>
    public int? Position { get; private set; }
}
