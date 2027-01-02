using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the summaries of a library.</summary>
internal sealed class SummaryService : ISummaryService
{
    /// <summary>Initializes a new instance of the <see cref="SummaryService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public SummaryService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SummaryDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            SummaryValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<Summary, SummaryValues, SummaryDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.SummaryAdded,
                values: Check(values: values),
                answer: (_, summary) => FlatItemMapping.SummaryOf(summary: summary),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SummaryDto>> EditAsync(
            Guid accountId,
            Guid summaryId,
            int version,
            SummaryValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Summary, SummaryValues, SummaryDto>(
                accountId: accountId,
                id: summaryId,
                version: version,
                action: ChangeAction.SummaryEdited,
                values: Check(values: values),
                answer: (_, summary) => FlatItemMapping.SummaryOf(summary: summary),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SummaryDto>> DeleteAsync(
            Guid accountId,
            Guid summaryId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Summary, SummaryDto>(
                accountId: accountId,
                action: ChangeAction.SummaryDeleted,
                id: summaryId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SummaryDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Summary, SummaryDto>(
                accountId: accountId,
                action: ChangeAction.SummariesReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<SummaryValues> Check(SummaryValuesDto values)
    {
        return SummaryValues.Check(
                runs: TextRunMapping.RunsOf(runs: values.Runs),
                label: values.Label);
    }
}
