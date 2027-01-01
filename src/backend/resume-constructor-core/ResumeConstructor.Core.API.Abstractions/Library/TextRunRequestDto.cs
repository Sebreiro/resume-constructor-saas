namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// A stretch of a formatted text as the user typed it, whose signs all have the same marks. Its text is plain: nothing
/// in it is markup.
/// </summary>
public sealed class TextRunRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="TextRunRequestDto"/> class.</summary>
    /// <param name="text">The text. A run without one is no run, so the body is refused.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="link">The address the text links to. It is left out for a text that is no link.</param>
    public TextRunRequestDto(string text, bool bold, string? link = null)
    {
        Text = text;
        Bold = bold;
        Link = link;
    }

    /// <summary>Gets the text, which may be empty.</summary>
    public string Text { get; private set; }

    /// <summary>Gets a value indicating whether the text is bold.</summary>
    public bool Bold { get; private set; }

    /// <summary>
    /// Gets the address the text links to, a web address or a mail link to one person with at most 1000 characters;
    /// <see langword="null"/> for a text that is no link.
    /// </summary>
    public string? Link { get; private set; }
}
