using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// One log entry a host wrote, whole, as <see cref="EveryLogEntry"/> keeps it: its category, its level, its
/// event id and one text that holds the category, the written message, every named value, the exception and the
/// values of the scopes around it.
/// </summary>
internal sealed class LoggedEntry
{
    /// <summary>Initializes a new instance of the <see cref="LoggedEntry"/> class.</summary>
    /// <param name="category">The category of the logger that wrote the entry.</param>
    /// <param name="level">The level the entry was written at.</param>
    /// <param name="eventId">The number of the event id of the entry.</param>
    /// <param name="text">Everything the entry holds, as one text.</param>
    internal LoggedEntry(string category, LogLevel level, int eventId, string text)
    {
        Category = category;
        Level = level;
        EventId = eventId;
        Text = text;
    }

    /// <summary>Gets the category of the logger that wrote the entry.</summary>
    internal string Category { get; }

    /// <summary>Gets the level the entry was written at.</summary>
    internal LogLevel Level { get; }

    /// <summary>Gets the number of the event id of the entry.</summary>
    internal int EventId { get; }

    /// <summary>
    /// Gets everything the entry holds, as one text: the category, the written message, every named value, the
    /// exception and the values of the scopes around the entry.
    /// </summary>
    internal string Text { get; }

    /// <summary>Tells whether the entry holds a secret anywhere in its text.</summary>
    /// <param name="secret">The value that no log entry may hold.</param>
    /// <returns>True when the text of the entry holds the value.</returns>
    internal bool Holds(LoggedSecret secret)
    {
        return Text.Contains(value: secret.Value, comparisonType: secret.Comparison);
    }

    /// <summary>Names the entry without its text, so a failed test prints no secret.</summary>
    /// <returns>The category, the level and the event id of the entry.</returns>
    internal string Describe()
    {
        return $"{Category} (level {Level}, event {EventId})";
    }
}
