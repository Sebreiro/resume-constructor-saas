using System;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// What a change says about itself before it is saved: what it belongs to, what the user did and when. The rest of
/// its record is captured from the rows by <see cref="ChangeCapture"/>. A scope is what changes are counted for: a kind
/// of scope with an id, such as the library of one account. Each scope has a counter of its own.
/// </summary>
internal sealed class ChangeStamp
{
    /// <summary>Initializes a new instance of the <see cref="ChangeStamp"/> class.</summary>
    /// <param name="scope">What the change belongs to.</param>
    /// <param name="scopeId">The id of what it belongs to: the id of the account for its library.</param>
    /// <param name="action">What the user did.</param>
    /// <param name="changedAt">The moment of the change.</param>
    public ChangeStamp(ChangeScope scope, Guid scopeId, ChangeAction action, DateTimeOffset changedAt)
    {
        Scope = scope;
        ScopeId = scopeId;
        Action = action;
        ChangedAt = changedAt;
    }

    /// <summary>Gets what the change belongs to.</summary>
    public ChangeScope Scope { get; }

    /// <summary>Gets the id of what the change belongs to: the id of the account for its library.</summary>
    public Guid ScopeId { get; }

    /// <summary>Gets what the user did.</summary>
    public ChangeAction Action { get; }

    /// <summary>Gets the moment of the change.</summary>
    public DateTimeOffset ChangedAt { get; }
}
