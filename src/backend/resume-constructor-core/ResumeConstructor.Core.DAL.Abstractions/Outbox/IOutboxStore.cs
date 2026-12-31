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

    /// <summary>
    /// Gives back the rows whose taker did not finish: every taken row whose taken time is at or before the given
    /// moment becomes pending again, with that moment as its due time and with no taken time, so it is due at
    /// once. Its attempts stay as they are. A row taken after the moment, a pending row and a parked row are not
    /// changed.
    /// </summary>
    /// <param name="takenAtOrBefore">The latest taken time of a row that is given back.</param>
    /// <param name="cancellationToken">A token that cancels the call before a row is given back.</param>
    /// <returns>A task whose result is the number of rows that were given back.</returns>
    Task<int> ReleaseExpiredAsync(DateTimeOffset takenAtOrBefore, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a row, whatever its state: its e-mail was sent. A row that does not exist is not an error.
    /// </summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="cancellationToken">A token that cancels the call before the row is removed.</param>
    /// <returns>A task that completes when the row is gone.</returns>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a taken row pending again with the given due time and with no taken time: sending failed and is
    /// tried again from that moment. Its attempts stay as they are. A row that is not taken, or that does not
    /// exist, is not changed.
    /// </summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="dueAt">The moment from which the row may be taken again.</param>
    /// <param name="cancellationToken">A token that cancels the call before the row is changed.</param>
    /// <returns>A task that completes when the row is pending, or when it was found not to be taken.</returns>
    Task RescheduleAsync(Guid id, DateTimeOffset dueAt, CancellationToken cancellationToken);

    /// <summary>
    /// Parks a taken row: sending failed too often. A parked row is never due, is never taken and is never given
    /// back. Its taken time and its attempts stay as they are. A row that is not taken, or that does not exist,
    /// is not changed.
    /// </summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="cancellationToken">A token that cancels the call before the row is parked.</param>
    /// <returns>A task that completes when the row is parked, or when it was found not to be taken.</returns>
    Task ParkAsync(Guid id, CancellationToken cancellationToken);
}
