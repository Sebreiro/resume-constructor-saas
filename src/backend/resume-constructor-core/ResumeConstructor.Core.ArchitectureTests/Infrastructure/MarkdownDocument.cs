using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ResumeConstructor.Core.ArchitectureTests.Infrastructure;

/// <summary>One Markdown document of the repository: its text and the relative links in it.</summary>
internal sealed partial class MarkdownDocument
{
    /// <summary>Initializes a new instance of the <see cref="MarkdownDocument"/> class.</summary>
    /// <param name="filePath">The absolute path of the document.</param>
    internal MarkdownDocument(string filePath)
    {
        FilePath = filePath;
        Text = File.ReadAllText(path: filePath);
    }

    /// <summary>Gets the absolute path of the document.</summary>
    internal string FilePath { get; }

    /// <summary>Gets the text of the document.</summary>
    internal string Text { get; }

    /// <summary>
    /// Finds the targets of the relative links outside code blocks and code spans. A link to a web address, a mail
    /// address or a heading of the same document is not a relative link. The fragment of a target is dropped.
    /// </summary>
    /// <returns>The absolute paths the relative links point to.</returns>
    internal IReadOnlyList<string> LinkedPaths()
    {
        string directory = Path.GetDirectoryName(path: FilePath)
                ?? throw new InvalidOperationException(message: $"The document {FilePath} has no folder.");
        return
        [
            .. Link().Matches(input: Prose())
                    .Select(selector: match => match.Groups[groupname: "target"].Value)
                    .Where(predicate: IsRelative)
                    .Select(selector: target => Path.GetFullPath(
                            path: Uri.UnescapeDataString(stringToUnescape: target.Split(separator: '#')[0]),
                            basePath: directory)),
        ];
    }

    /// <summary>
    /// Finds the links that <see cref="LinkedPaths"/> cannot read, so that a test can fail on them instead of
    /// leaving them unchecked: a link that is not a plain inline link, such as a link around an image, a target
    /// with a title in single quotes or a target in angle brackets with a space; a reference-style link
    /// definition; an HTML link; and a target written with a backslash.
    /// </summary>
    /// <returns>The lines that hold such a link, trimmed.</returns>
    internal IReadOnlyList<string> UnreadLinks()
    {
        string prose = Prose();
        IEnumerable<string> backslashes = Link().Matches(input: prose)
                .Where(predicate: match => match.Groups[groupname: "target"].Value.Contains(value: '\\'))
                .Select(selector: match => match.Value);
        IEnumerable<string> unread = Link().Replace(input: prose, replacement: string.Empty)
                .Split(separator: '\n')
                .Where(predicate: line => UnreadLink().IsMatch(input: line))
                .Select(selector: line => line.Trim());
        return [.. backslashes, .. unread];
    }

    /// <summary>
    /// Finds the <c>@path</c> imports outside code blocks and code spans: an <c>@</c> at the start of a line or
    /// after a space or a bracket, followed by a path.
    /// </summary>
    /// <returns>The imports, as written.</returns>
    internal IReadOnlyList<string> Imports()
    {
        return [.. Import().Matches(input: Prose()).Select(selector: match => match.Value.Trim())];
    }

    /// <summary>Finds the text of a second-level section, from its heading to the next heading of that level.</summary>
    /// <param name="heading">The heading text, without the leading <c>##</c>.</param>
    /// <returns>The text of the section, or <see langword="null"/> when the document has no such heading.</returns>
    internal string? Section(string heading)
    {
        string[] lines = Text.Split(separator: '\n');
        int start = Array.FindIndex(
                array: lines,
                match: line => string.Equals(
                        a: line.TrimEnd(),
                        b: $"## {heading}",
                        comparisonType: StringComparison.Ordinal));
        if (start < 0)
        {
            return null;
        }

        IEnumerable<string> body = lines.Skip(count: start + 1)
                .TakeWhile(predicate: line => !line.StartsWith(value: "## ", comparisonType: StringComparison.Ordinal));
        return string.Join(separator: '\n', values: body);
    }

    private string Prose()
    {
        return CodeSpan().Replace(
                input: FencedCode().Replace(input: Text, replacement: string.Empty),
                replacement: string.Empty);
    }

    private static bool IsRelative(string target)
    {
        return !target.Contains(value: "://", comparisonType: StringComparison.Ordinal)
                && !target.StartsWith(value: "mailto:", comparisonType: StringComparison.Ordinal)
                && !target.StartsWith(value: '#');
    }

    [GeneratedRegex("```.*?```", RegexOptions.Singleline, 5000)]
    private static partial Regex FencedCode();

    [GeneratedRegex("`[^`\n]*`", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex CodeSpan();

    [GeneratedRegex("""\[[^\]]*\]\(\s*<?(?<target>[^)\s>]+)>?(\s+"[^"]*")?\s*\)""", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex Link();

    [GeneratedRegex("""\]\(|^\s*\[[^\]]+\]:\s|<a\s[^>]*href""", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex UnreadLink();

    [GeneratedRegex("""(^|[\s(\[])@[A-Za-z0-9_~./-]+""", RegexOptions.ExplicitCapture | RegexOptions.Multiline, 5000)]
    private static partial Regex Import();
}
