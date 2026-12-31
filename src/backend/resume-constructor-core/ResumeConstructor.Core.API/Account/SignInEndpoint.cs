using System;
using System.Globalization;
using System.Security.Claims;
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
/// The sign-in endpoint. It passes the address and the password of the body to the use case of the application
/// layer and maps the outcome into the answer: for a sign-in that is accepted it signs the principal of the
/// account in with the session scheme, which sets the session cookie, and answers with no body; every other
/// outcome is a problem body, written through <see cref="ProblemResults"/>, and sets no cookie. No answer is a
/// redirect.
/// </summary>
internal static class SignInEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "signIn";

    /// <summary>
    /// Maps the sign-in route at <see cref="ApiRoutes.AccountSignIn"/>, with its operation name, the tag of the
    /// account routes, the limit of sign-ins per client address, <see cref="SignInLimitPolicy"/>, the answer 204
    /// and a ProblemDetails answer for 400, 401, 403, 429 and 500. A request over the limit is answered 429 by
    /// the rate limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountSignIn, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: SignInLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status403Forbidden)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Signs the caller in. The right address and password of an account whose address is verified answer 204
    /// with no body and set the session cookie, which is persistent: it outlives the browser session. An empty
    /// address or password answers 400 with the code <see cref="ProblemCode.ValidationFailed"/> and one field
    /// error per empty field. The right password of an account whose address is not verified answers 403 with
    /// the code <see cref="ProblemCode.EmailNotVerified"/>. A locked account answers 429 with the code
    /// <see cref="ProblemCode.RateLimited"/> and a <c>Retry-After</c> header, as a request over the limit of the
    /// client does, so the answer does not tell the two apart. Every other sign-in, for an address without an
    /// account and for a wrong password alike, answers 401 with the code
    /// <see cref="ProblemCode.InvalidCredentials"/>. Only an accepted sign-in that names its account issues a
    /// cookie.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="signInService">The application service that checks a sign-in.</param>
    /// <param name="authenticationService">The service that signs a principal in with a scheme.</param>
    /// <param name="httpContext">The request, whose answer gets the cookie or the header.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            SignInRequestDto request,
            ISignInService signInService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        SignInResultDto result = await signInService.SignInAsync(
                email: request.Email,
                password: request.Password,
                cancellationToken: cancellationToken);
        if (result is { Outcome: SignInOutcome.SignedIn, AccountId: Guid accountId, SecurityStamp: string stamp })
        {
            ClaimsPrincipal principal = SessionAuthentication.CreatePrincipal(
                    accountId: accountId,
                    securityStamp: stamp);
            await authenticationService.SignInAsync(
                    context: httpContext,
                    scheme: SessionAuthentication.Scheme,
                    principal: principal,
                    properties: new AuthenticationProperties { IsPersistent = true });
            return TypedResults.NoContent();
        }

        return result.Outcome switch
        {
            SignInOutcome.Invalid => ProblemResults.Validation(
                    errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
            SignInOutcome.EmailNotVerified => ProblemResults.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    code: ProblemCode.EmailNotVerified),
            SignInOutcome.LockedOut => LockedOut(httpContext: httpContext, lockedFor: result.LockedFor),
            _ => ProblemResults.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    code: ProblemCode.InvalidCredentials),
        };
    }

    private static ProblemHttpResult LockedOut(HttpContext httpContext, TimeSpan? lockedFor)
    {
        httpContext.Response.Headers.RetryAfter = WholeSeconds(time: lockedFor ?? TimeSpan.Zero);
        return ProblemResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                code: ProblemCode.RateLimited);
    }

    private static string WholeSeconds(TimeSpan time)
    {
        long seconds = Math.Max(val1: 1, val2: (long)Math.Ceiling(a: time.TotalSeconds));
        return seconds.ToString(provider: CultureInfo.InvariantCulture);
    }
}
