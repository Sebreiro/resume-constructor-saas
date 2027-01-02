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
/// The endpoints that change the education entries of the signed-in account: one adds an education entry, one edits it,
/// one deletes it and one puts all of them into another order. Whose education entries they are comes from the session
/// alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored
/// anything.
/// </summary>
internal static class EducationEndpoints
{
    /// <summary>
    /// The name of the operation that adds an education entry in the published contract. A client generator names the
    /// call after it.
    /// </summary>
    internal const string AddOperationName = "addEducation";

    /// <summary>The name of the operation that edits an education entry.</summary>
    internal const string EditOperationName = "editEducation";

    /// <summary>The name of the operation that deletes an education entry.</summary>
    internal const string DeleteOperationName = "deleteEducation";

    /// <summary>The name of the operation that puts the education entries into another order.</summary>
    internal const string OrderOperationName = "orderEducation";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibraryEducation,
            ItemPattern = ApiRoutes.LibraryEducationEntry,
            OrderPattern = ApiRoutes.LibraryEducationOrder,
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
    /// Adds an education entry at the end of the education entries and answers 200 with the stored one. The library id
    /// of the body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="educationService">The use cases of the education entries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored education entry or the problem answer.</returns>
    internal static Task<Results<Ok<EducationResponseDto>, ProblemHttpResult>> AddAsync(
            AddEducationRequestDto request,
            IEducationService educationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => educationService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(
                                qualification: request.Qualification,
                                institution: request.Institution,
                                location: request.Location,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.EducationOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives an education entry other values and answers 200 with the stored one. The body holds every value, so one
    /// that it leaves out is removed. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="educationId">The id of the education entry, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="educationService">The use cases of the education entries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored education entry or the problem answer.</returns>
    internal static Task<Results<Ok<EducationResponseDto>, ProblemHttpResult>> EditAsync(
            Guid educationId,
            EditEducationRequestDto request,
            IEducationService educationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => educationService.EditAsync(
                        accountId: accountId,
                        educationId: educationId,
                        version: request.Version,
                        values: ValuesOf(
                                qualification: request.Qualification,
                                institution: request.Institution,
                                location: request.Location,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.EducationOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes an education entry and answers 204.</summary>
    /// <param name="educationId">The id of the education entry, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="educationService">The use cases of the education entries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid educationId,
            int version,
            IEducationService educationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => educationService.DeleteAsync(
                        accountId: accountId,
                        educationId: educationId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the education entries into another order and answers 204. The order they already have is a success that
    /// stores nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="educationService">The use cases of the education entries.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            IEducationService educationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => educationService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static EducationValuesDto ValuesOf(
            string? qualification,
            string? institution,
            string? location,
            string? start,
            string? end,
            IReadOnlyList<TextRunRequestDto>? runs)
    {
        return new EducationValuesDto(
                qualification: qualification,
                institution: institution,
                location: location,
                start: start,
                end: end,
                runs: LibraryResponses.RunsOf(runs: runs));
    }
}
