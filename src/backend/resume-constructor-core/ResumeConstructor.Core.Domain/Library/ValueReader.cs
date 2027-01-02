using System.Collections.Generic;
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

    private readonly List<RuleViolation> _violations = [];
}
