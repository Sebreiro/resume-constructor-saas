using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the rules of a formatted text, called directly: its one canonical form, the signs it keeps, the signs
/// it refuses and its limits. The web app makes the same form, and its tests use the same cases.
/// </summary>
public sealed class FormattedTextTests
{
    /// <summary>Neighbours with the same marks are one run.</summary>
    [Fact]
    public void Check_NeighboursWithTheSameMarks_AreJoined()
    {
        Canonical(Plain(text: "Led "), Plain(text: "a team"), Bold(text: "of "), Bold(text: "five"))
                .ShouldBe(expected: [Plain(text: "Led a team"), Bold(text: "of five")]);
    }

    /// <summary>A run with no text is dropped, and the runs around it are joined.</summary>
    [Fact]
    public void Check_EmptyRuns_AreDropped()
    {
        Canonical(Plain(text: string.Empty), Plain(text: "one"), Bold(text: string.Empty), Plain(text: "two"))
                .ShouldBe(expected: [Plain(text: "onetwo")]);
    }

    /// <summary>White space before the first and after the last sign is removed, also when it is a whole run.</summary>
    [Fact]
    public void Check_BlanksAtBothEnds_AreRemoved()
    {
        Canonical(Bold(text: " \u00A0"), Plain(text: "  one two "), Bold(text: "\n"))
                .ShouldBe(expected: [Plain(text: "one two")]);
    }

    /// <summary>A text is one paragraph: a line break and a tab are one space.</summary>
    [Fact]
    public void Check_LineBreakAndTab_BecomeOneSpace()
    {
        Canonical(Plain(text: "one\r\ntwo\tthree\u2028four"))
                .ShouldBe(expected: [Plain(text: "one two three four")]);
    }

    /// <summary>A stretch of white space that runs over the edge of a run is one space.</summary>
    [Fact]
    public void Check_BlanksAcrossTwoRuns_BecomeOneSpace()
    {
        Canonical(Plain(text: "one "), Bold(text: "  two"))
                .ShouldBe(expected: [Plain(text: "one "), Bold(text: "two")]);
    }

    /// <summary>A space beside a sign that is not bold is not bold, because nobody can see a bold space.</summary>
    [Fact]
    public void Check_SpaceAtTheEdgeOfABoldRun_IsNotBold()
    {
        IReadOnlyList<TextRun> spaceInBold = Canonical(Bold(text: "bold "), Plain(text: "next"));

        spaceInBold.ShouldBe(expected: [Bold(text: "bold"), Plain(text: " next")]);
        spaceInBold.ShouldBe(expected: Canonical(Bold(text: "bold"), Plain(text: " next")));
        Canonical(Plain(text: "last"), Bold(text: " bold text"))
                .ShouldBe(expected: [Plain(text: "last "), Bold(text: "bold text")]);
    }

    /// <summary>
    /// A stretch of white space over two runs keeps the link of its first sign, and a link stays apart from a text
    /// beside it.
    /// </summary>
    [Fact]
    public void Check_BlanksAtTheEdgeOfALink_KeepTheLinkOfTheFirst()
    {
        Canonical(Link(text: "site "), Plain(text: " next"))
                .ShouldBe(expected: [Link(text: "site "), Plain(text: "next")]);
        Canonical(Plain(text: "see "), Link(text: " site"))
                .ShouldBe(expected: [Plain(text: "see "), Link(text: "site")]);
    }

    /// <summary>The canonical form of a canonical text is the same text.</summary>
    /// <param name="runs">The runs, each as its mark (p plain, b bold, l link), a colon and its text.</param>
    [Theory]
    [InlineData("p:Led a team", "b:of five")]
    [InlineData("p:onetwo")]
    [InlineData("p:one two")]
    [InlineData("p:one two three four")]
    [InlineData("p:one ", "b:two")]
    [InlineData("b:bold", "p: next")]
    [InlineData("p:last ", "b:bold text")]
    [InlineData("l:site ", "p:next")]
    [InlineData("p:see ", "l:site")]
    [InlineData("b:bold", "p: ", "b:bold")]
    public void Check_CanonicalText_StaysTheSame(params string[] runs)
    {
        TextRun[] canonical = [.. runs.Select(selector: Parse)];

        Canonical(runs: canonical).ShouldBe(expected: canonical);
    }

