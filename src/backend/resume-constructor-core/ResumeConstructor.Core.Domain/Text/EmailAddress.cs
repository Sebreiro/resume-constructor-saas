namespace ResumeConstructor.Core.Domain.Text;

/// <summary>
/// The one rule for an e-mail address. It judges the shape of a text only: whether a mailbox exists, no rule can
/// tell.
/// </summary>
public static class EmailAddress
{
    /// <summary>The greatest length of an e-mail address, in characters.</summary>
    public const int MaxLength = 254;

    /// <summary>
    /// Tells whether a text is an e-mail address. An address has at most <see cref="MaxLength"/> characters and no
    /// white space, has exactly one <c>@</c> with text on both sides, and has a dot in the part after the
    /// <c>@</c> that is neither its first nor its last character. Nothing else is judged: every other character is
    /// allowed, also outside ASCII.
    /// </summary>
    /// <param name="value">The text, without blanks around it.</param>
    /// <returns>True for an address; false for any other text, also for an empty one.</returns>
    public static bool IsAddress(string value)
    {
        if (value.Length > MaxLength)
        {
            return false;
        }

        int at = -1;
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (char.IsWhiteSpace(c: character) || (character == At && at >= 0))
            {
                return false;
            }

            if (character == At)
            {
                at = index;
            }
        }

        return at > 0 && HasDotInside(value: value, start: at + 1);
    }

    private const char At = '@';
    private const char Dot = '.';

    private static bool HasDotInside(string value, int start)
    {
        if (start >= value.Length || value[start] == Dot || value[^1] == Dot)
        {
            return false;
        }

        for (int index = start; index < value.Length; index++)
        {
            if (value[index] == Dot)
            {
                return true;
            }
        }

        return false;
    }
}
