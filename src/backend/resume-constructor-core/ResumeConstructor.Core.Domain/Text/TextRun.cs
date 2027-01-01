namespace ResumeConstructor.Core.Domain.Text;

/// <summary>
/// A stretch of a text whose signs all have the same marks: bold or not, and a link or none. A run never changes,
/// and two runs are equal when their texts and their marks are. A run by itself promises nothing about its text or
/// its link; <see cref="FormattedText"/> checks both.
/// </summary>
public sealed record TextRun
{
    /// <summary>Creates a run.</summary>
    /// <param name="text">The text, as plain signs: nothing in it is markup.</param>
    /// <param name="isBold">Whether the text is bold.</param>
    /// <param name="link">The address the text links to, or nothing for a text that is no link.</param>
    public TextRun(string text, bool isBold, string? link)
    {
        Text = text;
        IsBold = isBold;
        Link = link;
    }

    /// <summary>Gets the text, as plain signs: nothing in it is markup.</summary>
    public string Text { get; }

    /// <summary>Gets a value indicating whether the text is bold.</summary>
    public bool IsBold { get; }

    /// <summary>Gets the address the text links to, or nothing for a text that is no link.</summary>
    public string? Link { get; }
}
