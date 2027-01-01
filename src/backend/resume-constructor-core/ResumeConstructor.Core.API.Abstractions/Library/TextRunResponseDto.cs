namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// A stretch of a formatted text whose signs all have the same marks. Its text is plain: nothing in it is markup.
/// </summary>
public sealed class TextRunResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="TextRunResponseDto"/> class.</summary>
    /// <param name="text">The text.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="link">
    /// The address the text links to; <see langword="null"/> for a text that is no link.
    /// </param>
    public TextRunResponseDto(string text, bool bold, string? link)
    {
        Text = text;
        Bold = bold;
        Link = link;
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; private set; }

    /// <summary>Gets a value indicating whether the text is bold.</summary>
    public bool Bold { get; private set; }

    /// <summary>
    /// Gets the address the text links to; <see langword="null"/> for a text that is no link, and the member is then
    /// left out of the answer.
    /// </summary>
    public string? Link { get; private set; }
}
