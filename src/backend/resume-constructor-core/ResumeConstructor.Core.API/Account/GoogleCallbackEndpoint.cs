using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint the identity provider sends the browser back to after a sign-in at Google. It is the one
/// <c>GET</c> of the product that changes something, and no request of the app: a browser arrives here from
/// another site. So it is protected by the state value, which must equal the one in the flow cookie of this
/// browser, and it never answers with a problem body or a page of its own: every answer is a redirect to a page
/// of the app, built by <see cref="GoogleRedirects"/> from the public address of the settings. It reads the
/// values <c>state</c>, <c>error</c> and <c>code</c> of the query, in this order, and nothing else of the
/// request.
/// </summary>
internal static class GoogleCallbackEndpoint
{
    /// <summary>
    /// Maps the callback at <see cref="ApiRoutes.AccountGoogleCallback"/> for <c>GET</c>, with the limit of
    /// callbacks per client address, <see cref="GoogleCallbackLimitPolicy"/>. The route is not part of the
    /// published contract: the app never calls it, and it has no answer a client could read.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.AccountGoogleCallback, handler: HandleAsync)
                .RequireRateLimiting(policyName: GoogleCallbackLimitPolicy.Name)
                .ExcludeFromDescription();
    }

    /// <summary>
    /// Finishes a sign-in with Google, in this order. The flow cookie is taken, which deletes it, so it is
    /// used once. The state value of the query is compared, in fixed time, with the one of the flow cookie:
    /// without a readable flow cookie, and with another state value, the answer is the sign-in page with
    /// <see cref="GoogleResultCodes.Failed"/>, and nothing else of the request was read and nothing else was
    /// changed. Only then the cookie of a pending sign-up is deleted, and the other values are read. A flow
    /// that was not started for a sign-in ends as failed. An <c>error</c> value of the provider ends the
    /// sign-in without a call to the provider: as <see cref="GoogleResultCodes.Cancelled"/> when it says that
    /// the person cancelled, and as failed otherwise, also when a code comes with it. A missing code ends it as
    /// failed. Then the use case redeems the code and applies the linking rule. A linked account is signed in
    /// with the session scheme, which sets the session cookie, and the browser goes to the sign-in page with
    /// the return path of the start and no result. A sign-up that starts sets the cookie of a pending sign-up,
    /// and the browser goes to the page that finishes a sign-up. Every other outcome goes to the sign-in page
    /// with the return path and its result, one of <see cref="GoogleResultCodes"/>.
    /// </summary>
    /// <param name="googleSignInService">The application service that finishes a sign-in.</param>
    /// <param name="cookies">The helper that reads and writes the cookies of the flow.</param>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="authenticationService">The service that signs a principal in with a scheme.</param>
    /// <param name="httpContext">The request, whose answer gets the cookies and the redirect.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the empty result, after the redirect was written on the response.</returns>
    internal static async Task<EmptyHttpResult> HandleAsync(
            IGoogleSignInService googleSignInService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        IQueryCollection query = httpContext.Request.Query;
        GoogleFlowState? flow = cookies.TakeFlow(httpContext: httpContext);
        if (flow is null || !IsTheStateOf(flow: flow, state: query[key: StateName].ToString()))
        {
            return ToSignIn(httpContext: httpContext, options: options, flow: flow, code: GoogleResultCodes.Failed);
        }

        cookies.DeletePendingSignUp(httpContext: httpContext);
        string code = query[key: CodeName].ToString();
        if (EndedBeforeACode(flow: flow, query: query, code: code) is string ended)
        {
            return ToSignIn(httpContext: httpContext, options: options, flow: flow, code: ended);
        }

        GoogleCallbackResultDto result = await googleSignInService.CompleteAsync(
                completion: new GoogleCompletionDto(
                        code: code,
                        redirectAddress: GoogleStartEndpoint.RedirectAddressOf(options: options.Value),
                        nonce: flow.Nonce,
                        codeVerifier: flow.CodeVerifier),
                cancellationToken: cancellationToken);
        if (result is
            {
                Outcome: GoogleCallbackOutcome.SignedIn,
                AccountId: Guid accountId,
                SecurityStamp: string stamp,
            })
        {
            await authenticationService.SignInAsync(
                    context: httpContext,
                    scheme: SessionAuthentication.Scheme,
                    principal: SessionAuthentication.CreatePrincipal(accountId: accountId, securityStamp: stamp),
                    properties: new AuthenticationProperties { IsPersistent = true });
            return ToSignIn(httpContext: httpContext, options: options, flow: flow, code: null);
        }

        if (result is { Outcome: GoogleCallbackOutcome.SignUpPending, Subject: string subject, Email: string email })
        {
            cookies.WritePendingSignUp(httpContext: httpContext, subject: subject, email: email);
            return GoogleRedirects.Send(
                    response: httpContext.Response,
                    address: GoogleRedirects.SignUpPage(options: options.Value));
        }

        return ToSignIn(
                httpContext: httpContext,
                options: options,
                flow: flow,
                code: CodeOf(outcome: result.Outcome));
    }

    private const string CodeName = "code";
    private const string StateName = "state";
    private const string ErrorName = "error";
    private const string AccessDenied = "access_denied";

    private static bool IsTheStateOf(GoogleFlowState flow, string state)
    {
        return state.Length > 0
                && CryptographicOperations.FixedTimeEquals(
                        left: Encoding.UTF8.GetBytes(s: state),
                        right: Encoding.UTF8.GetBytes(s: flow.State));
    }

    private static string? EndedBeforeACode(GoogleFlowState flow, IQueryCollection query, string code)
    {
        if (flow.Purpose != GooglePurpose.SignIn)
        {
            return GoogleResultCodes.Failed;
        }

        if (query.TryGetValue(key: ErrorName, value: out StringValues error))
        {
            return string.Equals(a: error.ToString(), b: AccessDenied, comparisonType: StringComparison.Ordinal)
                    ? GoogleResultCodes.Cancelled
                    : GoogleResultCodes.Failed;
        }

        return code.Length == 0 ? GoogleResultCodes.Failed : null;
    }

    private static string CodeOf(GoogleCallbackOutcome outcome)
    {
        return outcome switch
        {
            GoogleCallbackOutcome.EmailNotVerified => GoogleResultCodes.EmailNotVerified,
            GoogleCallbackOutcome.AccountExists => GoogleResultCodes.AccountExists,
            _ => GoogleResultCodes.Failed,
        };
    }

    private static EmptyHttpResult ToSignIn(
            HttpContext httpContext,
            IOptions<GoogleFlowOptions> options,
            GoogleFlowState? flow,
            string? code)
    {
        return GoogleRedirects.Send(
                response: httpContext.Response,
                address: GoogleRedirects.SignInPage(options: options.Value, returnTo: flow?.ReturnTo, code: code));
    }
}
