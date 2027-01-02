using System;
using ResumeConstructor.Core.DAL.ChangeLog;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// The counter of one resume, stored in the table <c>resume_revision</c>. It is made with the resume, and its revision
/// counts the changes of the resume, so they have a strict order that depends on no clock. The number is no column of
/// the resume itself, because the change log would then record the resume at every tick.
/// </summary>
internal sealed class ResumeRevision : IChangeCounter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ResumeRevision"/> class, for a resume without a change.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="resumeId">The id of the resume.</param>
    public ResumeRevision(Guid accountId, Guid resumeId)
    {
        AccountId = accountId;
        ResumeId = resumeId;
    }

    /// <inheritdoc />
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the resume whose changes are counted.</summary>
    public Guid ResumeId { get; private set; }

    /// <inheritdoc />
    ChangeScope IChangeCounter.Scope => ChangeScope.Resume;

    /// <inheritdoc />
    Guid IChangeCounter.ScopeId => ResumeId;

    /// <summary>Gets how many changes of the resume were stored.</summary>
    public int Revision { get; private set; }

    /// <summary>Raises the revision by one, for one more change.</summary>
    public void RaiseRevision()
    {
        Revision++;
    }

    [Obsolete(message: "For EF Core only.")]
    private ResumeRevision()
    {
    }
}
