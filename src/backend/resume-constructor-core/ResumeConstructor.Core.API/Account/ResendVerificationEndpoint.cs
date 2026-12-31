using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that sends the verification e-mail of an account again. It passes the address of the body to
/// the use case of the application layer and maps the outcome into the answer: no body for every address that is
/// shaped like one, so the answer tells nothing about the address, and a problem body, written through
/// <see cref="ProblemResults"/>, for a text that is no address.
/// </summary>
internal static class ResendVerificationEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "resendVerification";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountResendVerification"/>, with its operation name, the tag of
    /// the account routes, the limit of such requests per client address,
    /// <see cref="ResendVerificationLimitPolicy"/>, the answer 204 and a ProblemDetails answer for 400, 429 and
    /// 500. A request over the limit is answered 429 by the rate limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountResendVerification, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: ResendVerificationLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Takes the request for the verification e-mail. Every address shaped like one answers 204 with no body,
    /// whether it has an account or not and whether the account is verified or not: only an account whose
    /// address is not verified gets the e-mail, and the answer does not say so. An empty address, or a text
    /// that is not an address, answers 400 with the code <see cref="ProblemCode.ValidationFailed"/> and one
    /// field error on the address.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="emailVerificationService">The application service that sends the e-mail again.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            ResendVerificationRequestDto request,
            IEmailVerificationService emailVerificationService,
            CancellationToken cancellationToken)
    {
        EmailVerificationResultDto result = await emailVerificationService.ResendAsync(
                email: request.Email,
                cancellationToken: cancellationToken);
        if (result.Outcome == EmailVerificationOutcome.Invalid)
        {
            return ProblemResults.Validation(errors: FieldErrorMapping.ToResponse(errors: result.Errors));
        }

        return TypedResults.NoContent();
    }
}
