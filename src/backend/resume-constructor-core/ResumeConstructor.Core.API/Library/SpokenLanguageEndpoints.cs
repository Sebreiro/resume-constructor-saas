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
using LanguageLevel = ResumeConstructor.Core.API.Abstractions.Library.LanguageLevel;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoints that change the spoken languages of the signed-in account: one adds a spoken language, one edits it,
/// one deletes it and one puts all of them into another order. Whose spoken languages they are comes from the session
/// alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored
/// anything.
/// </summary>
internal static class SpokenLanguageEndpoints
{
    /// <summary>
    /// The name of the operation that adds a spoken language in the published contract. A client generator names the
    /// call after it.
    /// </summary>
    internal const string AddOperationName = "addSpokenLanguage";

    /// <summary>The name of the operation that edits a spoken language.</summary>
    internal const string EditOperationName = "editSpokenLanguage";

    /// <summary>The name of the operation that deletes a spoken language.</summary>
    internal const string DeleteOperationName = "deleteSpokenLanguage";

    /// <summary>The name of the operation that puts the spoken languages into another order.</summary>
    internal const string OrderOperationName = "orderSpokenLanguages";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibrarySpokenLanguages,
            ItemPattern = ApiRoutes.LibrarySpokenLanguage,
            OrderPattern = ApiRoutes.LibrarySpokenLanguagesOrder,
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
    /// Adds a spoken language at the end of the spoken languages and answers 200 with the stored one. The library id of
    /// the body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="spokenLanguageService">The use cases of the spoken languages.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored spoken language or the problem answer.</returns>
    internal static Task<Results<Ok<SpokenLanguageResponseDto>, ProblemHttpResult>> AddAsync(
            AddSpokenLanguageRequestDto request,
            ISpokenLanguageService spokenLanguageService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => spokenLanguageService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(name: request.Name, level: request.Level),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.SpokenLanguageOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a spoken language other values and answers 200 with the stored one. The body holds every value. The values
    /// it already has are a success that stores nothing.
    /// </summary>
    /// <param name="spokenLanguageId">The id of the spoken language, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="spokenLanguageService">The use cases of the spoken languages.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored spoken language or the problem answer.</returns>
    internal static Task<Results<Ok<SpokenLanguageResponseDto>, ProblemHttpResult>> EditAsync(
            Guid spokenLanguageId,
            EditSpokenLanguageRequestDto request,
            ISpokenLanguageService spokenLanguageService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => spokenLanguageService.EditAsync(
                        accountId: accountId,
                        spokenLanguageId: spokenLanguageId,
                        version: request.Version,
                        values: ValuesOf(name: request.Name, level: request.Level),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.SpokenLanguageOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a spoken language and answers 204.</summary>
    /// <param name="spokenLanguageId">The id of the spoken language, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="spokenLanguageService">The use cases of the spoken languages.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid spokenLanguageId,
            int version,
            ISpokenLanguageService spokenLanguageService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => spokenLanguageService.DeleteAsync(
                        accountId: accountId,
                        spokenLanguageId: spokenLanguageId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the spoken languages into another order and answers 204. The order they already have is a success that
    /// stores nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="spokenLanguageService">The use cases of the spoken languages.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            ISpokenLanguageService spokenLanguageService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => spokenLanguageService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static SpokenLanguageValuesDto ValuesOf(string? name, LanguageLevel? level)
    {
        return new SpokenLanguageValuesDto(name: name, level: LanguageLevelNames.UseCaseLevelOf(level: level));
    }
}
