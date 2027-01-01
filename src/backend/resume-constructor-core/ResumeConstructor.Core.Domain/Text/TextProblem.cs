namespace ResumeConstructor.Core.Domain.Text;

/// <summary>What is wrong with a formatted text, or that nothing is.</summary>
public enum TextProblem
{
    /// <summary>Nothing is wrong: the text may be stored.</summary>
    None = 0,

    /// <summary>The text has no sign that is not white space.</summary>
    Empty = 1,

    /// <summary>The text has more than <see cref="FormattedText.MaxTextLength"/> characters.</summary>
    TooLong = 2,

    /// <summary>The text has more than <see cref="FormattedText.MaxRuns"/> runs.</summary>
    TooManyRuns = 3,

    /// <summary>
    /// The text and its link addresses together have more than <see cref="FormattedText.MaxCharacters"/> characters.
    /// </summary>
    TooManyCharacters = 4,

    /// <summary>
    /// The text holds a control character that is no white space, U+0000, or half of a surrogate pair.
    /// </summary>
    RefusedCharacter = 5,

    /// <summary>A link address has more than <see cref="LinkAddress.MaxLength"/> characters.</summary>
    LinkTooLong = 6,

    /// <summary>A link address is refused by <see cref="LinkAddress.IsTextLink"/>.</summary>
    LinkRefused = 7,
}
