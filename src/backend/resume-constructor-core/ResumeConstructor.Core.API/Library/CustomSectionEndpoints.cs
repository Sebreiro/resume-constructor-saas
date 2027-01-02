using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoints that change the custom sections of the signed-in account, whose titles the user chooses: one adds a
/// custom section, one gives it another title, one deletes it with its items and one puts all of them into another
/// order. Whose custom sections they are comes from the session alone. Every refusal is the one of
/// <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class CustomSectionEndpoints
{
    /// <summary>
    /// The name of the operation that adds a custom section in the published contract. A client generator names the
    /// call after it.
    /// </summary>
    internal const string AddOperationName = "addCustomSection";

    /// <summary>The name of the operation that edits a custom section.</summary>
    internal const string EditOperationName = "editCustomSection";

    /// <summary>The name of the operation that deletes a custom section.</summary>
    internal const string DeleteOperationName = "deleteCustomSection";

    /// <summary>The name of the operation that puts the custom sections into another order.</summary>
    internal const string OrderOperationName = "orderCustomSections";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibraryCustomSections,
            ItemPattern = ApiRoutes.LibraryCustomSection,
            OrderPattern = ApiRoutes.LibraryCustomSectionsOrder,
            AddOperationName = AddOperationName,
            EditOperationName = EditOperationName,
            DeleteOperationName = DeleteOperationName,
            OrderOperationName = OrderOperationName,
            AddHandler = AddAsync,
            EditHandler = EditAsync,
            DeleteHandler = DeleteAsync,
            OrderHandler = OrderAsync,
        };
        routes.Map(app: app);
    }

    /// <summary>
    /// Adds a custom section at the end of the custom sections and answers 200 with the stored one, which has no item
    /// yet. The title of another section can be used again. The library id of the body is only compared with the
    /// library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="customSectionService">The use cases of the custom sections.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored custom section or the problem answer.</returns>
    internal static Task<Results<Ok<CustomSectionResponseDto>, ProblemHttpResult>> AddAsync(
            AddCustomSectionRequestDto request,
            ICustomSectionService customSectionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => customSectionService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        title: request.Title,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.CustomSectionOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a custom section another title and answers 200 with the stored one and its items, which stay as they are.
    /// The title it already has is a success that stores nothing.
    /// </summary>
    /// <param name="customSectionId">The id of the custom section, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="customSectionService">The use cases of the custom sections.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored custom section or the problem answer.</returns>
    internal static Task<Results<Ok<CustomSectionResponseDto>, ProblemHttpResult>> EditAsync(
            Guid customSectionId,
            EditCustomSectionRequestDto request,
            ICustomSectionService customSectionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => customSectionService.EditAsync(
                        accountId: accountId,
                        customSectionId: customSectionId,
                        version: request.Version,
                        title: request.Title,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.CustomSectionOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a custom section with its items and answers 204.</summary>
    /// <param name="customSectionId">The id of the custom section, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="customSectionService">The use cases of the custom sections.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid customSectionId,
            int version,
            ICustomSectionService customSectionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => customSectionService.DeleteAsync(
                        accountId: accountId,
                        customSectionId: customSectionId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the custom sections into another order and answers 204. The order they already have is a success that
    /// stores nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="customSectionService">The use cases of the custom sections.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            ICustomSectionService customSectionService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => customSectionService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
