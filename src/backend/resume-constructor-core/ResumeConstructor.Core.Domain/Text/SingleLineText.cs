using System.Text;

namespace ResumeConstructor.Core.Domain.Text;

/// <summary>
/// The rules every text of the product shares: a text is one line, its white space is single spaces, and it holds
/// no character that cannot be stored or shown. White space is what <see cref="char.IsWhiteSpace(char)"/> says, so
/// a line break, a tab and a no-break space are white space.
/// </summary>
public static class SingleLineText
{
    /// <summary>
    /// Puts a text on one line: each stretch of white space becomes one space, and there is none at both ends. No
    /// other character is changed.
    /// </summary>
    /// <param name="value">The text, as it was typed.</param>
    /// <returns>The text on one line; an empty text when the value holds white space only.</returns>
    public static string Clean(string value)
    {
        var line = new StringBuilder(capacity: value.Length);
        bool isBlankBefore = false;
        foreach (char character in value)
        {
            if (char.IsWhiteSpace(c: character))
            {
                isBlankBefore = line.Length > 0;
                continue;
            }

            if (isBlankBefore)
            {
                line.Append(value: Space);
                isBlankBefore = false;
            }

            line.Append(value: character);
        }

        return line.ToString();
    }

    /// <summary>
    /// Tells whether a text holds a character that is never stored: a control character that is no white space,
    /// U+0000 among them, or half of a surrogate pair.
    /// </summary>
    /// <param name="value">The text, as it was typed.</param>
    /// <returns>True when the text holds such a character.</returns>
    public static bool HoldsRefusedCharacter(string value)
    {
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (char.IsControl(c: character) && !char.IsWhiteSpace(c: character))
            {
                return true;
            }

            if (!char.IsSurrogate(c: character))
            {
                continue;
            }

            if (!char.IsSurrogatePair(s: value, index: index))
            {
                return true;
            }

            index++;
        }

        return false;
    }

    private const char Space = ' ';
}
