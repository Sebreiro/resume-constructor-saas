using System;
using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The rules of the text of a bullet: those of every <see cref="FormattedText"/>, told as broken rules.
/// </summary>
public static class BulletRules
{
    /// <summary>Makes the stored form of the text of a bullet and checks it.</summary>
    /// <param name="runs">The runs, as they were typed; none of them is missing.</param>
    /// <returns>The text, or the first rule it broke.</returns>
    public static Checked<FormattedText> Check(IReadOnlyList<TextRun> runs)
    {
        TextProblem problem = FormattedText.Check(runs: runs, text: out FormattedText? text);
        return text is null
                ? new Checked<FormattedText>(violations: [ViolationOf(problem: problem)])
                : new Checked<FormattedText>(values: text);
    }

    private static RuleViolation ViolationOf(TextProblem problem)
    {
        return problem switch
        {
            TextProblem.Empty => OfText(kind: RuleKind.Required, limit: null),
            TextProblem.TooLong => OfText(kind: RuleKind.TooLong, limit: FormattedText.MaxTextLength),
            TextProblem.TooManyRuns => OfText(kind: RuleKind.TooLong, limit: FormattedText.MaxRuns),
            TextProblem.TooManyCharacters => OfText(kind: RuleKind.TooLong, limit: FormattedText.MaxCharacters),
            TextProblem.RefusedCharacter => OfText(kind: RuleKind.Invalid, limit: null),
            TextProblem.LinkTooLong => OfLink(kind: RuleKind.TooLong, limit: LinkAddress.MaxLength),
            TextProblem.LinkRefused => OfLink(kind: RuleKind.Invalid, limit: null),
            TextProblem.None => throw new ArgumentOutOfRangeException(paramName: nameof(problem)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(problem)),
        };
    }

    private static RuleViolation OfText(RuleKind kind, int? limit)
    {
        return new RuleViolation(field: LibraryField.BulletText, kind: kind, limit: limit);
    }

    private static RuleViolation OfLink(RuleKind kind, int? limit)
    {
        return new RuleViolation(field: LibraryField.BulletLink, kind: kind, limit: limit);
    }
}
