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
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that tells which ways to sign in the signed-in account has: whether it has a password and
/// whether it is linked to a Google account. The account page of the app asks it to decide what it offers. The
/// session answer does not hold these values, so that it keeps the shape it has. A request without a session
/// never reaches the handler: the route requires authorization, and the session scheme answers 401, never a
/// redirect. The answer may not be stored by a cache.
/// </summary>
internal static class SignInMethodsEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "getSignInMethods";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountSignInMethods"/>, with its operation name, the tag of the
    /// account routes, the requirement of a session, the answer 200 and a ProblemDetails answer for 401 and
    /// 500. The route takes no limit: it reads two values and costs no password hash.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.AccountSignInMethods, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireAuthorization()
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Answers 200 with the two values of the account of the session. The id of the account is read from the
    /// principal of the request through <see cref="SessionAuthentication.TryGetAccountId"/>. A session whose
    /// account is gone, or whose principal names no account, is ended and answers 401 with the code
    /// <see cref="ProblemCode.NotSignedIn"/>. Every answer carries <c>Cache-Control: no-store</c>, as the
    /// session answer does.
    /// </summary>
    /// <param name="signInMethodsService">The application service that tells the ways into an account.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 200 answer with the two values, or the problem answer.</returns>
    internal static async Task<Results<Ok<SignInMethodsResponseDto>, ProblemHttpResult>> HandleAsync(
            ISignInMethodsService signInMethodsService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = NoStore;
        SignInMethodsResultDto? methods = null;
        if (SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
        {
            methods = await signInMethodsService.GetAsync(
                    accountId: accountId,
                    cancellationToken: cancellationToken);
        }

        if (methods is null)
        {
            return await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext);
        }

        return TypedResults.Ok(value: new SignInMethodsResponseDto(
                hasPassword: methods.HasPassword,
                hasGoogle: methods.HasGoogle));
    }

    private const string NoStore = "no-store";
}
