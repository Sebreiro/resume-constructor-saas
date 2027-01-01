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
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that gives a password to the signed-in account, which has none: an account that signed up with
/// Google adds a password on its account page. The account is read from the session and from nowhere else; the
/// body holds the new password alone, so the route asks for no address and for no present password. It passes
/// both to the use case of the application layer and answers through <see cref="WayInAnswers"/>, which sets the
/// session cookie again when the password was added. A request without a session never reaches the handler:
/// the route requires authorization, and the session scheme answers 401, never a redirect.
/// </summary>
internal static class SetPasswordEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "setPassword";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountSetPassword"/>, with its operation name, the tag of the
    /// account routes, the requirement of a session, the answer 204 and a ProblemDetails answer for 400, 401,
    /// 409, 429 and 500. The route takes the limit of the route that uses a reset link,
    /// <see cref="ResetPasswordLimitPolicy"/>, per client address: both do the same work, one password hash,
    /// for the same client, and they count together. A request over the limit is answered 429 by the rate
    /// limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountSetPassword, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireAuthorization()
                .RequireRateLimiting(policyName: ResetPasswordLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Gives the account of the session a password. The id of the account and the security stamp are read from
    /// the principal of the request through <see cref="SessionAuthentication.TryGetSession"/>. A password that
    /// is added answers 204 with no body and sets the session cookie again, so this browser stays signed in
    /// while every other session of the account ends. A password that breaks the length rule answers 400 with
    /// the code <see cref="ProblemCode.ValidationFailed"/> and one field error on the new password. An account
    /// that has a password keeps it and answers 409 with the code <see cref="ProblemCode.PasswordAlreadySet"/>.
    /// A session whose account is gone, whose security stamp is outdated, as after a password reset, or whose
    /// principal names no account is ended and answers 401 with the code <see cref="ProblemCode.NotSignedIn"/>.
    /// No refusal stores anything or sets the session cookie.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="signInMethodsService">The application service that changes the ways into an account.</param>
    /// <param name="authenticationService">The service that signs a principal in or out with a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            SetPasswordRequestDto request,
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

        WayInChangeResultDto result = await signInMethodsService.SetPasswordAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                newPassword: request.NewPassword,
                cancellationToken: cancellationToken);
        return await WayInAnswers.ToAnswerAsync(
                result: result,
                accountId: accountId,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