    /// <summary>Nothing in a text is markup: a text that looks like code keeps every sign.</summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("<b>x</b>")]
    [InlineData("**x**")]
    [InlineData("{{x}}")]
    [InlineData("&lt;script&gt; \\n %20")]
    [InlineData("'single' and \"double\"")]
    [InlineData("\u2018single\u2019 and \u201Cdouble\u201D")]
    [InlineData("\U0001F468\u200D\U0001F469\u200D\U0001F467 \U0001F44D\U0001F3FD")]
    [InlineData("\u0645\u0647\u0646\u062F\u0633 \u0628\u0631\u0645\u062C\u064A\u0627\u062A")]
    [InlineData("\u05DE\u05D4\u05E0\u05D3\u05E1 \u05EA\u05D5\u05DB\u05E0\u05D4")]
    [InlineData("e\u0301 and \u00E9")]
    public void Check_TextThatLooksLikeCode_KeepsEverySign(string text)
    {
        Canonical(Plain(text: text)).ShouldBe(expected: [Plain(text: text)]);
    }

    /// <summary>
    /// A control character that is no white space, U+0000 and half of a surrogate pair are refused, also when the
    /// two halves of a pair stand in two runs.
    /// </summary>
    /// <param name="first">The UTF-16 values of the first run, after one letter.</param>
    /// <param name="second">The UTF-16 values of the second run, before one letter.</param>
    [Theory]
    [InlineData(new[] { 0x0000 }, new int[0])]
    [InlineData(new[] { 0x0007 }, new int[0])]
    [InlineData(new[] { 0x001B }, new int[0])]
    [InlineData(new[] { 0x009F }, new int[0])]
    [InlineData(new[] { 0xD83D }, new int[0])]
    [InlineData(new int[0], new[] { 0xDE00 })]
    [InlineData(new[] { 0xDE00, 0xD83D }, new int[0])]
    [InlineData(new[] { 0xD83D }, new[] { 0xDE00 })]
    public void Check_RefusedCharacter_IsRefused(int[] first, int[] second)
    {
        Problem(Plain(text: "a" + Signs(values: first)), Plain(text: Signs(values: second) + "b"))
                .ShouldBe(expected: TextProblem.RefusedCharacter);
    }

    /// <summary>
    /// A one-line text is cleaned by the same rule as a formatted text with one plain run, so both treat white space
    /// alike.
    /// </summary>
    /// <param name="value">The text, as it was typed.</param>
    /// <param name="expected">The text on one line.</param>
    [Theory]
    [InlineData("  Ada   Lovelace ", "Ada Lovelace")]
    [InlineData("Ada\r\n\tLovelace", "Ada Lovelace")]
    [InlineData("\u00A0Ada\u2003Lovelace\u2028", "Ada Lovelace")]
    [InlineData("<b> **x**", "<b> **x**")]
    public void Clean_WhiteSpace_BecomesSingleSpaces(string value, string expected)
    {
        SingleLineText.Clean(value: value).ShouldBe(expected: expected);
        SingleLineText.Clean(value: expected).ShouldBe(expected: expected);
        Canonical(Plain(text: value)).ShouldBe(expected: [Plain(text: expected)]);
    }

    /// <summary>A one-line text of white space only is cleaned to an empty text.</summary>
    [Fact]
    public void Clean_OnlyBlanks_IsEmpty()
    {
        SingleLineText.Clean(value: " \t\n").ShouldBeEmpty();
    }

    /// <summary>A text of white space only is empty.</summary>
    [Fact]
    public void Check_OnlyBlanks_IsEmpty()
    {
        Problem(Plain(text: " \t"), Bold(text: "\n")).ShouldBe(expected: TextProblem.Empty);
    }

    /// <summary>A text without a run is empty.</summary>
    [Fact]
    public void Check_NoRuns_IsEmpty()
    {
        Problem().ShouldBe(expected: TextProblem.Empty);
    }

    /// <summary>The greatest length is counted on the canonical form, so blanks that go away do not count.</summary>
    [Fact]
    public void Check_TextOf2000Signs_IsAccepted()
    {
        string text = Repeated(sign: 'a', count: 2000);

        Canonical(Plain(text: "  " + text + "  ")).ShouldBe(expected: [Plain(text: text)]);
    }

    /// <summary>A text of one sign more than the greatest length is refused, also when it is cut into runs.</summary>
    [Fact]
    public void Check_TextOf2001Signs_IsTooLong()
    {
        Problem(Plain(text: Repeated(sign: 'a', count: 1000)), Bold(text: Repeated(sign: 'b', count: 1001)))
                .ShouldBe(expected: TextProblem.TooLong);
    }

    /// <summary>A text has at most 80 runs in its canonical form.</summary>
    [Fact]
    public void Check_81Runs_IsRefused()
    {
        TextRun[] runs = [.. Enumerable.Range(start: 0, count: 81).Select(selector: Alternate)];

        Problem(runs: runs).ShouldBe(expected: TextProblem.TooManyRuns);
        Canonical(runs: runs[..80]).Count.ShouldBe(expected: 80);
    }

