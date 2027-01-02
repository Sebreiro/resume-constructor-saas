using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/roles/{roleId}/bullets</c>: the text of a new bullet. The role in the address
/// belongs to one account, so the body names no library.
/// </summary>
public sealed class AddBulletRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddBulletRequestDto"/> class.</summary>
    /// <param name="runs">
    /// The text. It is required: a body that leaves it out gets a field error, as one with an empty text does.
    /// </param>
    public AddBulletRequestDto(IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        Runs = runs;
    }

    /// <summary>
    /// Gets the text, which is required and is one paragraph. It holds at most 2000 characters and 80 runs, and at most
    /// 4000 characters together with its link addresses, counted on the stored form.
    /// </summary>
    public IReadOnlyList<TextRunRequestDto>? Runs { get; private set; }
}
