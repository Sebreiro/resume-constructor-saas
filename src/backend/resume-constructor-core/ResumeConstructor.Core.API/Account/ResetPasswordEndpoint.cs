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
/// The endpoint that sets a new password of an account with a reset link. The reset page of the app posts the
/// account id and the token of the link with the new password to it. It passes them to the use case of the
/// application layer and maps the outcome into the answer: no body for a password that is set, and a problem
/// body, written through <see cref="ProblemResults"/>, for a new password that breaks a rule and for every link
/// that cannot be used. No answer signs anybody in. The answer of a password that is set signs the browser
/// that sent the request out: it deletes the session cookie, so a browser that was signed in does not stay
/// signed in on a cookie the stamp check has not looked at yet.
/// </summary>
internal static class ResetPasswordEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "resetPassword";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountResetPassword"/>, with its operation name, the tag of the
    /// account routes, the limit of such requests per client address, <see cref="ResetPasswordLimitPolicy"/>, the
    /// answer 204 and a ProblemDetails answer for 400 and 500. A request over the limit is answered 429 by the
    /// rate limiter and never reaches the handler; the published contract does not name that answer yet.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountResetPassword, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: ResetPasswordLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Sets the new password of the account the link names. The right link with a password that keeps the
    /// rules answers 204 with no body, once, and the answer signs the request out of the session scheme, as the
    /// sign-out route does, whether the request carried a session or not: it deletes the session cookie of the
    /// browser. A new password that breaks a rule answers 400 with the code
    /// <see cref="ProblemCode.ValidationFailed"/> and one field error on the new password. Every link that
    /// cannot be used answers 400 with the code <see cref="ProblemCode.LinkInvalid"/>, whatever is wrong with
    /// it. The two 400 answers leave the session of the browser as it was.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="passwordResetService">The application service that sets the new password.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose answer deletes the cookie.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            ResetPasswordRequestDto request,
            IPasswordResetService passwordResetService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        PasswordResetResultDto result = await passwordResetService.ResetAsync(
                accountId: request.AccountId,
                token: request.Token,
                newPassword: request.NewPassword,
                cancellationToken: cancellationToken);
        if (result.Outcome == PasswordResetOutcome.Done)
        {
            await authenticationService.SignOutAsync(
                    context: httpContext,
                    scheme: SessionAuthentication.Scheme,
                    properties: null);
            return TypedResults.NoContent();
        }

        if (result.Outcome == PasswordResetOutcome.Invalid)
        {
            return ProblemResults.Validation(errors: FieldErrorMapping.ToResponse(errors: result.Errors));
        }

        return ProblemResults.Problem(statusCode: StatusCodes.Status400BadRequest, code: ProblemCode.LinkInvalid);
    }
}
