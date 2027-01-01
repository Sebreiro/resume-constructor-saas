using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// The events of the session scheme. The service is an API for an app, not a site with pages, so it never sends
/// a caller to another address: a request that needs a session and has none is answered 401, and a request that
/// is not allowed 403, each with no <c>Location</c> header. The events also compare the security stamp of a
/// session with the stored stamp of its account, once the cookie is as old as
/// <c>Session:StampCheckInterval</c>: a session whose stamp is current gets its cookie again, and a session
/// whose stamp is outdated, or whose account is gone, ends. Until that check, at most one interval after the
/// stamp of an account changed, an older session still works, but it changes no way in: a route that does so
/// compares the stamp itself. The scheme makes one instance per request, and the class writes no log line.
/// </summary>
internal sealed class SessionCookieEvents : CookieAuthenticationEvents
{
    /// <summary>Initializes a new instance of the <see cref="SessionCookieEvents"/> class.</summary>
    /// <param name="sessions">The use case that tells whether a security stamp is still current.</param>
    /// <param name="sessionOptions">The settings of the session, with the interval of the stamp check.</param>
    /// <param name="timeProvider">The clock of the host.</param>
    public SessionCookieEvents(
            ISessionService sessions,
            IOptions<SessionOptions> sessionOptions,
            TimeProvider timeProvider)
    {
        _sessions = sessions;
        _sessionOptions = sessionOptions;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Checks the security stamp of a session whose cookie is as old as the interval of the stamp check, or
    /// older, or has no issue time. A younger cookie is accepted as it is, and the account is not asked. When the
    /// stamp is still the stamp of the account, the cookie is issued again with a new issue time, so the next
    /// check comes one interval later. When the stamp is outdated, the account is gone, or the principal lacks
    /// the id or the stamp, the principal is rejected and the scheme is signed out: the answer deletes the
    /// cookie, and the request goes on as a request without a session.
    /// </summary>
    /// <param name="context">The request with the principal and the properties read from its cookie.</param>
    /// <returns>A task that completes when the principal is accepted, marked for renewal or rejected.</returns>
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!IsCheckDue(issuedAt: context.Properties.IssuedUtc))
        {
            return;
        }

        bool isCurrent = await IsStampCurrentAsync(
                principal: context.Principal,
                cancellationToken: context.HttpContext.RequestAborted);
        if (isCurrent)
        {
            context.ShouldRenew = true;
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(scheme: SessionAuthentication.Scheme);
    }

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

    private readonly ISessionService _sessions;
    private readonly IOptions<SessionOptions> _sessionOptions;
    private readonly TimeProvider _timeProvider;

    private bool IsCheckDue(DateTimeOffset? issuedAt)
    {
        return issuedAt is not { } issued
                || _timeProvider.GetUtcNow() - issued >= _sessionOptions.Value.StampCheckInterval;
    }

    private async Task<bool> IsStampCurrentAsync(ClaimsPrincipal? principal, CancellationToken cancellationToken)
    {
        return principal is not null
                && SessionAuthentication.TryGetSession(
                        principal: principal,
                        accountId: out Guid accountId,
                        securityStamp: out string stamp)
                && await _sessions.IsStampCurrentAsync(
                        accountId: accountId,
                        securityStamp: stamp,
                        cancellationToken: cancellationToken);
    }
}
