using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the shared rules of a formatted text and of a web address, called directly. Each of them is read as a
/// required and as an optional value: only a missing one is answered in two ways, and everything else is refused alike.
/// A refused value gives no value at all, so nothing of it can be stored in another form.
/// </summary>
public sealed class TextRuleTests
{
    /// <summary>
    /// An optional text without a sign is no text and no broken rule: no list, an empty one, and blanks in one run or
    /// in two.
    /// </summary>
    /// <param name="texts">The texts of the runs, as <see cref="RunsOf"/> reads them.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n\u00A0")]
    [InlineData(" |\t ")]
    public void ReadOptionalText_NoSign_IsNoText(string? texts)
    {
        Accepted(check: TextOf(runs: RunsOf(texts: texts), isRequired: false)).ShouldBeNull();
    }

    /// <summary>A required text without a sign is missing.</summary>
    /// <param name="texts">The texts of the runs, as <see cref="RunsOf"/> reads them.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n\u00A0")]
    [InlineData(" |\t ")]
    public void ReadRequiredText_NoSign_IsRequired(string? texts)
    {
        ShouldBreak(
                check: TextOf(runs: RunsOf(texts: texts), isRequired: true),
                violation: Broken(field: LibraryField.Text, kind: RuleKind.Required));
    }

    /// <summary>A text with a sign is read in its one canonical form.</summary>
    /// <param name="isRequired">Whether the text is required.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadText_Signs_AreReadInTheOneForm(bool isRequired)
    {
        Accepted(check: TextOf(runs: RunsOf(texts: " Led  |a team\n"), isRequired: isRequired))
                .ShouldNotBeNull()
                .Runs.ShouldBe(expected: [Run(text: "Led a team")]);
    }

    /// <summary>A list in which a run is missing is refused; the run is never left out to keep the others.</summary>
    /// <param name="texts">The texts of the runs, as <see cref="RunsOf"/> reads them.</param>
    [Theory]
    [InlineData("null")]
    [InlineData("null| ")]
    [InlineData("Led a team|null")]
    [InlineData("null|null")]
    public void ReadText_MissingRun_IsInvalid(string texts)
    {
        ShouldBreakBothTexts(
                runs: RunsOf(texts: texts),
                violation: Broken(field: LibraryField.Text, kind: RuleKind.Invalid));
    }

