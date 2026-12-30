using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// One log entry that a test host wrote: its category, its level, its event id and the named values of its state.
/// </summary>
internal sealed class CapturedLogEntry
{
    /// <summary>Initializes a new instance of the <see cref="CapturedLogEntry"/> class.</summary>
    /// <param name="category">The category of the logger that wrote the entry.</param>
    /// <param name="level">The level the entry was written at.</param>
    /// <param name="eventId">The number of the entry's event id.</param>
    /// <param name="values">The named values of the entry's state, as invariant text.</param>
    internal CapturedLogEntry(
            string category,
            LogLevel level,
            int eventId,
            IReadOnlyList<KeyValuePair<string, string?>> values)
    {
        Category = category;
        Level = level;
        EventId = eventId;
        _values = values;
    }

    /// <summary>Gets the category of the logger that wrote the entry.</summary>
    internal string Category { get; }

    /// <summary>Gets the level the entry was written at.</summary>
    internal LogLevel Level { get; }

    /// <summary>Gets the number of the entry's event id.</summary>
    internal int EventId { get; }

    /// <summary>Finds a named value of the entry's state.</summary>
    /// <param name="name">The name of the value, such as <c>StatusCode</c>.</param>
    /// <returns>The value as invariant text, or <see langword="null"/> when the entry has no such value.</returns>
    internal string? Value(string name)
    {
        return _values
                .Where(predicate: pair => string.Equals(a: pair.Key, b: name, comparisonType: StringComparison.Ordinal))
                .Select(selector: pair => pair.Value)
                .FirstOrDefault();
    }

    private readonly IReadOnlyList<KeyValuePair<string, string?>> _values;
}
