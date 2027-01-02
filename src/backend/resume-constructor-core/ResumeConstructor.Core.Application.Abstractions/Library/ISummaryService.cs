using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the summaries of a library. The caller names the account that owns it in each call.
/// </summary>
public interface ISummaryService
{
    /// <summary>Adds a summary at the end of the summaries. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the summary.</param>
    /// <param name="cancellationToken">A token that cancels the call before the summary is stored.</param>
    /// <returns>A task whose result is the stored summary, or why it was not added.</returns>
    Task<LibraryResultDto<SummaryDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            SummaryValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a summary other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="summaryId">The id of the summary.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored summary, or why it was not changed.</returns>
    Task<LibraryResultDto<SummaryDto>> EditAsync(
            Guid accountId,
            Guid summaryId,
            int version,
            SummaryValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a summary.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="summaryId">The id of the summary.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the summary is deleted, or why it is not.</returns>
    Task<LibraryResultDto<SummaryDto>> DeleteAsync(
            Guid accountId,
            Guid summaryId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the summaries into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all summaries in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<SummaryDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
