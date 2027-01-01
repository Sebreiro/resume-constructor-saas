using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Reads and changes the library of one account, in a context that is opened for that account and closed at the end of
/// the call. The save of the context writes the record of the change.
/// </summary>
internal sealed class LibraryStore : ILibraryStore
{
    /// <summary>Initializes a new instance of the <see cref="LibraryStore"/> class.</summary>
    /// <param name="contexts">Opens a context for an account.</param>
    /// <param name="clock">Tells the moment of a change.</param>
    public LibraryStore(OwnedContexts contexts, TimeProvider clock)
    {
        _contexts = contexts;
        _clock = clock;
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
        context.BeginChange(stamp: new ChangeStamp(scope: ChangeScope.Library, action: action, changedAt: now));
        await context.SaveChangesAsync(cancellationToken: cancellationToken);
        return result;
    }

    private readonly OwnedContexts _contexts;
    private readonly TimeProvider _clock;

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
}
