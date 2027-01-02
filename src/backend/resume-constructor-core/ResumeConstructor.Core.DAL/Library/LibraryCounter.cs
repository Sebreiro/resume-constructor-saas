using System;
using ResumeConstructor.Core.DAL.ChangeLog;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// The counter of one library, stored in the table <c>library</c>. An account has one row or none yet: the row is
/// made with the first change of the library and never at a sign-up. Its revision counts the changes, so they have a
/// strict order that depends on no clock, and two changes at one moment cannot both be stored.
/// </summary>
internal sealed class LibraryCounter : IChangeCounter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LibraryCounter"/> class, for a library without a change.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    public LibraryCounter(Guid accountId)
    {
        AccountId = accountId;
    }

    /// <inheritdoc />
    public Guid AccountId { get; private set; }

    /// <inheritdoc />
    ChangeScope IChangeCounter.Scope => ChangeScope.Library;

    /// <inheritdoc />
    Guid IChangeCounter.ScopeId => AccountId;

    /// <summary>Gets how many changes of the library were stored.</summary>
    public int Revision { get; private set; }

    /// <summary>Raises the revision by one, for one more change.</summary>
    public void RaiseRevision()
    {
        Revision++;
    }

    [Obsolete(message: "For EF Core only.")]
    private LibraryCounter()
    {
    }
}
