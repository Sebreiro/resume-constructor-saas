using System;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The rules of the values of an account request, written by hand: an e-mail address, a password and a language
/// code. Each method answers the rule its value breaks, or nothing when the value keeps the rule. The class holds
/// no state and reads no setting: the lengths of a password are arguments.
/// </summary>
internal static class AccountRules
{
    /// <summary>The greatest length of an e-mail address, in characters.</summary>
    internal const int MaxEmailLength = 254;

    /// <summary>
    /// Checks an e-mail address, which the caller has trimmed. An address is not empty, has at most 254
    /// characters and no white space, has exactly one <c>@</c> with text on both sides, and has a dot in the part
    /// after the <c>@</c> that is neither its first nor its last character. Nothing else is judged: every other
    /// character is allowed, also outside ASCII.
    /// </summary>
    /// <param name="email">The address, without blanks around it.</param>
    /// <returns>
    /// <see cref="FieldErrorKind.Required"/> for an empty address, <see cref="FieldErrorKind.InvalidEmail"/> for
    /// any other text that is not an address, and nothing for an address.
    /// </returns>
    internal static FieldErrorKind? CheckEmail(string email)
    {
        if (email.Length == 0)
        {
            return FieldErrorKind.Required;
        }

        return IsAddress(email: email) ? null : FieldErrorKind.InvalidEmail;
    }

    /// <summary>
    /// Checks a password: it is not empty, and its length, counted in UTF-16 characters as a browser counts it,
    /// lies between the two given lengths, both included. Nothing is judged about its content.
    /// </summary>
    /// <param name="password">The password, as it was typed.</param>
    /// <param name="minLength">The least length a password may have.</param>
    /// <param name="maxLength">The greatest length a password may have.</param>
    /// <returns>
    /// <see cref="FieldErrorKind.Required"/> for an empty password, <see cref="FieldErrorKind.TooShort"/> or
    /// <see cref="FieldErrorKind.TooLong"/> for a length outside the two lengths, and nothing otherwise.
    /// </returns>
    internal static FieldErrorKind? CheckPassword(string password, int minLength, int maxLength)
    {
        if (password.Length == 0)
        {
            return FieldErrorKind.Required;
        }

        if (password.Length < minLength)
        {
            return FieldErrorKind.TooShort;
        }

        return password.Length > maxLength ? FieldErrorKind.TooLong : null;
    }

    /// <summary>
    /// Checks the shape of a language code: two or three lower-case letters of ASCII, and after them nothing or
    /// one hyphen with two to eight letters or digits of ASCII, such as <c>en</c>, <c>fil</c>, <c>pt-BR</c> or
    /// <c>es-419</c>. The rule judges the shape only: a code of a language the product has no texts for keeps it.
    /// </summary>
    /// <param name="language">The language code.</param>
    /// <returns><see cref="FieldErrorKind.Invalid"/> for a text of another shape, and nothing otherwise.</returns>
    internal static FieldErrorKind? CheckLanguage(string language)
    {
        int hyphen = language.IndexOf(value: Hyphen, comparisonType: StringComparison.Ordinal);
        string primary = hyphen < 0 ? language : language[..hyphen];
        bool isValid = IsPrimaryPart(text: primary) && (hyphen < 0 || IsSecondPart(text: language[(hyphen + 1)..]));
        return isValid ? null : FieldErrorKind.Invalid;
    }

    private const int MinPrimaryLength = 2;
    private const int MaxPrimaryLength = 3;
    private const int MinSecondLength = 2;
    private const int MaxSecondLength = 8;
    private const char At = '@';
    private const char Dot = '.';
    private const char Hyphen = '-';

    private static bool IsAddress(string email)
    {
        if (email.Length > MaxEmailLength)
        {
            return false;
        }

        int at = -1;
        for (int index = 0; index < email.Length; index++)
        {
            char character = email[index];
            if (char.IsWhiteSpace(c: character) || (character == At && at >= 0))
            {
                return false;
            }

            if (character == At)
            {
                at = index;
            }
        }

        return at > 0 && HasDotInside(email: email, start: at + 1);
    }

    private static bool HasDotInside(string email, int start)
    {
        if (start >= email.Length || email[start] == Dot || email[^1] == Dot)
        {
            return false;
        }

        for (int index = start; index < email.Length; index++)
        {
            if (email[index] == Dot)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPrimaryPart(string text)
    {
        if (text.Length is < MinPrimaryLength or > MaxPrimaryLength)
        {
            return false;
        }

        foreach (char character in text)
        {
            if (!char.IsAsciiLetterLower(c: character))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSecondPart(string text)
    {
        if (text.Length is < MinSecondLength or > MaxSecondLength)
        {
            return false;
        }

        foreach (char character in text)
        {
            if (!char.IsAsciiLetterOrDigit(c: character))
            {
                return false;
            }
        }

        return true;
    }
}
