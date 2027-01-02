using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.API.Session;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoint that saves the profile of the signed-in account. The first save makes the profile and every later
/// one changes it.
/// </summary>
internal static class SaveProfileEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "saveProfile";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.LibraryProfile"/> with its operation name and a ProblemDetails answer for
    /// 400, 404 and 409.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(pattern: ApiRoutes.LibraryProfile, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
    }

    /// <summary>
    /// Saves the profile of the account of the session and answers 200 with the stored one. Whose profile it is comes
    /// from the session alone; the library id of the body is only compared with it. Every refusal is the one of
    /// <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="libraryService">The use cases of a library as a whole.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored profile or the problem answer.</returns>
    internal static async Task<Results<Ok<ProfileResponseDto>, ProblemHttpResult>> HandleAsync(
            SaveProfileRequestDto request,
            ILibraryService libraryService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        if (!SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
        {
            return await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext);
        }

        LibraryResultDto<ProfileDto> result = await libraryService.SaveProfileAsync(
                accountId: accountId,
                libraryId: request.LibraryId,
                version: request.Version,
                values: new ProfileValuesDto(fullName: request.FullName, location: request.Location),
                cancellationToken: cancellationToken);
        return await LibraryAnswers.ToAnswerAsync(
                result: result,
                toResponse: LibraryResponses.ProfileOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
