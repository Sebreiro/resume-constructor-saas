using System;
using System.Globalization;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The answer of a request that a limit refused. The policies of the rate limiter and the endpoint filter
/// <see cref="LibraryChangeLimit"/> write it. The answer sets the status 429 itself, so it does not matter
/// whether the caller has set it before.
/// </summary>
internal static class RateLimitRejection
{
    /// <summary>
    /// Writes the <c>Retry-After</c> header, as whole seconds rounded up, and a problem body through the problem
    /// details service. The header holds the time after which the client may try again as the lease names it.
    /// The lease of a sliding window names no time, so the header then holds the window of the limit, after
    /// which every spent permit is back. The body gets the code <c>RateLimited</c> by its status. Nothing is
    /// logged, so no client address reaches a log.
    /// </summary>
    /// <param name="context">The refused request with its lease.</param>
    /// <param name="window">The window of the limit that refused the request.</param>
    /// <returns>A task that completes when the answer is written.</returns>
    internal static async ValueTask WriteAsync(OnRejectedContext context, TimeSpan window)
    {
        HttpContext httpContext = context.HttpContext;
        TimeSpan retryAfter = context.Lease.TryGetMetadata(
                metadataName: MetadataName.RetryAfter,
                metadata: out TimeSpan namedByTheLease)
                ? namedByTheLease
                : window;
        httpContext.Response.Headers.RetryAfter = WholeSeconds(time: retryAfter);
        await TypedResults.Problem(statusCode: StatusCodes.Status429TooManyRequests)
                .ExecuteAsync(httpContext: httpContext);
    }

    private static string WholeSeconds(TimeSpan time)
    {
        long seconds = Math.Max(val1: 1, val2: (long)Math.Ceiling(a: time.TotalSeconds));
        return seconds.ToString(provider: CultureInfo.InvariantCulture);
    }
}
