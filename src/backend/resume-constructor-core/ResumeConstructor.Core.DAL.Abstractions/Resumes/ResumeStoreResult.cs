using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Abstractions.Resumes;

/// <summary>What the store answers to the creation or the change of a resume.</summary>
public sealed class ResumeStoreResult
{
    /// <summary>Initializes a new instance of the <see cref="ResumeStoreResult"/> class.</summary>
    /// <param name="outcome">What the change came to.</param>
    /// <param name="stored">The resume after a change that is done, or nothing for a refusal.</param>
    public ResumeStoreResult(ResumeChangeOutcome outcome, StoredResume? stored)
    {
        Outcome = outcome;
        Stored = stored;
    }

    /// <summary>Gets what the change came to.</summary>
    public ResumeChangeOutcome Outcome { get; }

    /// <summary>
    /// Gets the resume as it is stored after the change, or nothing for a refusal. A change that changed nothing gives
    /// it with the revision it had, and a deletion gives it with the moment of the deletion.
    /// </summary>
    public StoredResume? Stored { get; }
}
