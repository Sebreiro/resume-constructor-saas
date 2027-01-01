using System;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A value that no log entry may hold, with the name a failed test calls it by. It is looked for letter by
/// letter, or without regard to letter case when it says so.
/// </summary>
internal sealed class LoggedSecret
{
    /// <summary>Initializes a new instance of the <see cref="LoggedSecret"/> class.</summary>
    /// <param name="name">The name a failed test calls the value by; it is printed, so it holds no secret.</param>
    /// <param name="value">The value that no log entry may hold.</param>
    /// <param name="ignoresCase">Whether the value is looked for without regard to letter case.</param>
    internal LoggedSecret(string name, string value, bool ignoresCase = false)
    {
        Name = name;
        Value = value;
        Comparison = ignoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    }

    /// <summary>Gets the name a failed test calls the value by.</summary>
    internal string Name { get; }

    /// <summary>Gets the value that no log entry may hold.</summary>
    internal string Value { get; }

    /// <summary>Gets the way the value is compared with the text of a log entry.</summary>
    internal StringComparison Comparison { get; }
}
