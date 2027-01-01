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
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that finishes a sign-up with Google. Who signs up is read from the cookie of a pending sign-up
/// of the browser, through <see cref="GoogleCookies"/>, and from nowhere else: the body carries the acceptance
/// of the two documents, their version names and the language, and no member of it names a person. The
/// endpoint passes both to the use case of the application layer and maps the outcome into the answer: for an
/// account that was made it deletes the cookie of a pending sign-up and signs the principal of the account in
/// with the session scheme, which sets the session cookie, and answers with no body; every other outcome is a
/// problem body, written through <see cref="ProblemResults"/>, and sets no session cookie. No answer is a
/// redirect.
/// </summary>
internal static class GoogleSignUpEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "googleSignUp";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountGoogleSignUp"/>, with its operation name, the tag of the
    /// account routes, the limit of sign-ups with Google per client address,
    /// <see cref="GoogleSignUpLimitPolicy"/>, the answer 204 and a ProblemDetails answer for 409, 429 and 500.
    /// A request over the limit is answered 429 by the rate limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountGoogleSignUp, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: GoogleSignUpLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Finishes the sign-up that is pending in the browser. An accepted sign-up answers 204 with no body,
    /// deletes the cookie of a pending sign-up and sets the session cookie, which is persistent, as the sign-in
    /// route sets it. A caller who is signed in already is not refused: the new session replaces the old one.
    /// Every other sign-up answers 409 with the code <see cref="ProblemCode.GoogleSignUpExpired"/>.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="googleSignUpService">The application service that finishes a sign-up with Google.</param>
    /// <param name="cookies">The helper that reads and deletes the cookie of a pending sign-up.</param>
    /// <param name="authenticationService">The service that signs a principal in with a scheme.</param>
    /// <param name="httpContext">The request that carries the cookie, whose answer gets the cookies.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            GoogleSignUpRequestDto request,
            IGoogleSignUpService googleSignUpService,
            GoogleCookies cookies,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        GooglePendingSignUp? pending = cookies.ReadPendingSignUp(httpContext: httpContext);
        if (pending is null)
        {
            return Expired();
        }

        var command = new GoogleSignUpCommandDto(
                subject: pending.Subject,
                email: pending.Email,
                acceptsDocuments: request.AcceptsDocuments,
                termsVersion: request.TermsVersion,
                privacyVersion: request.PrivacyVersion,
                language: request.Language);
        GoogleSignUpResultDto result = await googleSignUpService.SignUpAsync(
                command: command,
                cancellationToken: cancellationToken);
        if (result is not
            {
                Outcome: GoogleSignUpOutcome.Created,
                AccountId: Guid accountId,
                SecurityStamp: string stamp,
            })
        {
            return Expired();
        }

        cookies.DeletePendingSignUp(httpContext: httpContext);
        await authenticationService.SignInAsync(
                context: httpContext,
                scheme: SessionAuthentication.Scheme,
                principal: SessionAuthentication.CreatePrincipal(accountId: accountId, securityStamp: stamp),
                properties: new AuthenticationProperties { IsPersistent = true });
        return TypedResults.NoContent();
    }

    private static ProblemHttpResult Expired()
    {
        return ProblemResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                code: ProblemCode.GoogleSignUpExpired);
    }
}
