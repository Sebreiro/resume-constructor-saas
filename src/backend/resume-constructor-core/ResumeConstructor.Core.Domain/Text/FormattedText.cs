using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ResumeConstructor.Core.Domain.Text;

/// <summary>
/// A text of one paragraph with bold parts and links, as a list of runs in its one canonical form. The form is made
/// by <see cref="Check"/>, and no text outside it can exist, so two texts that say the same with the same marks are
/// equal. A text never changes. Its signs are plain signs: nothing in a text is read as markup or escaped.
/// </summary>
public sealed class FormattedText : IEquatable<FormattedText>
{
    /// <summary>The greatest length of a text, in characters, without its link addresses.</summary>
    public const int MaxTextLength = 2000;

    /// <summary>The greatest number of runs of a text.</summary>
    public const int MaxRuns = 80;

    /// <summary>The greatest length of a text together with its link addresses, in characters.</summary>
    public const int MaxCharacters = 4000;

    /// <summary>Gets the runs of the text, in order. There is at least one, and none is empty.</summary>
    public IReadOnlyList<TextRun> Runs { get; }

    /// <summary>
    /// Makes the canonical form of a list of runs and checks it. In that form each stretch of white space is one
    /// space, also over the edge of two runs, where the first blank gives the space its marks; there is none at both
    /// ends; a space beside a sign that is not bold is not bold; neighbours with the same marks are one run; and no
    /// run is empty. Every other sign stays as it is. The limits are counted on that form, in UTF-16 characters, and
    /// every link of it is checked by <see cref="LinkAddress.IsTextLink"/>.
    /// </summary>
    /// <param name="runs">The runs, as they were typed.</param>
    /// <param name="text">The text in its canonical form, or nothing when something is wrong with it.</param>
    /// <returns>What is wrong with the text, or <see cref="TextProblem.None"/>.</returns>
    public static TextProblem Check(IReadOnlyList<TextRun> runs, out FormattedText? text)
    {
        text = null;
        if (runs.Any(predicate: run => SingleLineText.HoldsRefusedCharacter(value: run.Text)))
        {
            return TextProblem.RefusedCharacter;
        }

        List<Sign> signs = ReadSigns(runs: runs);
        IReadOnlyList<TextRun> canonical = JoinSigns(signs: signs);
        TextProblem problem = CheckLimits(runs: canonical, textLength: signs.Count);
        if (problem is TextProblem.None)
        {
            text = new FormattedText(runs: canonical);
        }

        return problem;
    }

    /// <summary>Tells whether another text has the same runs.</summary>
    /// <param name="other">The other text.</param>
    /// <returns>True when both texts have equal runs in the same order.</returns>
    public bool Equals(FormattedText? other)
    {
        return other is not null && Runs.SequenceEqual(second: other.Runs);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return Equals(other: obj as FormattedText);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (TextRun run in Runs)
        {
            hash.Add(value: run);
        }

        return hash.ToHashCode();
    }

    /// <summary>
    /// Gives back a text that was stored. It is for the data access layer only and checks nothing: what is stored
    /// went through <see cref="Check"/> before.
    /// </summary>
    /// <param name="runs">The stored runs.</param>
    /// <returns>The text.</returns>
    internal static FormattedText FromStored(IReadOnlyList<TextRun> runs)
    {
        return new FormattedText(runs: [.. runs]);
    }

    private const char Space = ' ';

    private FormattedText(IReadOnlyList<TextRun> runs)
    {
        Runs = runs;
    }

    private static TextProblem CheckLimits(IReadOnlyList<TextRun> runs, int textLength)
    {
        if (textLength == 0)
        {
            return TextProblem.Empty;
        }

        if (textLength > MaxTextLength)
        {
            return TextProblem.TooLong;
        }

        if (runs.Count > MaxRuns)
        {
            return TextProblem.TooManyRuns;
        }

        string[] links = [.. runs.Select(selector: run => run.Link).OfType<string>()];
        if (links.Any(predicate: link => link.Length > LinkAddress.MaxLength))
        {
            return TextProblem.LinkTooLong;
        }

        if (!links.All(predicate: LinkAddress.IsTextLink))
        {
            return TextProblem.LinkRefused;
        }

        int addressLength = links.Sum(selector: link => link.Length);
        return textLength + addressLength > MaxCharacters ? TextProblem.TooManyCharacters : TextProblem.None;
    }

    private static List<Sign> ReadSigns(IReadOnlyList<TextRun> runs)
    {
        List<Sign> signs = [];
        foreach (TextRun run in runs)
        {
            foreach (char character in run.Text)
            {
                bool isBlank = char.IsWhiteSpace(c: character);
                if (!isBlank || (signs.Count > 0 && signs[^1].Character != Space))
                {
                    signs.Add(item: new Sign(
                            character: isBlank ? Space : character,
                            isBold: run.IsBold,
                            link: run.Link));
                }
            }
        }

        if (signs.Count > 0 && signs[^1].Character == Space)
        {
            signs.RemoveAt(index: signs.Count - 1);
        }

        return signs;
    }

    private static IReadOnlyList<TextRun> JoinSigns(List<Sign> signs)
    {
        List<TextRun> runs = [];
        var text = new StringBuilder();
        for (int index = 0; index < signs.Count; index++)
        {
            bool isBold = IsBold(signs: signs, index: index);
            string? link = signs[index].Link;
            text.Append(value: signs[index].Character);
            bool isLast = index == signs.Count - 1
                    || isBold != IsBold(signs: signs, index: index + 1)
                    || !string.Equals(a: link, b: signs[index + 1].Link, comparisonType: StringComparison.Ordinal);
            if (isLast)
            {
                runs.Add(item: new TextRun(text: text.ToString(), isBold: isBold, link: link));
                text.Clear();
            }
        }

        return [.. runs];
    }

    private static bool IsBold(List<Sign> signs, int index)
    {
        Sign sign = signs[index];
        return sign.IsBold && (sign.Character != Space || (signs[index - 1].IsBold && signs[index + 1].IsBold));
    }

    private readonly struct Sign
    {
        public Sign(char character, bool isBold, string? link)
        {
            Character = character;
            IsBold = isBold;
            Link = link;
        }

        public char Character { get; }

        public bool IsBold { get; }

        public string? Link { get; }
    }
}
