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
/// The sign-up endpoint. It maps the body of the request into the command of the application layer and maps the
/// outcome of the use case into the answer: no body for a sign-up that was taken, so the answer tells nothing
/// about the address, and a problem body, written through <see cref="ProblemResults"/>, for a refused one.
/// </summary>
internal static class SignUpEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "signUp";

    /// <summary>
    /// Maps the sign-up route at <see cref="ApiRoutes.AccountSignUp"/>, with its operation name, the tag of the
    /// account routes, the limit of sign-ups per client address, <see cref="SignUpLimitPolicy"/>, the answer 204
    /// and a ProblemDetails answer for 400, 409, 429 and 500. A request over the limit is answered 429 by the
    /// rate limiter and never reaches the handler.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountSignUp, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .RequireRateLimiting(policyName: SignUpLimitPolicy.Name)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Signs the visitor up. A sign-up that was taken answers 204 with no body. One that breaks a rule of a field
    /// answers 400 with the code <see cref="ProblemCode.ValidationFailed"/> and one field error per broken rule.
    /// One that names another version of a legal document than the current one answers 409 with the code
    /// <see cref="ProblemCode.DocumentsChanged"/>.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="signUpService">The application service that signs a visitor up.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer or the problem answer.</returns>
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
            SignUpRequestDto request,
            ISignUpService signUpService,
            CancellationToken cancellationToken)
    {
        var command = new SignUpCommandDto(
                email: request.Email,
                password: request.Password,
                acceptsDocuments: request.AcceptsDocuments,
                termsVersion: request.TermsVersion,
                privacyVersion: request.PrivacyVersion,
                language: request.Language);

        SignUpResultDto result = await signUpService.SignUpAsync(
                command: command,
                cancellationToken: cancellationToken);
        return result.Outcome switch
        {
            SignUpOutcome.Invalid => ProblemResults.Validation(
                    errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
            SignUpOutcome.DocumentsChanged => ProblemResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    code: ProblemCode.DocumentsChanged),
            _ => TypedResults.NoContent(),
        };
    }
}
