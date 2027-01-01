using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of every route that puts a list of the library into another order. It carries no version: it names the
/// whole list, so a list that changed meanwhile is noticed by its ids.
/// </summary>
public sealed class OrderRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="OrderRequestDto"/> class.</summary>
    /// <param name="ids">The ids of all items of the list in the new order, each once.</param>
    public OrderRequestDto(IReadOnlyList<Guid> ids)
    {
        Ids = ids;
    }

    /// <summary>Gets the ids of all items of the list in the new order, each once.</summary>
    public IReadOnlyList<Guid> Ids { get; private set; }
}
