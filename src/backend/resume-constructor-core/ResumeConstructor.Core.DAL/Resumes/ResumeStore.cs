using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Reads and changes the resumes of one account, in a context that is opened for that account and closed at the end of
/// the call. The save of the context writes the record of the change, in the scope of the one resume it names. A change
/// that another save beat is made again from the start by <see cref="BeatenSaves"/>, which gets one try from this
/// class. The library is only looked at: no item of it is ever held by a context of this class.
/// </summary>
internal sealed class ResumeStore : IResumeStore
{
    /// <summary>Initializes a new instance of the <see cref="ResumeStore"/> class.</summary>
    /// <param name="contexts">Opens a context for an account.</param>
    /// <param name="clock">Tells the moment of a change.</param>
    /// <param name="logger">Takes the line of a try that was beaten.</param>
    public ResumeStore(OwnedContexts contexts, TimeProvider clock, ILogger<ResumeStore> logger)
    {
        _contexts = contexts;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Resume>?> ListAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await OpenToReadAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken)
                ? await context.Set<Resume>()
                        .OrderByDescending(keySelector: resume => resume.CreatedAt)
                        .ThenByDescending(keySelector: resume => resume.Id)
                        .ToArrayAsync(cancellationToken: cancellationToken)
                : null;
    }

    /// <inheritdoc />
    public async Task<StoredResume?> ReadAsync(Guid accountId, Guid resumeId, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await OpenToReadAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        ResumeRevision? counter = await ReadCounterAsync(
                context: context,
                resumeId: resumeId,
                cancellationToken: cancellationToken);
        return await LoadAsync(
                context: context,
                resumeId: resumeId,
                counter: counter,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<ResumeStoreResult?> CreateAsync(
            Guid accountId,
            Func<int, DateTimeOffset, ResumeChangeResult> create,
            CancellationToken cancellationToken)
    {
        return RepeatAsync(
                accountId: accountId,
                makeTry: token => TryCreateAsync(accountId: accountId, create: create, cancellationToken: token),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<ResumeStoreResult?> ChangeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<UserResume, DateTimeOffset, ResumeChangeResult> change,
            CancellationToken cancellationToken)
    {
        return RepeatAsync(
                accountId: accountId,
                makeTry: token => TryChangeAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        action: action,
                        change: change,
                        cancellationToken: token),
                cancellationToken: cancellationToken);
    }

    private readonly OwnedContexts _contexts;
    private readonly TimeProvider _clock;
    private readonly ILogger<ResumeStore> _logger;

    private static Task<bool> HasAccountAsync(
            ResumeDbContext context,
            Guid accountId,
            CancellationToken cancellationToken)
    {
        return context.Set<Account>().AnyAsync(
                predicate: account => account.Id == accountId,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reads the counter of a resume. It has to come before the other rows: a save between the two reads then raises a
    /// revision that this context does not know, and the save of this context is refused. Only the creation of a resume
    /// makes a counter.
    /// </summary>
    private static Task<ResumeRevision?> ReadCounterAsync(
            ResumeDbContext context,
            Guid resumeId,
            CancellationToken cancellationToken)
    {
        return context.Set<ResumeRevision>().SingleOrDefaultAsync(
                predicate: counter => counter.ResumeId == resumeId,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reads a resume and then its rows, or nothing for one that the account does not have. The rows and the counter of
    /// a deleted resume stay stored and are hidden by no filter, so they are reached only through the resume.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resume has no counter, which is a fault.</exception>
    private static async Task<StoredResume?> LoadAsync(
            ResumeDbContext context,
            Guid resumeId,
            ResumeRevision? counter,
            CancellationToken cancellationToken)
    {
        Resume? resume = await context.Set<Resume>().SingleOrDefaultAsync(
                predicate: row => row.Id == resumeId,
                cancellationToken: cancellationToken);
        if (resume is null)
        {
            return null;
        }

        if (counter is null)
        {
            throw new InvalidOperationException(message: "A resume is stored without its counter.");
        }

        ResumeItem[] items = await context.Set<ResumeItem>()
                .Where(predicate: row => row.ResumeId == resumeId)
                .ToArrayAsync(cancellationToken: cancellationToken);
        ResumeSection[] sections = await context.Set<ResumeSection>()
                .Where(predicate: row => row.ResumeId == resumeId)
                .ToArrayAsync(cancellationToken: cancellationToken);
        return new StoredResume(resume: resume, items: items, sections: sections, revision: counter.Revision);
    }

    /// <summary>
    /// Reads which items the library has, without their texts. The entries are made by the query, so the context holds
    /// no item and its save can change none.
    /// </summary>
    private static Task<OutlineItem[]> ReadOutlineAsync(ResumeDbContext context, CancellationToken cancellationToken)
    {
        return context.Set<LibraryItem>()
                .Select(selector: item => new OutlineItem(id: item.Id, kind: item.Kind, parentId: item.ParentId))
                .ToArrayAsync(cancellationToken: cancellationToken);
    }

    private static ResumeStoreResult Refuse(ResumeChangeOutcome outcome)
    {
        return new ResumeStoreResult(outcome: outcome, stored: null);
    }

    /// <summary>Answers a change that is done: the resume as it is stored now, at the number of its counter.</summary>
    private static ResumeStoreResult Done(UserResume resume, ResumeRevision counter)
    {
        return new ResumeStoreResult(
                outcome: ResumeChangeOutcome.Done,
                stored: new StoredResume(
                        resume: resume.Resume,
                        items: resume.Items,
                        sections: resume.Sections,
                        revision: counter.Revision));
    }

    /// <summary>Saves the changed rows of a resume and its new ones as one change of this resume.</summary>
    private static async Task SaveAsync(
            ResumeDbContext context,
            UserResume resume,
            ChangeAction action,
            DateTimeOffset now,
            CancellationToken cancellationToken)
    {
        context.AddRange(entities: resume.AddedItems);
        context.AddRange(entities: resume.AddedSections);
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Resume,
                scopeId: resume.Resume.Id,
                action: action,
                changedAt: now));
        await context.SaveChangesAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Makes tries of a change until one is not beaten, a fixed number of times.</summary>
    private Task<ResumeStoreResult?> RepeatAsync(
            Guid accountId,
            Func<CancellationToken, Task<ResumeStoreResult?>> makeTry,
            CancellationToken cancellationToken)
    {
        return BeatenSaves.RepeatAsync(
                makeTry: makeTry,
                isAccountStored: token => IsStoredAsync(accountId: accountId, cancellationToken: token),
                logBeaten: attempt => DalLog.ResumeSaveBeaten(logger: _logger, attempt: attempt),
                cancellationToken: cancellationToken);
    }

    /// <summary>Tells whether an account is stored now, read in a context of its own.</summary>
    private async Task<bool> IsStoredAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken);
    }

    private async Task<ResumeDbContext> OpenToReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        context.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return context;
    }

    /// <summary>
    /// Makes one try of a creation: it looks for the account, counts its resumes, runs the function, and saves the
    /// resume with its counter and its record. Each resume has a counter of its own, so two creations at one moment do
    /// not beat each other, and both can count the same number.
    /// </summary>
    private async Task<ResumeStoreResult?> TryCreateAsync(
            Guid accountId,
            Func<int, DateTimeOffset, ResumeChangeResult> create,
            CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        if (!await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken))
        {
            return null;
        }

        int liveResumes = await context.Set<Resume>().CountAsync(cancellationToken: cancellationToken);
        DateTimeOffset now = _clock.GetUtcNow();
        ResumeChangeResult result = create(liveResumes, now);
        if (result is not { Outcome: ResumeChangeOutcome.Done, Resume: UserResume made })
        {
            return Refuse(outcome: result.Outcome);
        }

        var counter = new ResumeRevision(accountId: accountId, resumeId: made.Resume.Id);
        context.Add(entity: made.Resume);
        context.Add(entity: counter);
        await SaveAsync(
                context: context,
                resume: made,
                action: ChangeAction.ResumeCreated,
                now: now,
                cancellationToken: cancellationToken);
        return Done(resume: made, counter: counter);
    }

    /// <summary>
    /// Makes one try of a change: it looks for the account, reads the counter, the resume with its rows and the outline
    /// of the library, runs the change and saves what it changed with its record. A refused change and one that changed
    /// nothing are not saved.
    /// </summary>
    private async Task<ResumeStoreResult?> TryChangeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<UserResume, DateTimeOffset, ResumeChangeResult> change,
            CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        if (!await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken))
        {
            return null;
        }

        ResumeRevision? counter = await ReadCounterAsync(
                context: context,
                resumeId: resumeId,
                cancellationToken: cancellationToken);
        StoredResume? read = await LoadAsync(
                context: context,
                resumeId: resumeId,
                counter: counter,
                cancellationToken: cancellationToken);
        if (counter is null || read is null)
        {
            return Refuse(outcome: ResumeChangeOutcome.NotFound);
        }

        var resume = new UserResume(
                accountId: accountId,
                resume: read.Resume,
                items: read.Items,
                sections: read.Sections,
                outline: await ReadOutlineAsync(context: context, cancellationToken: cancellationToken));
        DateTimeOffset now = _clock.GetUtcNow();
        ResumeChangeResult result = change(resume, now);
        if (result.Outcome is not ResumeChangeOutcome.Done)
        {
            return Refuse(outcome: result.Outcome);
        }

        if (result.HasChanged)
        {
            await SaveAsync(
                    context: context,
                    resume: resume,
                    action: action,
                    now: now,
                    cancellationToken: cancellationToken);
        }

        return Done(resume: resume, counter: counter);
    }
}
