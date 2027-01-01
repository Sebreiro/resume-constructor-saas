using System.Diagnostics.CodeAnalysis;

namespace ResumeConstructor.Core.Domain.Dates;

/// <summary>Stub.</summary>
public sealed record PartialDate
{
    /// <summary>Stub.</summary>
    public const int MinYear = 1900;

    /// <summary>Stub.</summary>
    public const int MaxYear = 2100;

    /// <summary>Initializes the stub.</summary>
    /// <param name="year">Stub.</param>
    /// <param name="month">Stub.</param>
    public PartialDate(int year, int? month)
    {
        Year = year;
        Month = month;
    }

    /// <summary>Gets the stub.</summary>
    public int Year { get; }

    /// <summary>Gets the stub.</summary>
    public int? Month { get; }

    /// <summary>Stub.</summary>
    /// <param name="value">Stub.</param>
    /// <param name="date">Stub.</param>
    /// <returns>Stub.</returns>
    public static bool TryParse(string value, [NotNullWhen(true)] out PartialDate? date)
    {
        date = new PartialDate(year: value.Length, month: null);
        return true;
    }

    /// <summary>Stub.</summary>
    /// <param name="other">Stub.</param>
    /// <returns>Stub.</returns>
    public bool IsBefore(PartialDate other)
    {
        return Year == other.Year;
    }
}
