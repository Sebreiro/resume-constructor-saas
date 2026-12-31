using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The one time convention of the model: a moment is stored as its UTC ticks in a whole-number column and is read
/// back with the offset zero. The database can then compare and order moments, whatever offset they were written
/// with.
/// </summary>
internal sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    /// <summary>Initializes a new instance of the <see cref="UtcTicksConverter"/> class.</summary>
    public UtcTicksConverter()
            : base(
                    convertToProviderExpression: value => value.UtcTicks,
                    convertFromProviderExpression: ticks => new DateTimeOffset(ticks: ticks, offset: TimeSpan.Zero))
    {
    }
}
