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
/// The endpoint that answers the whole library of the signed-in account at once. There is no route that reads one
/// item. The route takes no id: it can only ever show the library of the session.
/// </summary>
internal static class GetLibraryEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "getLibrary";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.Library"/> with its operation name. It changes nothing, so it stands
    /// outside the limit of library changes.
    /// </summary>
    /// <param name="app">The group of the library routes.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.Library, handler: HandleAsync)
                .WithName(endpointName: OperationName);
    }

    /// <summary>
    /// Answers 200 with the library of the account of the session, also when nothing was saved in it yet. A session
    /// whose account is gone, or whose principal names no account, is ended and answers 401.
    /// </summary>
    /// <param name="libraryService">The use cases of a library as a whole.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the library or the problem answer.</returns>
    internal static async Task<Results<Ok<LibraryResponseDto>, ProblemHttpResult>> HandleAsync(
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

        LibraryResultDto<LibraryDto> result = await libraryService.ReadAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return await LibraryAnswers.ToAnswerAsync(
                result: result,
                toResponse: LibraryResponses.LibraryOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
