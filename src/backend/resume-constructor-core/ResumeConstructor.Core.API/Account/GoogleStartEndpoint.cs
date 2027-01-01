using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that starts a sign-in with Google. It asks the use case of the application layer for the
/// address of the identity provider, keeps the values of the sign-in in the flow cookie of the browser that
/// asked, through <see cref="GoogleCookies"/>, and answers the address; the app then moves the browser there.
/// The redirect address it gives the provider is the public address of the settings followed by the route of
/// the callback: it reads nothing of a request to build an address. No answer is a redirect.
/// </summary>
internal static class GoogleStartEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "googleStart";

    /// <summary>The greatest length of a return path that is kept for the time of a sign-in.</summary>
    internal const int MaxReturnToLength = 512;

    /// <summary>
    /// Maps the start route at <see cref="ApiRoutes.AccountGoogleStart"/>, with its operation name, the tag of
    /// the account routes, the limit of starts per client address, <see cref="GoogleStartLimitPolicy"/>, the
    /// answer 200 and a ProblemDetails answer for 400, 429, 500 and 503. A request over the limit is answered
    /// 429 by the rate limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountGoogleStart, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: GoogleStartLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError)
                .ProducesProblem(statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>
    /// Builds the redirect address the identity provider sends the browser back to: the public address of the
    /// settings, without a slash at its end, followed by <see cref="ApiRoutes.AccountGoogleCallback"/>. The
    /// start and the callback give the provider the same address, and it is the one registered at the
    /// provider.
    /// </summary>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <returns>The absolute redirect address.</returns>
    internal static string RedirectAddressOf(GoogleFlowOptions options)
    {
        return options.PublicAddress.TrimEnd(trimChar: '/') + ApiRoutes.AccountGoogleCallback;
    }

    /// <summary>
    /// Starts a sign-in with Google. A start answers 200 with one value, the address of the identity provider,
    /// and sets the flow cookie with the state value, the nonce and the PKCE verifier of the sign-in, its
    /// purpose and the return path of the body; a return path of more than
    /// <see cref="MaxReturnToLength"/> characters is not kept, and none is ever read. The answer carries
    /// <c>Cache-Control: no-store</c>. A caller who is signed in may start a sign-in too. When the identity
    /// provider cannot be reached the answer is <see cref="ProblemResults.Unavailable"/>, 503 as a problem
    /// body without a code, and no cookie is set. A body whose purpose is missing or is no value of the
    /// contract never reaches this handler: the framework cannot bind it and answers 400 as a problem body
    /// without a code, as on every route, so the purpose here is always one the contract names.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="googleSignInService">The application service that starts a sign-in.</param>
    /// <param name="cookies">The helper that writes the flow cookie.</param>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="httpContext">The request, whose answer gets the cookie and the cache header.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 200 answer with the address, or the problem answer.</returns>
    internal static async Task<Results<Ok<GoogleStartResponseDto>, ProblemHttpResult>> HandleAsync(
            GoogleStartRequestDto request,
            IGoogleSignInService googleSignInService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        GoogleStartResultDto result = await googleSignInService.StartAsync(
                redirectAddress: RedirectAddressOf(options: options.Value),
                cancellationToken: cancellationToken);
        if (result is not
            {
                Outcome: GoogleStartOutcome.Started,
                Address: string address,
                State: string state,
                Nonce: string nonce,
                CodeVerifier: string codeVerifier,
            })
        {
            return ProblemResults.Unavailable();
        }

        cookies.WriteFlow(
                httpContext: httpContext,
                state: state,
                nonce: nonce,
                codeVerifier: codeVerifier,
                purpose: request.Purpose,
                accountId: null,
                returnTo: request.ReturnTo is { Length: <= MaxReturnToLength } returnTo ? returnTo : null);
        httpContext.Response.Headers.CacheControl = NoStore;
        return TypedResults.Ok(value: new GoogleStartResponseDto(address: address));
    }

    private const string NoStore = "no-store";
}
