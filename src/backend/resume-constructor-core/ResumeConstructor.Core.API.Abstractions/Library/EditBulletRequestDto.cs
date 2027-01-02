using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/bullets/{bulletId}</c>: the whole text of the bullet, and the version the user saw.
/// </summary>
public sealed class EditBulletRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditBulletRequestDto"/> class.</summary>
    /// <param name="version">The version of the bullet the user saw.</param>
    /// <param name="runs">
    /// The text. It is required: a body that leaves it out gets a field error, as one with an empty text does.
    /// </param>
    public EditBulletRequestDto(int version, IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        Version = version;
        Runs = runs;
    }

    /// <summary>
    /// Gets the version of the bullet the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Gets the text, which is required and is one paragraph. It holds at most 2000 characters and 80 runs, and at most
    /// 4000 characters together with its link addresses, counted on the stored form.
    /// </summary>
    public IReadOnlyList<TextRunRequestDto>? Runs { get; private set; }
}
