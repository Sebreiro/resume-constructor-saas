using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The one mapping from the outcome of a change of the ways to sign in to the answer of the route that asked
/// for it. Every route that adds or removes a way in answers through it, so they all answer alike. A change
/// that is made gives the account a new security stamp, which ends every session that holds an older one, the
/// session of the request included. So the answer of a change that is made signs the principal of the new
/// stamp in with the session scheme, as the sign-in route does: the browser that made the change gets its
/// session cookie again and stays signed in, and every other session of the account ends at its next stamp
/// check. No other answer sets the session cookie. No answer is a redirect.
/// </summary>
internal static class WayInAnswers
{
    /// <summary>
    /// Makes the answer of a change. A change that is made answers 204 with no body and sets the session cookie
    /// again, persistent, with the new security stamp of the account. A change that had nothing to remove
    /// answers 204 with no body and sets no cookie: the state that was asked for holds already, nothing was
    /// stored, and no session ends. A value that breaks a rule answers 400 with the code
    /// <see cref="ProblemCode.ValidationFailed"/> and its field errors. The last way in of an account answers
    /// 409 with the code <see cref="ProblemCode.LastSignInMethod"/>, and a password for an account that has one
    /// answers 409 with the code <see cref="ProblemCode.PasswordAlreadySet"/>. Every other outcome means that
    /// the session may not change the account, because the account is gone or the security stamp of the session
    /// is outdated: the session is ended, as <see cref="EndTheSessionAsync"/> ends it.
    /// </summary>
    /// <param name="result">How the change ended, with what belongs to that outcome.</param>
    /// <param name="accountId">The id of the account of the session, which the change was made for.</param>
    /// <param name="authenticationService">The service that signs a principal in or out with a scheme.</param>
    /// <param name="httpContext">The request, whose answer gets or loses the cookie.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> ToAnswerAsync(
            WayInChangeResultDto result,
            Guid accountId,
            IAuthenticationService authenticationService,
            HttpContext httpContext)
    {
        if (result is { Outcome: WayInChangeOutcome.Done, SecurityStamp: string stamp })
        {
            await authenticationService.SignInAsync(
                    context: httpContext,
                    scheme: SessionAuthentication.Scheme,
                    principal: SessionAuthentication.CreatePrincipal(accountId: accountId, securityStamp: stamp),
                    properties: new AuthenticationProperties { IsPersistent = true });
            return TypedResults.NoContent();
        }

        return result.Outcome switch
        {
            WayInChangeOutcome.NothingToRemove => TypedResults.NoContent(),
            WayInChangeOutcome.Invalid => ProblemResults.Validation(
                    errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
            WayInChangeOutcome.LastWayIn => ProblemResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    code: ProblemCode.LastSignInMethod),
            WayInChangeOutcome.PasswordAlreadySet => ProblemResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    code: ProblemCode.PasswordAlreadySet),
            _ => await EndTheSessionAsync(authenticationService: authenticationService, httpContext: httpContext),
        };
    }

    /// <summary>
    /// Ends the session of a request whose account is gone, whose security stamp is outdated or whose principal
    /// names no account: the request is signed out of the session scheme, so the answer deletes the cookie, and
    /// the answer is 401 with the code <see cref="ProblemCode.NotSignedIn"/>.
    /// </summary>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose answer deletes the cookie.</param>
    /// <returns>A task whose result is the 401 answer.</returns>
    internal static async Task<ProblemHttpResult> EndTheSessionAsync(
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
