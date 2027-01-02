using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>PUT /api/resumes/{resumeId}/sections/order</c>: all sections, the fixed and the custom ones, in the
/// order they have in this resume. It carries no version: it names every section, so a custom section that was added
/// meanwhile is noticed.
/// </summary>
public sealed class OrderSectionsRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="OrderSectionsRequestDto"/> class.</summary>
    /// <param name="sections">All sections in the new order, each once.</param>
    public OrderSectionsRequestDto(IReadOnlyList<SectionPlaceRequestDto> sections)
    {
        Sections = sections;
    }

    /// <summary>Gets all sections in the new order, each once: at least one and at most 207.</summary>
    public IReadOnlyList<SectionPlaceRequestDto> Sections { get; private set; }
}
