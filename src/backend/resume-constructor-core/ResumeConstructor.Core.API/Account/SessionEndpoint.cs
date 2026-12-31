using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The session endpoint, the one source of "who is signed in" for the app. It needs no session and always
/// answers 200: with the state <see cref="SessionState.SignedIn"/>, the e-mail address and the language of the
/// account for a request whose session names an account that exists, and with the state
/// <see cref="SessionState.SignedOut"/> and no other member for every other request. The answer never holds the
/// id of the account or its security stamp, and it may not be stored by a cache.
/// </summary>
internal static class SessionEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "getSession";

    /// <summary>
    /// Maps the session route at <see cref="ApiRoutes.AccountSession"/>, with its operation name, the tag of the
    /// account routes, the answer 200 and a ProblemDetails answer for 500. The route takes no limit and requires
    /// no session.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.AccountSession, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Answers 200 with the state of the caller. The id of the account is read from the principal of the
    /// request through <see cref="SessionAuthentication.TryGetAccountId"/>. A request whose session names an
    /// account that exists is signed in. Every other request is signed out: one without a session cookie, one
    /// whose cookie cannot be read, and one whose account is gone. A signed-out request that still carries the
    /// session cookie is signed out of the session scheme, so the answer deletes the cookie; a cookie that
    /// cannot be read and the cookie of an account that is gone are answered alike, so the answer does not tell
    /// whether a cookie was once valid. The answer carries <c>Cache-Control: no-store</c> in every state.
    /// </summary>
    /// <param name="sessionService">The application service that tells what a session shows of its account.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose answer gets the cache header and loses the cookie.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 200 answer with the state.</returns>
    internal static async Task<Ok<SessionResponseDto>> HandleAsync(
            ISessionService sessionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = NoStore;
        SessionAccountDto? account = null;
        if (SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
        {
            account = await sessionService.GetAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        if (account is not null)
        {
            return TypedResults.Ok(value: new SessionResponseDto(
                    state: SessionState.SignedIn,
                    email: account.Email,
                    language: account.Language));
        }

        if (httpContext.Request.Cookies.ContainsKey(key: SessionAuthentication.CookieName))
        {
            await authenticationService.SignOutAsync(
                    context: httpContext,
                    scheme: SessionAuthentication.Scheme,
                    properties: null);
        }

        return TypedResults.Ok(value: new SessionResponseDto(
                state: SessionState.SignedOut,
                email: null,
                language: null));
    }

    private const string NoStore = "no-store";
}
