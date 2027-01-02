using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// Reads the values of one form, each in the form in which it is stored, and collects every rule they break. A value
/// that broke a rule is read as an empty one, and then <see cref="Answer"/> gives no values.
/// </summary>
internal sealed class ValueReader
{
    /// <summary>Reads a text on one line that must be given.</summary>
    /// <param name="field">The field of the text.</param>
    /// <param name="value">The text, as it was typed.</param>
    /// <param name="limit">The greatest length of the text.</param>
    /// <returns>The text on one line.</returns>
    internal string ReadRequired(LibraryField field, string? value, int limit)
    {
        string? line = ReadOptional(field: field, value: value, limit: limit);
        if (line is null)
        {
            Refuse(field: field, kind: RuleKind.Required);
        }

        return line ?? string.Empty;
    }

    /// <summary>Reads a text on one line that may be left out.</summary>
    /// <param name="field">The field of the text.</param>
    /// <param name="value">The text, as it was typed.</param>
    /// <param name="limit">The greatest length of the text.</param>
    /// <returns>The text on one line, or nothing when it holds white space only.</returns>
    internal string? ReadOptional(LibraryField field, string? value, int limit)
    {
        string line = SingleLineText.Clean(value: value ?? string.Empty);
        if (SingleLineText.HoldsRefusedCharacter(value: line))
        {
            Refuse(field: field, kind: RuleKind.Invalid);
        }
        else if (line.Length > limit)
        {
            Refuse(field: field, kind: RuleKind.TooLong, limit: limit);
        }

        return line.Length == 0 ? null : line;
    }

