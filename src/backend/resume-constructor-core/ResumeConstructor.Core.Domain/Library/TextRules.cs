using System;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The one place that tells what is wrong with a <see cref="FormattedText"/> as a broken rule, for every item that has
/// a text.
/// </summary>
internal static class TextRules
{
    /// <summary>Turns the problem of a text into the rule it broke.</summary>
    /// <param name="problem">The problem, which is not <see cref="TextProblem.None"/>.</param>
    /// <returns>The broken rule, on the text or on the address of a link in it.</returns>
    internal static RuleViolation ViolationOf(TextProblem problem)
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
        return new RuleViolation(field: LibraryField.Text, kind: kind, limit: limit);
    }

    private static RuleViolation OfLink(RuleKind kind, int? limit)
    {
        return new RuleViolation(field: LibraryField.TextLink, kind: kind, limit: limit);
    }
}
