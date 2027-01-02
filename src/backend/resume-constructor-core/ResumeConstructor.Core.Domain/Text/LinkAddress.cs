using System;
using System.Linq;

namespace ResumeConstructor.Core.Domain.Text;

/// <summary>
/// The one rule for a link address. An address is stored exactly as it was checked, and every place that shows it
/// as a live link trusts the stored form, so the rule names what is allowed and refuses everything else.
/// </summary>
public static class LinkAddress
{
    /// <summary>The greatest length of a link address, in characters.</summary>
    public const int MaxLength = 1000;

    /// <summary>
    /// Tells whether a text is the address of a web page: an absolute address with the scheme <c>https</c> or
    /// <c>http</c>, in any letter case, and with a host. An address with a user name is refused, because the name
    /// can look like a host; so is one with a backslash, because a browser reads it as a slash and could go to
    /// another host than the one checked here. White space, control characters and half of a surrogate pair are
    /// refused, and so is an address of more than <see cref="MaxLength"/> characters.
    /// </summary>
    /// <param name="value">The text, without blanks around it.</param>
    /// <returns>True for the address of a web page.</returns>
    public static bool IsWebAddress(string value)
    {
        return HoldsAllowedSignsOnly(value: value)
                && (HasWebHost(value: value, start: HttpsStart) || HasWebHost(value: value, start: HttpStart));
    }

    /// <summary>
    /// Tells whether a text is an address a formatted text may link to: the address of a web page, as
    /// <see cref="IsWebAddress"/> says, or <c>mailto:</c> with exactly one e-mail address, as
    /// <see cref="EmailAddress.IsAddress"/> says, so a mail link reaches one person. An encoded sign in the e-mail
    /// address is refused, because a mail program decodes it and may find a second address there. A comma or a
    /// semicolon in it is refused too, because a mail program reads it as the end of one address. After a <c>?</c> only
    /// the parts <c>subject</c> and <c>body</c> may follow, in any letter case, because others, such as <c>bcc</c>, add
    /// people. At least one of them follows a <c>?</c>, and none is empty.
    /// </summary>
    /// <param name="value">The text, without blanks around it.</param>
    /// <returns>True for an address a text may link to.</returns>
    public static bool IsTextLink(string value)
    {
        return IsWebAddress(value: value) || (HoldsAllowedSignsOnly(value: value) && HasMailbox(value: value));
    }

    private const string HttpsStart = "https://";
    private const string HttpStart = "http://";
    private const string MailStart = "mailto:";
    private const char Backslash = '\\';
    private const char UserNameEnd = '@';
    private const char QueryStart = '?';
    private const char QueryPartEnd = '&';
    private const char QueryNameEnd = '=';
    private const char EncodedSign = '%';
    private const char Comma = ',';
    private const char Semicolon = ';';
    private const string SubjectName = "subject";
    private const string BodyName = "body";
    private const string LineFeed = "%0A";
    private const string CarriageReturn = "%0D";

    private static bool HoldsAllowedSignsOnly(string value)
    {
        if (value.Length > MaxLength || SingleLineText.HoldsRefusedCharacter(value: value))
        {
            return false;
        }

        foreach (char character in value)
        {
            if (char.IsWhiteSpace(c: character) || character == Backslash)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasWebHost(string value, string start)
    {
        if (!value.StartsWith(value: start, comparisonType: StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string rest = value[start.Length..];
        int end = rest.AsSpan().IndexOfAny(value0: '/', value1: QueryStart, value2: '#');
        string authority = end < 0 ? rest : rest[..end];
        return authority.Length > 0
                && !authority.Contains(value: UserNameEnd)
                && Uri.TryCreate(uriString: value, uriKind: UriKind.Absolute, result: out Uri? address)
                && IsWebScheme(scheme: address.Scheme)
                && address.Host.Length > 0
                && address.UserInfo.Length == 0;
    }

    private static bool IsWebScheme(string scheme)
    {
        return string.Equals(a: scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal)
                || string.Equals(a: scheme, b: Uri.UriSchemeHttp, comparisonType: StringComparison.Ordinal);
    }

    private static bool HasMailbox(string value)
    {
        if (!value.StartsWith(value: MailStart, comparisonType: StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string rest = value[MailStart.Length..];
        int end = rest.IndexOf(value: QueryStart, comparisonType: StringComparison.Ordinal);
        string mailbox = end < 0 ? rest : rest[..end];
        return mailbox.AsSpan().IndexOfAny(value0: EncodedSign, value1: Comma, value2: Semicolon) < 0
                && EmailAddress.IsAddress(value: mailbox)
                && (end < 0 || rest[(end + 1)..].Split(separator: QueryPartEnd).All(predicate: AddsNobody));
    }

    /// <summary>
    /// Tells whether a part after the <c>?</c> of a mail link is the subject or the body. The name is compared as it is
    /// written, so an encoded one is refused. A subject with an encoded line break is refused too: a mail program that
    /// decodes it could read the next line as a header of its own, such as another recipient.
    /// </summary>
    private static bool AddsNobody(string part)
    {
        string name = part.Split(separator: QueryNameEnd, count: 2)[0];
        return string.Equals(a: name, b: BodyName, comparisonType: StringComparison.OrdinalIgnoreCase)
                || (string.Equals(a: name, b: SubjectName, comparisonType: StringComparison.OrdinalIgnoreCase)
                        && !part.Contains(value: LineFeed, comparisonType: StringComparison.OrdinalIgnoreCase)
                        && !part.Contains(value: CarriageReturn, comparisonType: StringComparison.OrdinalIgnoreCase));
    }
}
