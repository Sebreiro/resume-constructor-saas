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
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The language endpoint, the first route that needs a session. It stores a language code for the account of
/// the session through the use case of the application layer and answers with no body. A request without a
/// session never reaches the handler: the route requires authorization, and the session scheme answers 401,
/// never a redirect. Every refusal of the handler is a problem body, written through
/// <see cref="ProblemResults"/>.
/// </summary>
internal static class LanguageEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "setLanguage";

    /// <summary>
    /// Maps the language route at <see cref="ApiRoutes.AccountLanguage"/>, with its operation name, the tag of
    /// the account routes, the requirement of a session, the answer 204 and a ProblemDetails answer for 400, 401
    /// and 500. The route takes no limit.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(pattern: ApiRoutes.AccountLanguage, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireAuthorization()
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Changes the language of the account of the session. The id of the account is read from the principal of
    /// the request through <see cref="SessionAuthentication.TryGetAccountId"/>. A language code that is stored
    /// answers 204 with no body. A text that is not shaped like a language code answers 400 with the code
    /// <see cref="ProblemCode.ValidationFailed"/> and one field error on the language. A session whose account
    /// is gone, or whose principal names no account, is ended: the request is signed out of the session scheme,
    /// so the answer deletes the cookie, and the answer is 401 with the code
    /// <see cref="ProblemCode.NotSignedIn"/>. A write that the store refuses is not caught here: it answers 500
    /// and ends no session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="sessionService">The application service that changes the language of an account.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            SetLanguageRequestDto request,
            ISessionService sessionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        if (!SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
        {
            return await EndTheSessionAsync(authenticationService: authenticationService, httpContext: httpContext);
        }

        SetLanguageResultDto result = await sessionService.SetLanguageAsync(
                accountId: accountId,
                language: request.Language,
                cancellationToken: cancellationToken);
        return result.Outcome switch
        {
            SetLanguageOutcome.Changed => TypedResults.NoContent(),
            SetLanguageOutcome.Invalid => ProblemResults.Validation(
                    errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
            _ => await EndTheSessionAsync(authenticationService: authenticationService, httpContext: httpContext),
        };
    }

    private static async Task<ProblemHttpResult> EndTheSessionAsync(
            IAuthenticationService authenticationService,
            HttpContext httpContext)
    {
        await authenticationService.SignOutAsync(
                context: httpContext,
                scheme: SessionAuthentication.Scheme,
                properties: null);
        return ProblemResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                code: ProblemCode.NotSignedIn);
    }
}
