using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Opens a context for the account whose data it reads and writes. It is the only way to one: a context that comes
/// from anywhere else has no owner, so it reads no row of user data.
/// </summary>
internal sealed class OwnedContexts
{
    /// <summary>Initializes a new instance of the <see cref="OwnedContexts"/> class.</summary>
    /// <param name="contexts">
    /// The factory that makes a short-lived context. It does not pool them, because a pooled context would carry its
    /// owner over to the next caller.
    /// </param>
    public OwnedContexts(IDbContextFactory<ResumeDbContext> contexts)
    {
        _contexts = contexts;
    }

    /// <summary>Opens a new context for one account. The caller disposes it.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the context, which keeps this owner to its end.</returns>
    /// <exception cref="ArgumentException">The id is the empty one, which no account has.</exception>
    public async Task<ResumeDbContext> OpenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException(message: "No account has the empty id.", paramName: nameof(accountId));
        }

        ResumeDbContext context = await _contexts.CreateDbContextAsync(cancellationToken: cancellationToken);
        context.SetOwner(accountId: accountId);
        return context;
    }

    private readonly IDbContextFactory<ResumeDbContext> _contexts;
}
