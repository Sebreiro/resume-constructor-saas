using System;
using System.Collections.Generic;
using System.Linq;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the one link of a caught e-mail the way the page of the app reads it: the path of the page the link
/// opens, and the account id and the token that the link carries in its fragment, after <c>#</c>, as
/// <c>id=…&amp;token=…</c>. A test that follows a link, as a user would, gets the three values from here and
/// sends the id and the token to the route of the page.
/// </summary>
internal static class MailLink
{
    /// <summary>
    /// Reads the link of the body of a caught e-mail. A link is a line of the body that is an absolute
    /// <c>http</c> or <c>https</c> address. The body must hold exactly one, and its fragment must hold an account
    /// id in the form with hyphens and a token that is not empty.
    /// </summary>
    /// <param name="body">The text of a caught e-mail.</param>
    /// <returns>The page path, the account id and the token of the link.</returns>
    /// <exception cref="InvalidOperationException">
    /// The body holds no link or more than one, or the link carries no account id or no token.
    /// </exception>
    internal static Target Parse(string body)
    {
        string[] links =
        [
            .. body.Split(separator: LineEnd)
                    .Select(selector: line => line.Trim())
                    .Where(predicate: IsLink),
        ];
        if (links.Length != 1)
        {
            throw new InvalidOperationException(
                    message: $"The e-mail must hold exactly one link, and it holds {links.Length}.");
        }

        var address = new Uri(uriString: links[0], uriKind: UriKind.Absolute);
        Dictionary<string, string> values = FragmentValues(fragment: address.Fragment);
        if (!values.TryGetValue(key: IdName, value: out string? id)
                || !values.TryGetValue(key: TokenName, value: out string? token)
                || !Guid.TryParseExact(input: id, format: IdFormat, result: out Guid accountId)
                || token.Length == 0)
        {
            throw new InvalidOperationException(
                    message: "The link of the e-mail must carry an account id and a token in its fragment.");
        }

        return new Target(path: address.AbsolutePath, accountId: accountId, token: token);
    }

    private const char LineEnd = '\n';
    private const char FragmentStart = '#';
    private const char PairSeparator = '&';
    private const char ValueSeparator = '=';
    private const string IdName = "id";
    private const string TokenName = "token";
    private const string IdFormat = "D";

    private static bool IsLink(string line)
    {
        return Uri.TryCreate(uriString: line, uriKind: UriKind.Absolute, result: out Uri? address)
                && (string.Equals(a: address.Scheme, b: Uri.UriSchemeHttp, comparisonType: StringComparison.Ordinal)
                        || string.Equals(
                                a: address.Scheme,
                                b: Uri.UriSchemeHttps,
                                comparisonType: StringComparison.Ordinal));
    }

    private static Dictionary<string, string> FragmentValues(string fragment)
    {
        var values = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (string pair in fragment.TrimStart(trimChar: FragmentStart).Split(separator: PairSeparator))
        {
            int separator = pair.IndexOf(value: ValueSeparator, comparisonType: StringComparison.Ordinal);
            if (separator > 0)
            {
                values[pair[..separator]] = Uri.UnescapeDataString(stringToUnescape: pair[(separator + 1)..]);
            }
        }

        return values;
    }

    /// <summary>What the link of an e-mail points at: a page of the app, an account and a token.</summary>
    internal sealed record Target
    {
        /// <summary>Initializes a new instance of the <see cref="Target"/> class.</summary>
        /// <param name="path">The path of the page the link opens, such as <c>/verify-email</c>.</param>
        /// <param name="accountId">The id of the account the link names.</param>
        /// <param name="token">The token of the link, as the page of the app sends it.</param>
        public Target(string path, Guid accountId, string token)
        {
            Path = path;
            AccountId = accountId;
            Token = token;
        }

        /// <summary>Gets the path of the page the link opens, such as <c>/verify-email</c>.</summary>
        public string Path { get; }

        /// <summary>Gets the id of the account the link names.</summary>
        public Guid AccountId { get; }

        /// <summary>Gets the token of the link, as the page of the app sends it.</summary>
        public string Token { get; }

        /// <summary>
        /// Gets the account id as the link writes it, the form with hyphens, which is the text the page of the
        /// app sends.
        /// </summary>
        public string AccountIdText
        {
            get { return AccountId.ToString(format: IdFormat); }
        }
    }
}
