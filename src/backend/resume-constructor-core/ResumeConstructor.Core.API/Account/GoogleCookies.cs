using System;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// Writes, reads and deletes the protected cookies of a sign-in at Google. The helper is not built yet: this
/// file holds the member the tests name, and it reads nothing.
/// </summary>
internal sealed class GoogleCookies
{
    /// <summary>Reads the flow cookie of a request and deletes it.</summary>
    /// <param name="httpContext">The request that carries the cookie, whose answer deletes it.</param>
    /// <returns>What the flow cookie holds, or nothing.</returns>
    /// <exception cref="NotSupportedException">Always: the helper is not built yet.</exception>
    internal GoogleFlowState? TakeFlow(HttpContext httpContext)
    {
        throw new NotSupportedException(message: $"The flow cookie of {httpContext.Request.Path} is not read yet.");
    }
}
