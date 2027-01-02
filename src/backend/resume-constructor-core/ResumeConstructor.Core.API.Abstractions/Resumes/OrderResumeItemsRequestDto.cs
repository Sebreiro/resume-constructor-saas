using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>PUT /api/resumes/{resumeId}/items/order</c>: one list of the library in the order it has in this
/// resume. It carries no version: it names the whole list, the items the resume does not show included, so a list that
/// changed meanwhile is noticed by its ids. The custom sections are no such list: <see cref="OrderSectionsRequestDto"/>
/// orders them.
/// </summary>
public sealed class OrderResumeItemsRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="OrderResumeItemsRequestDto"/> class.</summary>
    /// <param name="itemIds">The ids of all items of the list in the new order, each once.</param>
    public OrderResumeItemsRequestDto(IReadOnlyList<Guid> itemIds)
    {
        ItemIds = itemIds;
    }

    /// <summary>
    /// Gets the ids of all items of the list in the new order, each once: at least one and at most 200.
    /// </summary>
    public IReadOnlyList<Guid> ItemIds { get; private set; }
}
