using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Outbox;

/// <summary>
/// The e-mail queue. A row is pending, taken or parked. A pending row waits for its due time and for a taker; a
/// taken row belongs to the one caller that took it; a parked row is taken by nobody again. The caller gives every
/// moment, so the queue reads no clock.
/// </summary>
public interface IOutboxStore
{
    /// <summary>
    /// Lists the pending rows whose due time is at or before the given moment, the oldest due time first and, for
    /// equal due times, in the order of their ids. Taken and parked rows are left out. The call changes no row: a
    /// listed row still has to be taken.
    /// </summary>
    /// <param name="now">The moment the rows are due at.</param>
    /// <param name="count">The greatest number of rows in the answer.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the due rows, at most <paramref name="count"/> of them.</returns>
    Task<IReadOnlyList<OutboxMessageDto>> FindDueAsync(
            DateTimeOffset now,
            int count,
            CancellationToken cancellationToken);

    /// <summary>
    /// Takes a pending row for the caller: the row becomes taken, its taken time becomes the given moment and its
    /// attempts grow by one, all in one step. Of several callers that try to take one row at the same time,
    /// exactly one succeeds. A row that is not pending, or that does not exist, is not changed.
    /// </summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="now">The moment the row is taken at.</param>
    /// <param name="cancellationToken">A token that cancels the call before the row is taken.</param>
    /// <returns>
    /// A task whose result is true when this caller took the row, and false when the row was not pending.
    /// </returns>
    Task<bool> TryTakeAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);
}