    /// <summary>The text and its link addresses together have at most 4000 characters.</summary>
    [Fact]
    public void Check_MoreThan4000SignsWithAddresses_IsRefused()
    {
        TextRun[] links = [.. "abcd".Select(selector: LongLink)];

        Canonical(runs: links).Count.ShouldBe(expected: 4);
        Problem(runs: [.. links, Plain(text: "x")]).ShouldBe(expected: TextProblem.TooManyCharacters);
    }

    /// <summary>A text with a link address that may not be stored is refused.</summary>
    /// <param name="link">The address of the link.</param>
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Check_RefusedLinkAddress_IsRefused(string link)
    {
        Problem(Plain(text: "see "), new TextRun(text: "site", isBold: true, link: link))
                .ShouldBe(expected: TextProblem.LinkRefused);
    }

    /// <summary>A link address of one sign more than the greatest length has a problem of its own.</summary>
    [Fact]
    public void Check_LinkOf1001Signs_IsTooLong()
    {
        string link = $"{Address}/".PadRight(totalWidth: 1001, paddingChar: 'a');

        Problem(new TextRun(text: "site", isBold: false, link: link)).ShouldBe(expected: TextProblem.LinkTooLong);
        Canonical(new TextRun(text: "site", isBold: false, link: link[..1000])).Count.ShouldBe(expected: 1);
    }

    /// <summary>A refused text gives its problem and no text.</summary>
    [Fact]
    public void Check_RefusedText_GivesNoText()
    {
        FormattedText.Check(runs: [], text: out FormattedText? text);

        text.ShouldBeNull();
    }

    /// <summary>
    /// Two texts with the same runs are equal and have one hash code; another text, another mark and nothing are not
    /// equal to them.
    /// </summary>
    [Fact]
    public void Equals_SameRuns_IsTrueAndHashesAgree()
    {
        FormattedText text = Accepted(Plain(text: "one "), Bold(text: "two"));
        FormattedText same = Accepted(Plain(text: "one"), Plain(text: " "), Bold(text: "two"));
        object sameAsObject = same;

        text.Equals(other: same).ShouldBeTrue();
        text.Equals(obj: sameAsObject).ShouldBeTrue();
        text.GetHashCode().ShouldBe(expected: same.GetHashCode());
        text.Equals(other: Accepted(Plain(text: "one two"))).ShouldBeFalse();
        text.Equals(other: Accepted(Plain(text: "one "), Link(text: "two"))).ShouldBeFalse();
        text.Equals(other: null).ShouldBeFalse();
    }

    /// <summary>A stored text is read back as it was stored, and equals the text it was stored from.</summary>
    [Fact]
    public void FromStored_RunsOfAText_EqualTheText()
    {
        FormattedText text = Accepted(Plain(text: "one "), Link(text: "two"));

        FormattedText.FromStored(runs: [Plain(text: "one "), Link(text: "two")]).ShouldBe(expected: text);
    }

    private const string Address = "https://example.test";

    private static TextRun Plain(string text)
    {
        return new TextRun(text: text, isBold: false, link: null);
    }

    private static TextRun Bold(string text)
    {
        return new TextRun(text: text, isBold: true, link: null);
    }

    private static TextRun Link(string text)
    {
        return new TextRun(text: text, isBold: false, link: Address);
    }

    private static TextRun Parse(string run)
    {
        string text = run[2..];
        return run[0] switch
        {
            'b' => Bold(text: text),
            'l' => Link(text: text),
            _ => Plain(text: text),
        };
    }

    private static TextRun Alternate(int index)
    {
        return index % 2 == 0 ? Plain(text: "a") : Bold(text: "b");
    }

    private static TextRun LongLink(char sign)
    {
        string path = Repeated(sign: sign, count: 999 - Address.Length - 1);
        return new TextRun(text: sign.ToString(), isBold: false, link: $"{Address}/{path}");
    }

    private static string Repeated(char sign, int count)
    {
        return new string(c: sign, count: count);
    }

    private static string Signs(int[] values)
    {
        return string.Concat(values: values.Select(selector: value => (char)value));
    }

    private static TextProblem Problem(params TextRun[] runs)
    {
        return FormattedText.Check(runs: runs, text: out _);
    }

    private static FormattedText Accepted(params TextRun[] runs)
    {
        FormattedText.Check(runs: runs, text: out FormattedText? text).ShouldBe(expected: TextProblem.None);
        return text.ShouldNotBeNull();
    }

    private static IReadOnlyList<TextRun> Canonical(params TextRun[] runs)
    {
        return Accepted(runs: runs).Runs;
    }
}
