using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that starts a trip to Google, for one of two purposes: a visitor signs in, or a signed-in user
/// connects a Google account to the account of the session. It asks the use case of the application layer for
/// the address of the identity provider, keeps the values of the trip in the flow cookie of the browser that
/// asked, through <see cref="GoogleCookies"/>, and answers the address; the app then moves the browser there.
/// The redirect address it gives the provider is the public address of the settings followed by the route of
/// the callback: it reads nothing of a request to build an address. A connect needs a session, and the account
/// it is started for is read from the session and from nowhere else. No answer is a redirect.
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
    /// The greatest size, in bytes, of a return path as the payload of the flow cookie holds it. JSON writes a
    /// character outside ASCII, an ampersand and a plus sign as six bytes, so a path inside
    /// <see cref="MaxReturnToLength"/> could make the cookie larger than the 4096 bytes a browser keeps.
    /// </summary>
    internal const int MaxReturnToBytes = 2000;

    /// <summary>
    /// Maps the start route at <see cref="ApiRoutes.AccountGoogleStart"/>, with its operation name, the tag of
    /// the account routes, the limit of starts per client address, <see cref="GoogleStartLimitPolicy"/>, the
    /// answer 200 and a ProblemDetails answer for 400, 401, 409, 429, 500 and 503. A request over the limit is
    /// answered 429 by the rate limiter and never reaches the handler. The route does not require
    /// authorization, because a sign-in is started without a session; the handler asks for the session itself
    /// when the purpose is a connect.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountGoogleStart, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: GoogleStartLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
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
    /// Starts a trip to Google. A start answers 200 with one value, the address of the identity provider, and
    /// sets the flow cookie with the state value, the nonce and the PKCE verifier of the trip, its purpose and,
    /// for a sign-in, the return path of the body; a return path of more than <see cref="MaxReturnToLength"/>
    /// characters, or of more than <see cref="MaxReturnToBytes"/> bytes in the cookie, is not kept, and none is
    /// ever read. The answer carries <c>Cache-Control: no-store</c>. A caller who is signed in may start a
    /// sign-in too.
    /// <para>
    /// A start with the purpose of a connect is judged before the provider is asked. Without a session the
    /// answer is 401 with the code <see cref="ProblemCode.NotSignedIn"/>. An account that has a Google link
    /// answers 409 with the code <see cref="ProblemCode.GoogleAlreadyConnected"/>. A session whose account is
    /// gone, or whose security stamp is outdated, as after a password reset, is ended and answers 401. None of
    /// these sets a flow cookie. Otherwise the flow cookie holds the purpose and the id of the account of the
    /// session, which the callback compares with its own session, and no return path, whatever the body holds:
    /// a connect ends on the account page.
    /// </para>
    /// <para>
    /// When the identity provider cannot be reached the answer is <see cref="ProblemResults.Unavailable"/>, 503
    /// as a problem body without a code, and no cookie is set. A body whose purpose is missing or is no value
    /// of the contract never reaches this handler: the framework cannot bind it and answers 400 as a problem
    /// body without a code, as on every route, so the purpose here is always one the contract names.
    /// </para>
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="googleSignInService">The application service that starts a trip to the provider.</param>
    /// <param name="googleConnectService">The application service that tells whether an account may connect.</param>
    /// <param name="sessionService">The application service that tells whether a session is current.</param>
    /// <param name="cookies">The helper that writes the flow cookie.</param>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose answer gets the cookie and the cache header.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 200 answer with the address, or the problem answer.</returns>
    internal static async Task<Results<Ok<GoogleStartResponseDto>, ProblemHttpResult>> HandleAsync(
            GoogleStartRequestDto request,
            IGoogleSignInService googleSignInService,
            IGoogleConnectService googleConnectService,
            ISessionService sessionService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        Guid? connectingAccountId = null;
        if (request.Purpose == GooglePurpose.Connect)
        {
            if (!SessionAuthentication.TryGetSession(
                    principal: httpContext.User,
                    accountId: out Guid accountId,
                    securityStamp: out string securityStamp))
            {
                return ProblemResults.Problem(
                        statusCode: StatusCodes.Status401Unauthorized,
                        code: ProblemCode.NotSignedIn);
            }

            ProblemHttpResult? refusal = await RefusalOfAConnectAsync(
                    accountId: accountId,
                    securityStamp: securityStamp,
                    googleConnectService: googleConnectService,
                    sessionService: sessionService,
                    authenticationService: authenticationService,
                    httpContext: httpContext,
                    cancellationToken: cancellationToken);
            if (refusal is not null)
            {
                return refusal;
            }

            connectingAccountId = accountId;
        }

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
                accountId: connectingAccountId,
                returnTo: connectingAccountId is null && IsKept(returnTo: request.ReturnTo) ? request.ReturnTo : null);
        httpContext.Response.Headers.CacheControl = NoStore;
        return TypedResults.Ok(value: new GoogleStartResponseDto(address: address));
    }

    private const string NoStore = "no-store";

    /// <summary>Tells whether a return path is short enough for the flow cookie, in characters and in bytes.</summary>
    private static bool IsKept(string? returnTo)
    {
        return returnTo is { Length: <= MaxReturnToLength }
                && JsonSerializer.SerializeToUtf8Bytes(value: returnTo).Length <= MaxReturnToBytes;
    }

    /// <summary>
    /// Tells why an account may not start a connect, or nothing when it may: 409 for an account that has a
    /// Google link, and the end of the session with 401 for a session whose security stamp is outdated or whose
    /// account is gone.
    /// </summary>
    private static async Task<ProblemHttpResult?> RefusalOfAConnectAsync(
            Guid accountId,
            string securityStamp,
            IGoogleConnectService googleConnectService,
            ISessionService sessionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        if (!await sessionService.IsStampCurrentAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken))
        {
            return await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext);
        }

        GoogleConnectOutcome outcome = await googleConnectService.CheckAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return outcome switch
        {
            GoogleConnectOutcome.Allowed => null,
            GoogleConnectOutcome.AlreadyConnected => ProblemResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    code: ProblemCode.GoogleAlreadyConnected),
            _ => await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext),
        };
    }
}
