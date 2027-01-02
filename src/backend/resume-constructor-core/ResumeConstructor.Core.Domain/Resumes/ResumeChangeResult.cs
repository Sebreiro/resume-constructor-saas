namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>The answer of one change of a resume.</summary>
public sealed class ResumeChangeResult
{
    /// <summary>Gets what the change came to.</summary>
    public ResumeChangeOutcome Outcome { get; }

    /// <summary>
    /// Gets a value indicating whether anything in the resume is different now. It is false for a refusal, and for a
    /// change that asked for what the resume already said.
    /// </summary>
    public bool HasChanged { get; }

    /// <summary>
    /// Gets the resume as it is after the change, or nothing when a new one was refused.
    /// </summary>
    public UserResume? Resume { get; }

    /// <summary>Initializes a new instance of the <see cref="ResumeChangeResult"/> class.</summary>
    /// <param name="resume">The resume the change was asked of, or nothing when none was made.</param>
    /// <param name="outcome">What the change came to.</param>
    /// <param name="hasChanged">Whether anything is different now.</param>
    internal ResumeChangeResult(UserResume? resume, ResumeChangeOutcome outcome, bool hasChanged)
    {
        Resume = resume;
        Outcome = outcome;
        HasChanged = hasChanged;
    }
}
