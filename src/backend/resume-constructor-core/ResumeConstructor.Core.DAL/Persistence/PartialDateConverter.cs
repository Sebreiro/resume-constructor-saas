using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Stores a date of a resume in its written form, <c>YYYY-MM</c> or <c>YYYY</c>, in a text column. It is no moment,
/// so <see cref="UtcTicksConverter"/> has no part in it.
/// </summary>
internal sealed class PartialDateConverter : ValueConverter<PartialDate, string>
{
    /// <summary>Initializes a new instance of the <see cref="PartialDateConverter"/> class.</summary>
    public PartialDateConverter()
            : base(
                    convertToProviderExpression: date => date.ToString(),
                    convertFromProviderExpression: stored => Read(stored: stored))
    {
    }

    /// <summary>The length of the longer written form, which has a month.</summary>
    internal const int MaxLength = 7;

    private static PartialDate Read(string stored)
    {
        return PartialDate.TryParse(value: stored, date: out PartialDate? date)
                ? date
                : throw new InvalidOperationException(message: "A stored date of a resume is in no known form.");
    }
}
