namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// A stretch of a formatted text whose signs all have the same marks. Its text is plain: nothing in it is markup.
/// </summary>
public sealed class TextRunDto
{
    /// <summary>Initializes a new instance of the <see cref="TextRunDto"/> class.</summary>
    /// <param name="text">The text.</param>
    /// <param name="isBold">Whether the text is bold.</param>
    /// <param name="link">The address the text links to, or nothing for a text that is no link.</param>
    public TextRunDto(string text, bool isBold, string? link)
    {
        Text = text;
        IsBold = isBold;
        Link = link;
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; private set; }

    /// <summary>Gets a value indicating whether the text is bold.</summary>
    public bool IsBold { get; private set; }

    /// <summary>Gets the address the text links to, or nothing for a text that is no link.</summary>
    public string? Link { get; private set; }
}