    /// <summary>
    /// A text that is over a limit is refused with the limit and is not cut. A text of exactly the limit is accepted.
    /// </summary>
    /// <param name="signs">The number of characters of the text.</param>
    /// <param name="runs">The number of its runs.</param>
    /// <param name="addresses">The number of its links, each with an address of 999 characters.</param>
    /// <param name="limit">The limit that one character, or one run, more passes.</param>
    [Theory]
    [InlineData(2000, 1, 0, 2000)]
    [InlineData(80, 80, 0, 80)]
    [InlineData(4, 4, 4, 4000)]
    public void ReadText_OverALimit_IsTooLong(int signs, int runs, int addresses, int limit)
    {
        bool countsRuns = runs > 1;
        TextRun[] greatest = LongText(signs: signs, runs: runs, addresses: addresses);
        TextRun[] tooLong = LongText(
                signs: signs + 1,
                runs: countsRuns ? runs + 1 : runs,
                addresses: addresses);

        Accepted(check: TextOf(runs: greatest, isRequired: true)).ShouldNotBeNull().Runs.ShouldBe(expected: greatest);
        Accepted(check: TextOf(runs: greatest, isRequired: false)).ShouldNotBeNull().Runs.ShouldBe(expected: greatest);
        ShouldBreakBothTexts(
                runs: tooLong,
                violation: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: limit));
    }

    /// <summary>
    /// A control character and half of a surrogate pair are refused, also in a text with no other sign; they are not
    /// taken out.
    /// </summary>
    /// <param name="sign">The UTF-16 value of the sign.</param>
    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0007)]
    [InlineData(0xD83D)]
    public void ReadText_RefusedCharacter_IsInvalid(int sign)
    {
        RuleViolation violation = Broken(field: LibraryField.Text, kind: RuleKind.Invalid);

        ShouldBreakBothTexts(runs: [Run(text: "Led a team"), Run(text: $"{(char)sign}")], violation: violation);
        ShouldBreakBothTexts(runs: [Run(text: $" {(char)sign} ")], violation: violation);
    }

    /// <summary>A refused address of a link names the link and not the text.</summary>
    /// <param name="link">The address.</param>
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("example.test")]
    [InlineData(" https://example.test")]
    [InlineData("mailto:a@example.test?bcc=b@example.test")]
    public void ReadText_RefusedLink_IsInvalidOnTheLink(string link)
    {
        ShouldBreakBothTexts(
                runs: [Run(text: "site", link: link)],
                violation: Broken(field: LibraryField.TextLink, kind: RuleKind.Invalid));
    }

    /// <summary>An address of a link of more than 1000 characters is too long and names the link.</summary>
    [Fact]
    public void ReadText_LinkOf1001Signs_IsTooLongOnTheLink()
    {
        ShouldBreakBothTexts(
                runs: [Run(text: "site", link: AddressOf(length: 1001))],
                violation: Broken(field: LibraryField.TextLink, kind: RuleKind.TooLong, limit: 1000));
    }

    /// <summary>An optional web address that is left out or blank is none; a required one is missing.</summary>
    /// <param name="value">The address, as it was typed.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n")]
    public void ReadWebAddress_Blank_IsNoneOrRequired(string? value)
    {
        foreach (LibraryField field in _addressFields)
        {
            Accepted(check: AddressOf(field: field, value: value, isRequired: false)).ShouldBeNull();
            ShouldBreak(
                    check: AddressOf(field: field, value: value, isRequired: true),
                    violation: Broken(field: field, kind: RuleKind.Required));
        }
    }

    /// <summary>The address of a web page is kept as it was typed, without the blanks around it.</summary>
    /// <param name="value">The address, as it was typed.</param>
    /// <param name="stored">The address, as it is stored.</param>
    [Theory]
    [InlineData("https://example.test", "https://example.test")]
    [InlineData(" HTTP://Example.test/A?b=c#d\n", "HTTP://Example.test/A?b=c#d")]
    public void ReadWebAddress_WebPage_IsKept(string value, string stored)
    {
        foreach (LibraryField field in _addressFields)
        {
            Accepted(check: AddressOf(field: field, value: value, isRequired: false)).ShouldBe(expected: stored);
            Accepted(check: AddressOf(field: field, value: value, isRequired: true)).ShouldBe(expected: stored);
        }
    }

    /// <summary>An address that is no address of a web page is refused on the field that was named.</summary>
    /// <param name="value">The address, as it was typed.</param>
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("mailto:a@example.test")]
    [InlineData("example.test")]
    [InlineData("https://ada@example.test")]
    [InlineData("https://example.test/a b")]
    [InlineData("https://example.test/a\u0000")]
    public void ReadWebAddress_NoWebPage_IsInvalid(string value)
    {
        ShouldBreakBothAddresses(value: value, kind: RuleKind.Invalid, limit: null);
    }

    /// <summary>An address has at most 1000 characters, and a longer one is too long and not wrong.</summary>
    [Fact]
    public void ReadWebAddress_1001Signs_IsTooLong()
    {
        string longest = AddressOf(length: 1000);

        Accepted(check: AddressOf(field: LibraryField.Link, value: longest, isRequired: false))
                .ShouldBe(expected: longest);
        ShouldBreakBothAddresses(value: AddressOf(length: 1001), kind: RuleKind.TooLong, limit: 1000);
    }

    private const char RunEnd = '|';
    private const string MissingRun = "null";

    private static readonly LibraryField[] _addressFields = [LibraryField.Link, LibraryField.ContactValue];

    /// <summary>
    /// Makes the runs of a request from their texts: nothing is no list, an empty text is an empty list, and otherwise
    /// a line stands between two runs. A run with the text <c>null</c> is a missing one.
    /// </summary>
    private static TextRun?[]? RunsOf(string? texts)
    {
        return texts switch
        {
            null => null,
            "" => [],
            _ =>
            [
                .. texts.Split(separator: RunEnd).Select(selector: text =>
                        string.Equals(a: text, b: MissingRun, comparisonType: StringComparison.Ordinal)
                                ? null
                                : Run(text: text)),
            ],
        };
    }

    /// <summary>Makes a text in its canonical form: bold and plain runs in turn, the first ones with a link.</summary>
    private static TextRun[] LongText(int signs, int runs, int addresses)
    {
        return
        [
            .. Enumerable.Range(start: 0, count: runs).Select(selector: index => new TextRun(
                    text: new string(c: 'a', count: index == 0 ? signs - runs + 1 : 1),
                    isBold: index % 2 == 0,
                    link: index < addresses ? AddressOf(length: 999) : null)),
        ];
    }

    private static string AddressOf(int length)
    {
        return "https://example.test/".PadRight(totalWidth: length, paddingChar: 'a');
    }

    private static TextRun Run(string text, string? link = null)
    {
        return new TextRun(text: text, isBold: false, link: link);
    }

    private static RuleViolation Broken(LibraryField field, RuleKind kind, int? limit = null)
    {
        return new RuleViolation(field: field, kind: kind, limit: limit);
    }

    private static Checked<T?[]> TextOrAddress<T>(ValueReader reader, T? value)
            where T : class
    {
        return reader.Answer<T?[]>(values: [value]);
    }

    private static Checked<FormattedText?[]> TextOf(IReadOnlyList<TextRun?>? runs, bool isRequired)
    {
        var reader = new ValueReader();
        FormattedText? text = isRequired ? reader.ReadRequiredText(runs: runs) : reader.ReadOptionalText(runs: runs);
        return TextOrAddress(reader: reader, value: text);
    }

    private static Checked<string?[]> AddressOf(LibraryField field, string? value, bool isRequired)
    {
        var reader = new ValueReader();
        string? address = isRequired
                ? reader.ReadRequiredWebAddress(field: field, value: value)
                : reader.ReadOptionalWebAddress(field: field, value: value);
        return TextOrAddress(reader: reader, value: address);
    }

    private static T? Accepted<T>(Checked<T?[]> check)
            where T : class
    {
        check.Violations.ShouldBeEmpty();
        return check.Values.ShouldNotBeNull().ShouldHaveSingleItem();
    }

    private static void ShouldBreak<T>(Checked<T?[]> check, RuleViolation violation)
            where T : class
    {
        check.Violations.ShouldBe(expected: [violation]);
        check.Values.ShouldBeNull();
    }

    private static void ShouldBreakBothTexts(IReadOnlyList<TextRun?>? runs, RuleViolation violation)
    {
        ShouldBreak(check: TextOf(runs: runs, isRequired: true), violation: violation);
        ShouldBreak(check: TextOf(runs: runs, isRequired: false), violation: violation);
    }

    private static void ShouldBreakBothAddresses(string value, RuleKind kind, int? limit)
    {
        foreach (LibraryField field in _addressFields)
        {
            RuleViolation violation = Broken(field: field, kind: kind, limit: limit);
            ShouldBreak(check: AddressOf(field: field, value: value, isRequired: true), violation: violation);
            ShouldBreak(check: AddressOf(field: field, value: value, isRequired: false), violation: violation);
        }
    }
}
