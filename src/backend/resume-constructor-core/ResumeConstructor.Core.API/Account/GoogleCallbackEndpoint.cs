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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint the identity provider sends the browser back to after a trip to Google, for a sign-in and for a
/// connect of a Google account to a signed-in account. It is the one <c>GET</c> of the product that changes
/// something, and no request of the app: a browser arrives here from another site. So it is protected by the
/// state value, which must equal the one in the flow cookie of this browser, and it never answers with a
/// problem body or a page of its own: every answer is a redirect to a page of the app, built by
/// <see cref="GoogleRedirects"/> from the public address of the settings. It reads the values <c>state</c>,
/// <c>error</c> and <c>code</c> of the query, in this order, and nothing else of the query. The account a
/// connect links is never a value of the request: it is the account of the session of this browser, and only
/// when the flow cookie names the same account.
/// </summary>
internal static class GoogleCallbackEndpoint
{
    /// <summary>
    /// Maps the callback at <see cref="ApiRoutes.AccountGoogleCallback"/> for <c>GET</c>, with the limit of
    /// callbacks per client address, <see cref="GoogleCallbackLimitPolicy"/>. The route is not part of the
    /// published contract: the app never calls it, and it has no answer a client could read. It does not
    /// require authorization: a sign-in arrives without a session, and a connect reads the session itself.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.AccountGoogleCallback, handler: HandleAsync)
                .RequireRateLimiting(policyName: GoogleCallbackLimitPolicy.Name)
                .ExcludeFromDescription();
    }

    /// <summary>
    /// Finishes a trip to Google, in this order. The flow cookie is taken, which deletes it, so it is used
    /// once. The state value of the query is compared, in fixed time, with the one of the flow cookie: without
    /// a readable flow cookie, and with another state value, the answer is a redirect with
    /// <see cref="GoogleResultCodes.Failed"/>, and nothing else of the request was read and nothing else was
    /// changed. Only then the cookie of a pending sign-up is deleted, and the other values are read. A flow
    /// that was started neither for a sign-in nor for a connect ends as failed. An <c>error</c> value of the
    /// provider ends the trip without a call to the provider: as <see cref="GoogleResultCodes.Cancelled"/>
    /// when it says that the person cancelled, and as failed otherwise, also when a code comes with it. A
    /// missing code ends it as failed. Then the purpose of the flow cookie decides what the code is for.
    /// <para>
    /// A sign-in: the use case redeems the code and applies the linking rule. A linked account is signed in
    /// with the session scheme, which sets the session cookie, and the browser goes to the sign-in page with
    /// the return path of the start and no result. A sign-up that starts sets the cookie of a pending sign-up,
    /// and the browser goes to the page that finishes a sign-up. Every other outcome goes to the sign-in page
    /// with the return path and its result, one of <see cref="GoogleResultCodes"/>.
    /// </para>
    /// <para>
    /// A connect: every answer is a redirect to the account page with one result, and never to another page.
    /// This holds from the moment the flow cookie is read, so also for another state value. The session of this
    /// browser must be the account the flow cookie names; without a session, and with the session of another
    /// account, the connect ends as failed before the provider is called, so the code is not redeemed and
    /// nothing is linked. Otherwise the use case redeems the code and links the Google account to the account
    /// of the session. A link that is stored gives the account a new security stamp, and the session cookie is
    /// issued again with it; the result is <see cref="GoogleResultCodes.Connected"/>. A Google account that
    /// another account holds ends as <see cref="GoogleResultCodes.GoogleInUse"/>. A session that ended since
    /// the start, as by a password reset, links nothing and ends as failed. A connect never sets the cookie of
    /// a pending sign-up and never signs another account in.
    /// </para>
    /// <para>
    /// An exception after the state value was compared, as from a database that cannot be written, ends the
    /// trip as failed too: a browser that came from the provider would show a problem body as a page with no
    /// way on. It is logged as one error with the type of the exception. It can come after a change was stored;
    /// the page the browser is sent to reads the stored state again.
    /// </para>
    /// </summary>
    /// <param name="googleSignInService">The application service that finishes a sign-in.</param>
    /// <param name="googleConnectService">The application service that finishes a connect.</param>
    /// <param name="cookies">The helper that reads and writes the cookies of the flow.</param>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="authenticationService">The service that signs a principal in with a scheme.</param>
    /// <param name="loggerFactory">The factory of the logger that gets the error of a failed callback.</param>
    /// <param name="httpContext">The request, whose answer gets the cookies and the redirect.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the empty result, after the redirect was written on the response.</returns>
    internal static async Task<EmptyHttpResult> HandleAsync(
            IGoogleSignInService googleSignInService,
            IGoogleConnectService googleConnectService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            IAuthenticationService authenticationService,
            ILoggerFactory loggerFactory,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        GoogleFlowState? flow = cookies.TakeFlow(httpContext: httpContext);
        if (flow is null
                || !IsTheStateOf(flow: flow, state: httpContext.Request.Query[key: StateName].ToString()))
        {
            return Ended(httpContext: httpContext, options: options, flow: flow, code: GoogleResultCodes.Failed);
        }

        try
        {
            return await FinishAsync(
                    flow: flow,
                    googleSignInService: googleSignInService,
                    googleConnectService: googleConnectService,
                    cookies: cookies,
                    options: options,
                    authenticationService: authenticationService,
                    httpContext: httpContext,
                    cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GoogleCallbackLog.CallbackFailed(
                    logger: loggerFactory.CreateLogger(type: typeof(GoogleCallbackEndpoint)),
                    exception: exception);
            return Ended(httpContext: httpContext, options: options, flow: flow, code: GoogleResultCodes.Failed);
        }
    }

    private const string CodeName = "code";
    private const string StateName = "state";
    private const string ErrorName = "error";
    private const string AccessDenied = "access_denied";

    /// <summary>
    /// Does the work of a callback whose state value is the one of the flow cookie: from the end of a pending
    /// sign-up to the redirect of the outcome.
    /// </summary>
    private static async Task<EmptyHttpResult> FinishAsync(
            GoogleFlowState flow,
            IGoogleSignInService googleSignInService,
            IGoogleConnectService googleConnectService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        IQueryCollection query = httpContext.Request.Query;
        cookies.DeletePendingSignUp(httpContext: httpContext);
        string code = query[key: CodeName].ToString();
        if (EndedBeforeACode(flow: flow, query: query, code: code) is string ended)
        {
            return Ended(httpContext: httpContext, options: options, flow: flow, code: ended);
        }

        var completion = new GoogleCompletionDto(
                code: code,
                redirectAddress: GoogleStartEndpoint.RedirectAddressOf(options: options.Value),
                nonce: flow.Nonce,
                codeVerifier: flow.CodeVerifier);
        if (flow.Purpose == GooglePurpose.Connect)
        {
            string result = await ConnectAsync(
                    flow: flow,
                    completion: completion,
                    googleConnectService: googleConnectService,
                    authenticationService: authenticationService,
                    httpContext: httpContext,
                    cancellationToken: cancellationToken);
            return Ended(httpContext: httpContext, options: options, flow: flow, code: result);
        }

        return await SignInAsync(
                flow: flow,
                completion: completion,
                googleSignInService: googleSignInService,
                cookies: cookies,
                options: options,
                authenticationService: authenticationService,
                httpContext: httpContext,
                cancellationToken: cancellationToken);
    }

    private static bool IsTheStateOf(GoogleFlowState flow, string state)
    {
        return state.Length > 0
                && CryptographicOperations.FixedTimeEquals(
                        left: Encoding.UTF8.GetBytes(s: state),
                        right: Encoding.UTF8.GetBytes(s: flow.State));
    }

    private static string? EndedBeforeACode(GoogleFlowState flow, IQueryCollection query, string code)
    {
        if (flow.Purpose is not (GooglePurpose.SignIn or GooglePurpose.Connect))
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

    /// <summary>
    /// Finishes a sign-in: the use case redeems the code and applies the linking rule, a linked account is
    /// signed in, a sign-up that starts gets its cookie, and the answer is the redirect of the outcome.
    /// </summary>
    private static async Task<EmptyHttpResult> SignInAsync(
            GoogleFlowState flow,
            GoogleCompletionDto completion,
            IGoogleSignInService googleSignInService,
            GoogleCookies cookies,
            IOptions<GoogleFlowOptions> options,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        GoogleCallbackResultDto result = await googleSignInService.CompleteAsync(
                completion: completion,
                cancellationToken: cancellationToken);
        if (result is
            {
                Outcome: GoogleCallbackOutcome.SignedIn,
                AccountId: Guid accountId,
                SecurityStamp: string stamp,
            })
        {
            await IssueTheSessionAsync(
                    accountId: accountId,
                    stamp: stamp,
                    authenticationService: authenticationService,
                    httpContext: httpContext);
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

    /// <summary>
    /// Finishes a connect and tells its result, one of <see cref="GoogleResultCodes"/>. The account is the one
    /// of the session of this browser, and only when the flow cookie names the same account: without a session,
    /// and with the session of another account, the result is failed and the use case is not called, so the
    /// provider is not asked and the code is not redeemed. A session whose security stamp is outdated at the
    /// moment the link would be stored links nothing, and the result is failed without a new cookie. A link
    /// that is stored now comes with the new security stamp of the account, and the session cookie is issued
    /// again with it.
    /// </summary>
    private static async Task<string> ConnectAsync(
            GoogleFlowState flow,
            GoogleCompletionDto completion,
            IGoogleConnectService googleConnectService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        if (!SessionAuthentication.TryGetSession(
                principal: httpContext.User,
                accountId: out Guid accountId,
                securityStamp: out string securityStamp)
                || flow.AccountId != accountId)
        {
            return GoogleResultCodes.Failed;
        }

        GoogleConnectResultDto result = await googleConnectService.ConnectAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                completion: completion,
                cancellationToken: cancellationToken);
        if (result is { Outcome: GoogleConnectOutcome.Connected, SecurityStamp: string stamp })
        {
            await IssueTheSessionAsync(
                    accountId: accountId,
                    stamp: stamp,
                    authenticationService: authenticationService,
                    httpContext: httpContext);
        }

        return result.Outcome switch
        {
            GoogleConnectOutcome.Connected => GoogleResultCodes.Connected,
            GoogleConnectOutcome.GoogleInUse => GoogleResultCodes.GoogleInUse,
            _ => GoogleResultCodes.Failed,
        };
    }

    private static async Task IssueTheSessionAsync(
            Guid accountId,
            string stamp,
            IAuthenticationService authenticationService,
            HttpContext httpContext)
    {
        await authenticationService.SignInAsync(
                context: httpContext,
                scheme: SessionAuthentication.Scheme,
                principal: SessionAuthentication.CreatePrincipal(accountId: accountId, securityStamp: stamp),
                properties: new AuthenticationProperties { IsPersistent = true });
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

    /// <summary>
    /// Sends the browser to the page where a trip ends with a result: the account page for a flow cookie of a
    /// connect, and the sign-in page, with the return path of the start, for every other flow cookie and
    /// without one.
    /// </summary>
    private static EmptyHttpResult Ended(
            HttpContext httpContext,
            IOptions<GoogleFlowOptions> options,
            GoogleFlowState? flow,
            string code)
    {
        if (flow is { Purpose: GooglePurpose.Connect })
        {
            return GoogleRedirects.Send(
                    response: httpContext.Response,
                    address: GoogleRedirects.AccountPage(options: options.Value, code: code));
        }

        return ToSignIn(httpContext: httpContext, options: options, flow: flow, code: code);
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
