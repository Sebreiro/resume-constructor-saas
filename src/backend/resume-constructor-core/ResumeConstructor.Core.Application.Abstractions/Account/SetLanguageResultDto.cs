using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a change of the language of an account ended, and the field error of a change that is
/// <see cref="SetLanguageOutcome.Invalid"/>.
/// </summary>
public sealed class SetLanguageResultDto
{
    /// <summary>Initializes a new instance of the <see cref="SetLanguageResultDto"/> class.</summary>
    /// <param name="outcome">How the change ended.</param>
    /// <param name="errors">
    /// The one field error on the language when the outcome is <see cref="SetLanguageOutcome.Invalid"/>;
    /// otherwise an empty list.
    /// </param>
    public SetLanguageResultDto(SetLanguageOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        Outcome = outcome;
        Errors = errors;
    }

    /// <summary>Gets how the change ended.</summary>
    public SetLanguageOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the one field error on the language when the outcome is <see cref="SetLanguageOutcome.Invalid"/>;
    /// otherwise an empty list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }
}
