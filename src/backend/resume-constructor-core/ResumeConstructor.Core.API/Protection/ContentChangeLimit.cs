using System;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using ResumeConstructor.Core.API.Session;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of content changes, an endpoint filter for the routes that change what the user wrote or chose: the
/// library or a resume. It counts the changes of one account in one count, over every route it stands on and
/// whichever client sends them. An endpoint filter runs after authentication and authorization, so the account of
/// the session is known; the rate limiter of the pipeline runs before both, and a policy there would count all
/// accounts together. A change over the limit never reaches the endpoint and is answered by
/// <see cref="RateLimitRejection"/>, as a request over any other limit. A request whose principal names no
/// account passes without a count: the endpoint ends such a session. The filter keeps no state;
/// <see cref="ContentChangeCount"/> holds the count of the host. It writes no log entry.
/// </summary>
internal sealed class ContentChangeLimit : IEndpointFilter
{
    /// <summary>Initializes a new instance of the <see cref="ContentChangeLimit"/> class.</summary>
    /// <param name="count">The one count of the host.</param>
    public ContentChangeLimit(ContentChangeCount count)
    {
        _count = count;
    }

    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
    {
        HttpContext httpContext = context.HttpContext;
        if (!SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
        {
            return await next(context);
        }

        using RateLimitLease lease = _count.Take(accountId: accountId);
        if (lease.IsAcquired)
        {
            return await next(context);
        }

        var refused = new OnRejectedContext { HttpContext = httpContext, Lease = lease };
        await RateLimitRejection.WriteAsync(context: refused, window: _count.Window);
        return TypedResults.Empty;
    }

    private readonly ContentChangeCount _count;
}
