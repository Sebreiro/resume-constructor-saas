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
                ? new Checked<FormattedText>(violations: [TextRules.ViolationOf(problem: problem)])
                : new Checked<FormattedText>(values: text);
    }
}