    /// <summary>Reads a date in its written form.</summary>
    /// <param name="field">The field of the date.</param>
    /// <param name="value">The date, as it was given.</param>
    /// <returns>The date, or nothing when it is left out or is none.</returns>
    internal PartialDate? ReadDate(LibraryField field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value: value))
        {
            return null;
        }

        if (!PartialDate.TryParse(value: value, date: out PartialDate? date))
        {
            Refuse(field: field, kind: RuleKind.Invalid);
        }

        return date;
    }

    /// <summary>
    /// Reads two dates in their written form. An end before its start is refused on the end; the two are compared by
    /// their years only when one of them has no month. While a date is missing nothing is compared, and neither date is
    /// required or made up from the other one.
    /// </summary>
    /// <param name="startField">The field of the start.</param>
    /// <param name="start">The start, as it was given.</param>
    /// <param name="endField">The field of the end.</param>
    /// <param name="end">The end, as it was given.</param>
    /// <returns>Both dates; one that is left out or is none is nothing.</returns>
    internal (PartialDate? Start, PartialDate? End) ReadDates(
            LibraryField startField,
            string? start,
            LibraryField endField,
            string? end)
    {
        PartialDate? startDate = ReadDate(field: startField, value: start);
        PartialDate? endDate = ReadDate(field: endField, value: end);
        if (startDate is not null && endDate is not null && endDate.IsBefore(other: startDate))
        {
            Refuse(field: endField, kind: RuleKind.Invalid);
        }

        return (startDate, endDate);
    }

    /// <summary>Reads the address of a web page that must be given.</summary>
    /// <param name="field">The field of the address.</param>
    /// <param name="value">The address, as it was typed.</param>
    /// <returns>The address without the blanks around it.</returns>
    internal string ReadRequiredWebAddress(LibraryField field, string? value)
    {
        string? address = ReadOptionalWebAddress(field: field, value: value);
        if (address is null)
        {
            Refuse(field: field, kind: RuleKind.Required);
        }

        return address ?? string.Empty;
    }

    /// <summary>
    /// Reads the address of a web page that may be left out. Only the blanks around it go away; what is left is refused
    /// when it is too long or is no address of a web page, as <see cref="LinkAddress.IsWebAddress"/> says.
    /// </summary>
    /// <param name="field">The field of the address.</param>
    /// <param name="value">The address, as it was typed.</param>
    /// <returns>The address, or nothing when it is left out or blank.</returns>
    internal string? ReadOptionalWebAddress(LibraryField field, string? value)
    {
        string address = value?.Trim() ?? string.Empty;
        if (address.Length == 0)
        {
            return null;
        }

        if (address.Length > LinkAddress.MaxLength)
        {
            Refuse(field: field, kind: RuleKind.TooLong, limit: LinkAddress.MaxLength);
        }
        else if (!LinkAddress.IsWebAddress(value: address))
        {
            Refuse(field: field, kind: RuleKind.Invalid);
        }

        return address;
    }

    /// <summary>Reads a formatted text that must be given.</summary>
    /// <param name="runs">The runs, as they were typed; nothing stands for no list and for a missing run.</param>
    /// <returns>The text in its canonical form, or a stand-in when it broke a rule.</returns>
    internal FormattedText ReadRequiredText(IReadOnlyList<TextRun?>? runs)
    {
        return ReadText(runs: runs, isRequired: true) ?? _standInText;
    }

    /// <summary>
    /// Reads a formatted text that may be left out. No list, an empty one and runs of blanks only are no text, so there
    /// is one form of it. Every other rule holds as for a required text.
    /// </summary>
    /// <param name="runs">The runs, as they were typed; nothing stands for no list and for a missing run.</param>
    /// <returns>The text in its canonical form, or nothing when it is left out or broke a rule.</returns>
    internal FormattedText? ReadOptionalText(IReadOnlyList<TextRun?>? runs)
    {
        return ReadText(runs: runs, isRequired: false);
    }

    /// <summary>Notes a broken rule.</summary>
    /// <param name="field">The field whose value broke the rule.</param>
    /// <param name="kind">The rule that is broken.</param>
    /// <param name="limit">The limit of a value that is too long.</param>
    internal void Refuse(LibraryField field, RuleKind kind, int? limit = null)
    {
        _violations.Add(item: new RuleViolation(field: field, kind: kind, limit: limit));
    }

    /// <summary>Gives the answer of the check.</summary>
    /// <typeparam name="T">The type of the checked values.</typeparam>
    /// <param name="values">The values that were read.</param>
    /// <returns>The values, or the broken rules when there is one.</returns>
    internal Checked<T> Answer<T>(T values)
            where T : class
    {
        return _violations.Count == 0
                ? new Checked<T>(values: values)
                : new Checked<T>(violations: [.. _violations]);
    }

    private static readonly FormattedText _standInText = MakeStandInText();

    private readonly List<RuleViolation> _violations = [];

    /// <summary>
    /// Makes the text that stands for a required one that broke a rule. It never leaves the check, because
    /// <see cref="Answer"/> gives no values then.
    /// </summary>
    private static FormattedText MakeStandInText()
    {
        FormattedText.Check(runs: [new TextRun(text: "-", isBold: false, link: null)], text: out FormattedText? text);
        return text ?? throw new InvalidOperationException(message: "The stand-in of a text broke a rule.");
    }

    /// <summary>
    /// Reads a formatted text. A missing run is refused before the text is checked, so the other runs are never taken
    /// for the whole text. A text without a sign breaks a rule only when it is required.
    /// </summary>
    private FormattedText? ReadText(IReadOnlyList<TextRun?>? runs, bool isRequired)
    {
        IReadOnlyList<TextRun?> typed = runs ?? [];
        TextRun[] known = [.. typed.OfType<TextRun>()];
        if (known.Length < typed.Count)
        {
            Refuse(field: LibraryField.Text, kind: RuleKind.Invalid);
            return null;
        }

        TextProblem problem = FormattedText.Check(runs: known, text: out FormattedText? text);
        bool isMissing = problem is TextProblem.Empty && !isRequired;
        if (text is null && !isMissing)
        {
            _violations.Add(item: TextRules.ViolationOf(problem: problem));
        }

        return text;
    }
}
