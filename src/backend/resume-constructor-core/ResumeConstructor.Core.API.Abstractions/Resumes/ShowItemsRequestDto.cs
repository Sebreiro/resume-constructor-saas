using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>PUT /api/resumes/{resumeId}/items/shown</c>: items of the library that the resume shows from now on,
/// or that it leaves out. It carries no version and names a state, so sending it twice does no harm. Every item it does
/// not name stays as it is.
/// </summary>
public sealed class ShowItemsRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="ShowItemsRequestDto"/> class.</summary>
    /// <param name="isShown">Whether the resume shows the items.</param>
    /// <param name="itemIds">The ids of the items, each once.</param>
    public ShowItemsRequestDto(bool isShown, IReadOnlyList<Guid> itemIds)
    {
        IsShown = isShown;
        ItemIds = itemIds;
    }

    /// <summary>
    /// Gets a value indicating whether the resume shows the items; <see langword="false"/> leaves them out.
    /// </summary>
    public bool IsShown { get; private set; }

    /// <summary>Gets the ids of the items, each once: at least one and at most 500.</summary>
    public IReadOnlyList<Guid> ItemIds { get; private set; }
}
