using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ResumeConstructor.Core.Domain.Dates;

/// <summary>
/// A date as a person writes it in a resume: a year with an optional month. It is no moment, so it has no day, no
/// time and no time zone. Its written form is <c>YYYY-MM</c>, or <c>YYYY</c> without a month. A date never changes,
/// and two dates are equal when their years and their months are.
/// </summary>
public sealed record PartialDate
{
    /// <summary>The earliest year of a date.</summary>
    public const int MinYear = 1900;

    /// <summary>The latest year of a date.</summary>
    public const int MaxYear = 2100;

    /// <summary>Creates a date.</summary>
    /// <param name="year">The year, from <see cref="MinYear"/> to <see cref="MaxYear"/>.</param>
    /// <param name="month">The month, from 1 to 12, or nothing when only the year is known.</param>
    /// <exception cref="ArgumentOutOfRangeException">The year or the month is out of its range.</exception>
    public PartialDate(int year, int? month)
    {
        if (!IsYear(year: year))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(year));
        }

        if (month is int number && !IsMonth(month: number))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(month));
        }

        Year = year;
        Month = month;
    }

    /// <summary>Gets the year.</summary>
    public int Year { get; }

    /// <summary>Gets the month, from 1 to 12, or nothing when only the year is known.</summary>
    public int? Month { get; }

    /// <summary>
    /// Reads a date from its written form. Nothing else is read as a date: no day, no time, no blank, no month of
    /// one digit and no digit outside ASCII.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="date">The date, or nothing when the text is none.</param>
    /// <returns>True when the text is the written form of a date in range.</returns>
    public static bool TryParse(string value, [NotNullWhen(true)] out PartialDate? date)
    {
        date = null;
        bool hasMonth = value.Length == MonthFormLength && value[YearLength] == Separator;
        if (!hasMonth && value.Length != YearLength)
        {
            return false;
        }

        if (!TryReadDigits(digits: value.AsSpan(start: 0, length: YearLength), number: out int year)
                || !IsYear(year: year))
        {
            return false;
        }

        if (!hasMonth)
        {
            date = new PartialDate(year: year, month: null);
            return true;
        }

        if (!TryReadDigits(digits: value.AsSpan(start: YearLength + 1), number: out int month)
                || !IsMonth(month: month))
        {
            return false;
        }

        date = new PartialDate(year: year, month: month);
        return true;
    }

    /// <summary>
    /// Tells whether this date lies before another one. The months count only when both dates have one; otherwise
    /// only the years are compared, so a date is never before another date of the same year.
    /// </summary>
    /// <param name="other">The other date.</param>
    /// <returns>True when this date lies before the other one.</returns>
    public bool IsBefore(PartialDate other)
    {
        return Year == other.Year ? Month < other.Month : Year < other.Year;
    }

    /// <summary>Gives the written form of the date, which <see cref="TryParse"/> reads.</summary>
    /// <returns><c>YYYY-MM</c>, or <c>YYYY</c> for a date without a month.</returns>
    public override string ToString()
    {
        return Month is int month
                ? string.Create(provider: CultureInfo.InvariantCulture, handler: $"{Year:D4}{Separator}{month:D2}")
                : Year.ToString(format: "D4", provider: CultureInfo.InvariantCulture);
    }

    private const int YearLength = 4;
    private const int MonthFormLength = 7;
    private const int MonthsOfAYear = 12;
    private const int DecimalBase = 10;
    private const char Separator = '-';

    private static bool IsYear(int year)
    {
        return year is >= MinYear and <= MaxYear;
    }

    private static bool IsMonth(int month)
    {
        return month is >= 1 and <= MonthsOfAYear;
    }

    private static bool TryReadDigits(ReadOnlySpan<char> digits, out int number)
    {
        number = 0;
        foreach (char digit in digits)
        {
            if (!char.IsAsciiDigit(c: digit))
            {
                return false;
            }

            number = (number * DecimalBase) + (digit - '0');
        }

        return true;
    }
}
