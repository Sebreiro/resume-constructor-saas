using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// The counter of one scope: a kind of scope with an id, such as the library of one account. It is a stored row with
/// the number of the changes of its scope, so they have a strict order that depends on no clock. A class that is a
/// counter names its scope explicitly, so the mapping finds no column for it. Its revision is a concurrency token.
/// </summary>
internal interface IChangeCounter : IOwnedEntity
{
    /// <summary>Gets the kind of the scope whose changes are counted.</summary>
    ChangeScope Scope { get; }

    /// <summary>Gets the id of the scope whose changes are counted.</summary>
    Guid ScopeId { get; }

    /// <summary>Gets how many changes of the scope were stored.</summary>
    int Revision { get; }

    /// <summary>
    /// Raises the revision by one, for one more change. Only <see cref="ChangeCapture"/> calls it: a save whose
    /// counter was raised by other code is refused.
    /// </summary>
    void RaiseRevision();
}
