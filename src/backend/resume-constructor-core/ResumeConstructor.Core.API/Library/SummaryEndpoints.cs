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
/// The endpoints that change the summaries of the signed-in account: one adds a summary, one edits it, one deletes it
/// and one puts all of them into another order. Whose summaries they are comes from the session alone. Every refusal is
/// the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class SummaryEndpoints
{
    /// <summary>
    /// The name of the operation that adds a summary in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addSummary";

    /// <summary>The name of the operation that edits a summary.</summary>
    internal const string EditOperationName = "editSummary";

    /// <summary>The name of the operation that deletes a summary.</summary>
    internal const string DeleteOperationName = "deleteSummary";

    /// <summary>The name of the operation that puts the summaries into another order.</summary>
    internal const string OrderOperationName = "orderSummaries";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibrarySummaries,
            ItemPattern = ApiRoutes.LibrarySummary,
            OrderPattern = ApiRoutes.LibrarySummariesOrder,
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
    /// Adds a summary at the end of the summaries and answers 200 with the stored one. The library id of the body is
    /// only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="summaryService">The use cases of the summaries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored summary or the problem answer.</returns>
    internal static Task<Results<Ok<SummaryResponseDto>, ProblemHttpResult>> AddAsync(
            AddSummaryRequestDto request,
            ISummaryService summaryService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => summaryService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(runs: request.Runs, label: request.Label),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.SummaryOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a summary other values and answers 200 with the stored one. The body holds every value, so a label that it
    /// leaves out is removed. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="summaryId">The id of the summary, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="summaryService">The use cases of the summaries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored summary or the problem answer.</returns>
    internal static Task<Results<Ok<SummaryResponseDto>, ProblemHttpResult>> EditAsync(
            Guid summaryId,
            EditSummaryRequestDto request,
            ISummaryService summaryService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => summaryService.EditAsync(
                        accountId: accountId,
                        summaryId: summaryId,
                        version: request.Version,
                        values: ValuesOf(runs: request.Runs, label: request.Label),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.SummaryOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a summary and answers 204.</summary>
    /// <param name="summaryId">The id of the summary, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="summaryService">The use cases of the summaries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid summaryId,
            int version,
            ISummaryService summaryService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => summaryService.DeleteAsync(
                        accountId: accountId,
                        summaryId: summaryId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the summaries into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="summaryService">The use cases of the summaries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            ISummaryService summaryService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => summaryService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static SummaryValuesDto ValuesOf(IReadOnlyList<TextRunRequestDto>? runs, string? label)
    {
        return new SummaryValuesDto(runs: LibraryResponses.RunsOf(runs: runs), label: label);
    }
}
