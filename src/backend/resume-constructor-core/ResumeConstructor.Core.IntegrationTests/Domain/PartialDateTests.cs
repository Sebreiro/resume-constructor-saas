using System;
using ResumeConstructor.Core.Domain.Dates;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the date of a role, called directly: a year with an optional month, its one written form and the
/// comparison of two dates.
/// </summary>
public sealed class PartialDateTests
{
    /// <summary>A date is read from its written form and written in the same form.</summary>
    /// <param name="value">The written form.</param>
    /// <param name="year">The year of the date.</param>
    /// <param name="month">The month of the date, or nothing.</param>
    [Theory]
    [InlineData("2021", 2021, null)]
    [InlineData("2021-03", 2021, 3)]
    [InlineData("1900", 1900, null)]
    [InlineData("2100-12", 2100, 12)]
    public void TryParse_YearAndYearWithMonth_RoundTrips(string value, int year, int? month)
    {
        PartialDate.TryParse(value: value, date: out PartialDate? date).ShouldBeTrue();

        date.ShouldBe(expected: new PartialDate(year: year, month: month));
        date.ToString().ShouldBe(expected: value);
    }

    /// <summary>
    /// Every other text is no date: a year or a month out of range, another length, a day, a time, a time zone, a
    /// blank and digits outside ASCII.
    /// </summary>
    /// <param name="value">The text.</param>
    [Theory]
    [InlineData("1899")]
    [InlineData("2101")]
    [InlineData("2021-13")]
    [InlineData("2021-00")]
    [InlineData("2021-3")]
    [InlineData("2021-03-01")]
    [InlineData("2021-03-01T00:00:00Z")]
    [InlineData("2021-03Z")]
    [InlineData("2021-")]
    [InlineData("2021/03")]
    [InlineData("2021-+3")]
    [InlineData("2021-3\u0000")]
    [InlineData("202103")]
    [InlineData(" 2021")]
    [InlineData("2021 ")]
    [InlineData("+021")]
    [InlineData("\u0662\u0660\u0662\u0661")]
    [InlineData("")]
    public void TryParse_AnythingElse_IsFalse(string value)
    {
        PartialDate.TryParse(value: value, date: out PartialDate? date).ShouldBeFalse();

        date.ShouldBeNull();
    }

    /// <summary>A date out of range cannot be made in code either.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, or nothing.</param>
    [Theory]
    [InlineData(1899, null)]
    [InlineData(2101, null)]
    [InlineData(2021, 0)]
    [InlineData(2021, 13)]
    public void Constructor_OutOfRange_Throws(int year, int? month)
    {
        Should.Throw<ArgumentOutOfRangeException>(actual: () => new PartialDate(year: year, month: month));
    }

    /// <summary>When one of two dates has no month, only the years are compared.</summary>
    [Fact]
    public void IsBefore_OneDateHasNoMonth_ComparesTheYears()
    {
        IsBefore(first: "2020", second: "2021-01").ShouldBeTrue();
        IsBefore(first: "2020-12", second: "2021").ShouldBeTrue();
        IsBefore(first: "2021", second: "2021-12").ShouldBeFalse();
        IsBefore(first: "2021-01", second: "2021").ShouldBeFalse();
        IsBefore(first: "2022", second: "2021-12").ShouldBeFalse();
    }

    /// <summary>When both dates have a month, the month decides inside one year.</summary>
    [Fact]
    public void IsBefore_BothHaveAMonth_ComparesTheMonths()
    {
        IsBefore(first: "2021-03", second: "2021-04").ShouldBeTrue();
        IsBefore(first: "2021-04", second: "2021-03").ShouldBeFalse();
        IsBefore(first: "2020-12", second: "2021-01").ShouldBeTrue();
        IsBefore(first: "2021-01", second: "2020-12").ShouldBeFalse();
    }

    /// <summary>A date is not before itself.</summary>
    /// <param name="value">The written form of the date.</param>
    [Theory]
    [InlineData("2021")]
    [InlineData("2021-03")]
    public void IsBefore_TheSameDate_IsFalse(string value)
    {
        IsBefore(first: value, second: value).ShouldBeFalse();
    }

    private static bool IsBefore(string first, string second)
    {
        PartialDate.TryParse(value: first, date: out PartialDate? earlier).ShouldBeTrue();
        PartialDate.TryParse(value: second, date: out PartialDate? later).ShouldBeTrue();
        return earlier.ShouldNotBeNull().IsBefore(other: later.ShouldNotBeNull());
    }
}
