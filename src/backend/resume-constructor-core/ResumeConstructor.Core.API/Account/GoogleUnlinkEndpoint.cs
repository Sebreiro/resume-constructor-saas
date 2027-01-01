using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that disconnects the Google account of the signed-in account, so that the account opens only
/// through its password. The account is read from the session and from nowhere else, and the request has no
/// body. It asks the use case of the application layer and answers through <see cref="WayInAnswers"/>, which
/// sets the session cookie again when the link was removed. A request without a session never reaches the
/// handler: the route requires authorization, and the session scheme answers 401, never a redirect. The
/// identity provider is not called: the link is a stored row, and removing it asks Google nothing.
/// </summary>
internal static class GoogleUnlinkEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "googleUnlink";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountGoogleUnlink"/>, with its operation name, the tag of the
    /// account routes, the requirement of a session, the answer 204 and a ProblemDetails answer for 401, 409
    /// and 500. The route takes no limit: it checks no secret, calls no provider and sends no e-mail.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountGoogleUnlink, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireAuthorization()
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Removes the Google link of the account of the session. The id of the account and the security stamp are
    /// read from the principal of the request through <see cref="SessionAuthentication.TryGetSession"/>. A link
    /// that is removed answers 204 with no body and sets the session cookie again, so this browser stays signed
    /// in while every other session of the account ends. An account that has no Google link answers 204 with no
    /// body too, and that answer changes nothing and sets no cookie. A link that is the last way in of the
    /// account stays and answers 409 with the code <see cref="ProblemCode.LastSignInMethod"/>. A session whose
    /// account is gone, whose security stamp is outdated, as after a password reset, or whose principal names
    /// no account is ended and answers 401 with the code <see cref="ProblemCode.NotSignedIn"/>. No refusal
    /// stores anything or sets the session cookie.
    /// </summary>
    /// <param name="signInMethodsService">The application service that changes the ways into an account.</param>
    /// <param name="authenticationService">The service that signs a principal in or out with a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            ISignInMethodsService signInMethodsService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        if (!SessionAuthentication.TryGetSession(
                principal: httpContext.User,
                accountId: out Guid accountId,
                securityStamp: out string securityStamp))
        {
            return await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext);
        }

        WayInChangeResultDto result = await signInMethodsService.DisconnectGoogleAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
        return await WayInAnswers.ToAnswerAsync(
                result: result,
                accountId: accountId,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
