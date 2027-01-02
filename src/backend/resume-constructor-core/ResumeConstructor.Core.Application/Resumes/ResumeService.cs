using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Resumes;
using ResumeConstructor.Core.Application.Library;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.Application.Resumes;

/// <summary>
/// The use cases of the resumes of an account. Broken rules are told first, then the id of the library is compared when
/// the request names one, and only then is the store asked; it answers the rest.
/// <para>
/// The store can run a change several times, when another save came in between. So every id a change can need is made
/// before the store is asked, one for each entry of the request, and the moment of a change is the one the store gives.
/// An id that is not needed is dropped.
/// </para>
/// <para>It writes no log line, so no name of a resume reaches a log through it.</para>
/// </summary>
internal sealed class ResumeService : IResumeService
{
    /// <summary>Initializes a new instance of the <see cref="ResumeService"/> class.</summary>
    /// <param name="store">The port that reads and changes the resumes of an account.</param>
    /// <param name="timeProvider">The clock, which gives the time inside a new id.</param>
    public ResumeService(IResumeStore store, TimeProvider timeProvider)
    {
        _store = store;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeListDto>> ListAsync(Guid accountId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Resume>? resumes = await _store.ListAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return resumes is null
                ? LibraryChangeRunner.Ended<ResumeListDto>(outcome: LibraryOutcome.AccountGone)
                : new LibraryResultDto<ResumeListDto>(
                        outcome: LibraryOutcome.Done,
                        item: ResumeMapping.ListOf(libraryId: accountId, resumes: resumes),
                        errors: []);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> ReadAsync(
            Guid accountId,
            Guid resumeId,
            CancellationToken cancellationToken)
    {
        StoredResume? stored = await _store.ReadAsync(
                accountId: accountId,
                resumeId: resumeId,
                cancellationToken: cancellationToken);
        return stored is null
                ? Ended(outcome: LibraryOutcome.NotFound)
                : Done(item: ResumeMapping.ResumeOf(stored: stored));
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> CreateAsync(
            Guid accountId,
            Guid libraryId,
            string? name,
            CancellationToken cancellationToken)
    {
        Checked<ResumeNameValues> values = ResumeNameValues.Check(name: name);
        if (values.Values is not ResumeNameValues accepted)
        {
            return Refused(violations: values.Violations);
        }

        if (libraryId != accountId)
        {
            return Ended(outcome: LibraryOutcome.NotFound);
        }

        Guid id = NewId();
        ResumeStoreResult? result = await _store.CreateAsync(
                accountId: accountId,
                create: (liveResumes, savedAt) => UserResume.Create(
                        accountId: accountId,
                        seed: new ItemSeed(id: id, createdAt: savedAt),
                        values: accepted,
                        liveResumes: liveResumes),
                cancellationToken: cancellationToken);
        return ResultOf(result: result, answer: ResumeMapping.ResumeOf);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> RenameAsync(
            Guid accountId,
            Guid resumeId,
            int version,
            string? name,
            CancellationToken cancellationToken)
    {
        Checked<ResumeNameValues> values = ResumeNameValues.Check(name: name);
        if (values.Values is not ResumeNameValues accepted)
        {
            return Refused(violations: values.Violations);
        }

        return await ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: ChangeAction.ResumeRenamed,
                change: (resume, _) => resume.Rename(version: version, values: accepted),
                answer: ResumeMapping.ResumeOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ResumeDto>> DeleteAsync(
            Guid accountId,
            Guid resumeId,
            int version,
            CancellationToken cancellationToken)
    {
        return ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: ChangeAction.ResumeDeleted,
                change: (resume, savedAt) => resume.Delete(version: version, deletedAt: savedAt),
                answer: _ => null,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> ShowItemsAsync(
            Guid accountId,
            Guid resumeId,
            bool isShown,
            IReadOnlyList<Guid> itemIds,
            CancellationToken cancellationToken)
    {
        LibraryFieldErrorDto? error = IdListCheck.Check(
                ids: itemIds,
                limit: ResumeLimits.MaxItemsInTick,
                path: LibraryFieldPaths.ItemIds);
        if (error is not null)
        {
            return LibraryChangeRunner.Invalid<ResumeDto>(errors: [error]);
        }

        IReadOnlyList<Guid> rowIds = NewIds(count: itemIds.Count);
        return await ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: isShown ? ChangeAction.ResumeItemsTicked : ChangeAction.ResumeItemsLeftOut,
                change: (resume, _) => resume.ShowItems(isShown: isShown, itemIds: itemIds, rowIds: rowIds),
                answer: ResumeMapping.ResumeOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> OrderItemsAsync(
            Guid accountId,
            Guid resumeId,
            IReadOnlyList<Guid> itemIds,
            CancellationToken cancellationToken)
    {
        LibraryFieldErrorDto? error = IdListCheck.Check(
                ids: itemIds,
                limit: ResumeLimits.MaxItemsInOrder,
                path: LibraryFieldPaths.ItemIds);
        if (error is not null)
        {
            return LibraryChangeRunner.Invalid<ResumeDto>(errors: [error]);
        }

        IReadOnlyList<Guid> rowIds = NewIds(count: itemIds.Count);
        return await ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: ChangeAction.ResumeItemsOrdered,
                change: (resume, _) => resume.OrderItems(itemIds: itemIds, rowIds: rowIds),
                answer: ResumeMapping.ResumeOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<ResumeDto>> OrderSectionsAsync(
            Guid accountId,
            Guid resumeId,
            IReadOnlyList<SectionPlaceDto?> places,
            CancellationToken cancellationToken)
    {
        SectionPlace?[] named = [.. places.Select(selector: ResumeMapping.PlaceOf)];
        LibraryFieldErrorDto? error = IdListCheck.Check(
                ids: named,
                limit: ResumeLimits.MaxSectionsInOrder,
                path: LibraryFieldPaths.Sections);
        SectionPlace[] order = [.. named.OfType<SectionPlace>()];
        if (error is null && order.Length != named.Length)
        {
            error = IdListCheck.InvalidAt(path: LibraryFieldPaths.Sections);
        }

        if (error is not null)
        {
            return LibraryChangeRunner.Invalid<ResumeDto>(errors: [error]);
        }

        IReadOnlyList<Guid> rowIds = NewIds(count: order.Length);
        return await ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: ChangeAction.ResumeSectionsOrdered,
                change: (resume, _) => resume.OrderSections(places: order, rowIds: rowIds),
                answer: ResumeMapping.ResumeOf,
                cancellationToken: cancellationToken);
    }

    private readonly IResumeStore _store;
    private readonly TimeProvider _timeProvider;

    private static LibraryResultDto<ResumeDto> Done(ResumeDto? item)
    {
        return new LibraryResultDto<ResumeDto>(outcome: LibraryOutcome.Done, item: item, errors: []);
    }

    private static LibraryResultDto<ResumeDto> Ended(LibraryOutcome outcome)
    {
        return LibraryChangeRunner.Ended<ResumeDto>(outcome: outcome);
    }

    private static LibraryResultDto<ResumeDto> Refused(IReadOnlyList<RuleViolation> violations)
    {
        return LibraryChangeRunner.Invalid<ResumeDto>(errors: LibraryFieldPaths.ErrorsOf(violations: violations));
    }

    /// <summary>Turns the answer of the store to a change into the one of the use case.</summary>
    /// <param name="result">The answer of the store, or nothing when no account has the id.</param>
    /// <param name="answer">Gives what the use case answers for a change that is done.</param>
    /// <returns>The result of the use case.</returns>
    private static LibraryResultDto<ResumeDto> ResultOf(
            ResumeStoreResult? result,
            Func<StoredResume, ResumeDto?> answer)
    {
        if (result is null)
        {
            return Ended(outcome: LibraryOutcome.AccountGone);
        }

        return result.Outcome is ResumeChangeOutcome.Done
                ? Done(item: result.Stored is StoredResume stored ? answer(stored) : null)
                : Ended(outcome: OutcomeOf(outcome: result.Outcome));
    }

    private static LibraryOutcome OutcomeOf(ResumeChangeOutcome outcome)
    {
        return outcome switch
        {
            ResumeChangeOutcome.Done => LibraryOutcome.Done,
            ResumeChangeOutcome.NotFound => LibraryOutcome.NotFound,
            ResumeChangeOutcome.VersionChanged => LibraryOutcome.ItemChanged,
            ResumeChangeOutcome.OrderChanged => LibraryOutcome.OrderChanged,
            ResumeChangeOutcome.ListFull => LibraryOutcome.ListFull,
            ResumeChangeOutcome.Unknown => throw new ArgumentOutOfRangeException(paramName: nameof(outcome)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(outcome)),
        };
    }

    private async Task<LibraryResultDto<ResumeDto>> ChangeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<UserResume, DateTimeOffset, ResumeChangeResult> change,
            Func<StoredResume, ResumeDto?> answer,
            CancellationToken cancellationToken)
    {
        ResumeStoreResult? result = await _store.ChangeAsync(
                accountId: accountId,
                resumeId: resumeId,
                action: action,
                change: change,
                cancellationToken: cancellationToken);
        return ResultOf(result: result, answer: answer);
    }

    private Guid NewId()
    {
        return Guid.CreateVersion7(timestamp: _timeProvider.GetUtcNow());
    }

    /// <summary>Makes the ids of the rows a change can need, all of them at once.</summary>
    private IReadOnlyList<Guid> NewIds(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: _ => NewId())];
    }
}
