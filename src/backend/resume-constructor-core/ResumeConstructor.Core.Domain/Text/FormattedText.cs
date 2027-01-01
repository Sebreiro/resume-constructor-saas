using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Domain.Text;

/// <summary>Stub.</summary>
public sealed class FormattedText : IEquatable<FormattedText>
{
    /// <summary>Stub.</summary>
    public const int MaxTextLength = 2000;

    /// <summary>Stub.</summary>
    public const int MaxRuns = 80;

    /// <summary>Stub.</summary>
    public const int MaxCharacters = 4000;

    /// <summary>Gets the stub.</summary>
    public IReadOnlyList<TextRun> Runs { get; }

    /// <summary>Stub.</summary>
    /// <param name="runs">Stub.</param>
    /// <param name="text">Stub.</param>
    /// <returns>Stub.</returns>
    public static TextProblem Check(IReadOnlyList<TextRun> runs, out FormattedText? text)
    {
        text = new FormattedText(runs: runs);
        return TextProblem.None;
    }

    /// <inheritdoc/>
    public bool Equals(FormattedText? other)
    {
        return false;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return Equals(other: obj as FormattedText);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return 0;
    }

    internal static FormattedText FromStored(IReadOnlyList<TextRun> runs)
    {
        return new FormattedText(runs: runs);
    }

    private FormattedText(IReadOnlyList<TextRun> runs)
    {
        Runs = runs;
    }
}
