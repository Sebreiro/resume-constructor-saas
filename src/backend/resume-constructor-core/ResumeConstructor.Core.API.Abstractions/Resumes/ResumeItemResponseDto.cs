using System;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// What a resume says about one item of the library: whether it shows the item, and the place of the item in its list.
/// An item the resume says nothing about has no row. The row holds no text of the item.
/// </summary>
public sealed class ResumeItemResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeItemResponseDto"/> class.</summary>
    /// <param name="itemId">The id of the item in the library.</param>
    /// <param name="isShown">
    /// Whether the resume shows the item; <see langword="null"/> when nobody decided it yet.
    /// </param>
    /// <param name="position">The place of the item; <see langword="null"/> when it has none of its own.</param>
    public ResumeItemResponseDto(Guid itemId, bool? isShown, int? position)
    {
        ItemId = itemId;
        IsShown = isShown;
        Position = position;
    }

    /// <summary>
    /// Gets the id of the item in the library. A resume has at most one row for an item, and the item may be deleted
    /// in the library by now.
    /// </summary>
    public Guid ItemId { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the resume shows the item: <see langword="false"/> says that the user left it
    /// out. It is <see langword="null"/> when nobody decided it yet, and the member is then left out of the answer.
    /// </summary>
    public bool? IsShown { get; private set; }

    /// <summary>
    /// Gets the place of the item in its list in this resume, or, for a custom section, its place among all sections.
    /// It is <see langword="null"/> when the item has no place of its own, and the member is then left out of the
    /// answer.
    /// </summary>
    public int? Position { get; private set; }
}
