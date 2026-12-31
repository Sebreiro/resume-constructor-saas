using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// The events of the session scheme. The service is an API for an app, not a site with pages, so it never sends
/// a caller to another address: a request that needs a session and has none is answered 401, and a request
/// that is not allowed 403, each with no <c>Location</c> header. The scheme makes one instance per request.
/// </summary>
internal sealed class SessionCookieEvents : CookieAuthenticationEvents
{
    /// <summary>Answers a request that needs a session and has none with 401, and names no sign-in page.</summary>
    /// <param name="context">The request with the address the scheme would send the caller to.</param>
    /// <returns>A completed task.</returns>
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    /// <summary>Answers a request that is not allowed with 403, and names no page.</summary>
    /// <param name="context">The request with the address the scheme would send the caller to.</param>
    /// <returns>A completed task.</returns>
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
