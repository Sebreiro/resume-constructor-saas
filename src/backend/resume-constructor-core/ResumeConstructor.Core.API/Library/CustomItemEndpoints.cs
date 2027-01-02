using System;
using System.Collections.Generic;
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
/// The endpoints that change the custom items of the signed-in account: one adds a custom item to a custom section, one
/// edits it, one deletes it and one puts all custom items of a custom section into another order. Whose custom items
/// they are comes from the session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and
/// none of them has stored anything.
/// </summary>
internal static class CustomItemEndpoints
{
    /// <summary>
    /// The name of the operation that adds a custom item in the published contract. A client generator names the call
    /// after it.
    /// </summary>
    internal const string AddOperationName = "addCustomItem";

    /// <summary>The name of the operation that edits a custom item.</summary>
    internal const string EditOperationName = "editCustomItem";

    /// <summary>The name of the operation that deletes a custom item.</summary>
    internal const string DeleteOperationName = "deleteCustomItem";

    /// <summary>The name of the operation that puts the custom items of a custom section into another order.</summary>
    internal const string OrderOperationName = "orderCustomItems";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibraryCustomSectionItems,
            ItemPattern = ApiRoutes.LibraryCustomItem,
            OrderPattern = ApiRoutes.LibraryCustomSectionItemsOrder,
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
    /// Adds a custom item at the end of the custom items of a custom section and answers 200 with the stored one. The
    /// title of another item can be used again.
    /// </summary>
    /// <param name="customSectionId">The id of the custom section, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="customItemService">The use cases of the custom items.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored custom item or the problem answer.</returns>
    internal static Task<Results<Ok<CustomItemResponseDto>, ProblemHttpResult>> AddAsync(
            Guid customSectionId,
            AddCustomItemRequestDto request,
            ICustomItemService customItemService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => customItemService.AddAsync(
                        accountId: accountId,
                        customSectionId: customSectionId,
                        values: ValuesOf(
                                title: request.Title,
                                subtitle: request.Subtitle,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.CustomItemOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a custom item other values and answers 200 with the stored one, which stays in its custom section. The
    /// body holds every value. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="customItemId">The id of the custom item, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="customItemService">The use cases of the custom items.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored custom item or the problem answer.</returns>
    internal static Task<Results<Ok<CustomItemResponseDto>, ProblemHttpResult>> EditAsync(
            Guid customItemId,
            EditCustomItemRequestDto request,
            ICustomItemService customItemService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => customItemService.EditAsync(
                        accountId: accountId,
                        customItemId: customItemId,
                        version: request.Version,
                        values: ValuesOf(
                                title: request.Title,
                                subtitle: request.Subtitle,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.CustomItemOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Deletes a custom item and answers 204. The last one of a custom section can be deleted too: the section stays
    /// and is empty.
    /// </summary>
    /// <param name="customItemId">The id of the custom item, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="customItemService">The use cases of the custom items.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid customItemId,
            int version,
            ICustomItemService customItemService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => customItemService.DeleteAsync(
                        accountId: accountId,
                        customItemId: customItemId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the custom items of a custom section into another order and answers 204. The order they already have is a
    /// success that stores nothing.
    /// </summary>
    /// <param name="customSectionId">The id of the custom section, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="customItemService">The use cases of the custom items.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            Guid customSectionId,
            OrderRequestDto request,
            ICustomItemService customItemService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => customItemService.ReorderAsync(
                        accountId: accountId,
                        customSectionId: customSectionId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static CustomItemValuesDto ValuesOf(
            string? title,
            string? subtitle,
            string? start,
            string? end,
            IReadOnlyList<TextRunRequestDto>? runs)
    {
        return new CustomItemValuesDto(
                title: title,
                subtitle: subtitle,
                start: start,
                end: end,
                runs: LibraryResponses.RunsOf(runs: runs));
    }
}
