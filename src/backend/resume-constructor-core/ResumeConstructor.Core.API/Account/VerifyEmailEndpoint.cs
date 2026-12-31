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
/// The endpoint that verifies the e-mail address of an account. The verification page of the app posts the
/// account id and the token of the link to it. It passes both to the use case of the application layer and maps
/// the outcome into the answer: no body for an address that is verified, and one problem body, written through
/// <see cref="ProblemResults"/>, for every link that cannot be used. No answer sets a cookie: verifying an
/// address signs nobody in.
/// </summary>
internal static class VerifyEmailEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "verifyEmail";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountVerifyEmail"/>, with its operation name, the tag of the
    /// account routes, the limit of such requests per client address, <see cref="VerifyEmailLimitPolicy"/>, the
    /// answer 204 and a ProblemDetails answer for 400 and 500. A request over the limit is answered 429 by the
    /// rate limiter and never reaches the handler; the published contract does not name that answer yet.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountVerifyEmail, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: VerifyEmailLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Verifies the address of the account the link names. The right link answers 204 with no body, also when
    /// it is used again within its lifetime. Every other link answers 400 with the code
    /// <see cref="ProblemCode.LinkInvalid"/>, whatever is wrong with it: a broken, foreign or old token, an id
    /// of no account, a text that is no id, or an empty member. The answer signs nobody in.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="emailVerificationService">The application service that verifies an address.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            VerifyEmailRequestDto request,
            IEmailVerificationService emailVerificationService,
            CancellationToken cancellationToken)
    {
        EmailVerificationResultDto result = await emailVerificationService.VerifyAsync(
                accountId: request.AccountId,
                token: request.Token,
                cancellationToken: cancellationToken);
        if (result.Outcome == EmailVerificationOutcome.Done)
        {
            return TypedResults.NoContent();
        }

        return ProblemResults.Problem(statusCode: StatusCodes.Status400BadRequest, code: ProblemCode.LinkInvalid);
    }
}
