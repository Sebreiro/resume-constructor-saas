using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The sign-up endpoint. It maps the body of the request into the command of the application layer and answers
/// with no body, so the answer tells nothing about the address.
/// </summary>
internal static class SignUpEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "signUp";

    /// <summary>
    /// Maps the sign-up route at <see cref="ApiRoutes.AccountSignUp"/>, with its operation name, the tag of the
    /// account routes, the answer 204 and a ProblemDetails answer for 500.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountSignUp, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>Signs the visitor up and answers 204 with no body.</summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="signUpService">The application service that signs a visitor up.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 204 answer.</returns>
    internal static async Task<NoContent> HandleAsync(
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

        await signUpService.SignUpAsync(command: command, cancellationToken: cancellationToken);
        return TypedResults.NoContent();
    }
}
