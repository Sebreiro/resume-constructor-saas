using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Reads and changes the library of one account, in a context that is opened for that account and closed at the end of
/// the call. The save of the context writes the record of the change. A change that another save beat is made again
/// from the start, in a new context on fresh rows: a context whose save failed is never saved again. Every other error
/// of a save reaches the caller at once, because a second try would meet it again.
/// </summary>
internal sealed class LibraryStore : ILibraryStore
{
    /// <summary>Initializes a new instance of the <see cref="LibraryStore"/> class.</summary>
    /// <param name="contexts">Opens a context for an account.</param>
    /// <param name="clock">Tells the moment of a change.</param>
    /// <param name="logger">Takes the line of a try that was beaten.</param>
    public LibraryStore(OwnedContexts contexts, TimeProvider clock, ILogger<LibraryStore> logger)
    {
        _contexts = contexts;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<UserLibrary?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        context.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken)
                ? await LoadAsync(context: context, accountId: accountId, cancellationToken: cancellationToken)
                : null;
    }

    /// <inheritdoc />
    public async Task<LibraryChangeResult?> ChangeAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
            CancellationToken cancellationToken)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return await TryAsync(
                        accountId: accountId,
                        action: action,
                        change: change,
                        cancellationToken: cancellationToken);
            }
            catch (DbUpdateException error) when (attempt < Tries && IsBeaten(error: error))
            {
                DalLog.LibrarySaveBeaten(logger: _logger, attempt: attempt);
            }
            catch (DbUpdateException error) when (DatabaseProvider.IsNamedRowMissing(error: error))
            {
                if (await IsStoredAsync(accountId: accountId, cancellationToken: cancellationToken))
                {
                    throw;
                }

                return null;
            }
        }
    }

    /// <summary>
    /// How often a change is made before its error is thrown. Of saves at one moment at least one is stored, so each
    /// of five writers needs five tries at most.
    /// </summary>
    private const int Tries = 5;

    private readonly OwnedContexts _contexts;
    private readonly TimeProvider _clock;
    private readonly ILogger<LibraryStore> _logger;

    /// <summary>
    /// Tells whether a save failed because another save of the library was stored since this one read it. The counter
    /// has another revision then, or another save made the first counter. Both saves took the same number for their
    /// change, and EF Core writes the change before the counter, so the taken number is the usual sign.
    /// </summary>
    private static bool IsBeaten(DbUpdateException error)
    {
        return error is DbUpdateConcurrencyException
                || (DatabaseProvider.IsKeyTaken(error: error)
                        && error.Entries is [{ Entity: LibraryCounter or ChangeSet }]);
    }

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
    /// Puts the counter of the library into the context, a new one for a library without a change. It has to come
    /// before the items: a save between the two reads then raises a revision that this context does not know, and the
    /// save of this context is refused.
    /// </summary>
    private static async Task HoldCounterAsync(
            ResumeDbContext context,
            Guid accountId,
            CancellationToken cancellationToken)
    {
        LibraryCounter? counter = await context.Set<LibraryCounter>()
                .SingleOrDefaultAsync(cancellationToken: cancellationToken);
        if (counter is null)
        {
            context.Add(entity: new LibraryCounter(accountId: accountId));
        }
    }

    private static async Task<UserLibrary> LoadAsync(
            ResumeDbContext context,
            Guid accountId,
            CancellationToken cancellationToken)
    {
        Profile? profile = await context.Set<Profile>().SingleOrDefaultAsync(cancellationToken: cancellationToken);
        LibraryItem[] items = await context.Set<LibraryItem>().ToArrayAsync(cancellationToken: cancellationToken);
        return new UserLibrary(accountId: accountId, profile: profile, items: items);
    }

    private static void AddNewRows(ResumeDbContext context, UserLibrary library)
    {
        context.AddRange(entities: library.AddedItems);
        if (library.Profile is Profile profile && context.Entry(entity: profile).State is EntityState.Detached)
        {
            context.Add(entity: profile);
        }
    }

    /// <summary>Tells whether an account is stored now, read in a context of its own.</summary>
    private async Task<bool> IsStoredAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Makes one try of a change: it looks for the account, reads the library, runs the change and saves what it
    /// changed with its record. A refused change and one that changed nothing are not saved.
    /// </summary>
    private async Task<LibraryChangeResult?> TryAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
            CancellationToken cancellationToken)
    {
        await using ResumeDbContext context = await _contexts.OpenAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        if (!await HasAccountAsync(context: context, accountId: accountId, cancellationToken: cancellationToken))
        {
            return null;
        }

        await HoldCounterAsync(context: context, accountId: accountId, cancellationToken: cancellationToken);
        UserLibrary library = await LoadAsync(
                context: context,
                accountId: accountId,
                cancellationToken: cancellationToken);
        DateTimeOffset now = _clock.GetUtcNow();
        LibraryChangeResult result = change(library, now);
        if (!result.HasChanged)
        {
            return result;
        }

        AddNewRows(context: context, library: library);
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Library,
                scopeId: accountId,
                action: action,
                changedAt: now));
        await context.SaveChangesAsync(cancellationToken: cancellationToken);
        return result;
    }
}
