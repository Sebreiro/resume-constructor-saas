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
/// The endpoints that change the projects of the signed-in account: one adds a project, one edits it, one deletes it
/// and one puts all of them into another order. Whose projects they are comes from the session alone. Every refusal is
/// the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class ProjectEndpoints
{
    /// <summary>
    /// The name of the operation that adds a project in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addProject";

    /// <summary>The name of the operation that edits a project.</summary>
    internal const string EditOperationName = "editProject";

    /// <summary>The name of the operation that deletes a project.</summary>
    internal const string DeleteOperationName = "deleteProject";

    /// <summary>The name of the operation that puts the projects into another order.</summary>
    internal const string OrderOperationName = "orderProjects";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibraryProjects,
            ItemPattern = ApiRoutes.LibraryProject,
            OrderPattern = ApiRoutes.LibraryProjectsOrder,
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
    /// Adds a project at the end of the projects and answers 200 with the stored one. The library id of the body is
    /// only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="projectService">The use cases of the projects.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored project or the problem answer.</returns>
    internal static Task<Results<Ok<ProjectResponseDto>, ProblemHttpResult>> AddAsync(
            AddProjectRequestDto request,
            IProjectService projectService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => projectService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(
                                name: request.Name,
                                link: request.Link,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.ProjectOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a project other values and answers 200 with the stored one. The body holds every value, so one that it
    /// leaves out is removed. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="projectId">The id of the project, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="projectService">The use cases of the projects.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored project or the problem answer.</returns>
    internal static Task<Results<Ok<ProjectResponseDto>, ProblemHttpResult>> EditAsync(
            Guid projectId,
            EditProjectRequestDto request,
            IProjectService projectService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => projectService.EditAsync(
                        accountId: accountId,
                        projectId: projectId,
                        version: request.Version,
                        values: ValuesOf(
                                name: request.Name,
                                link: request.Link,
                                start: request.Start,
                                end: request.End,
                                runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.ProjectOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a project and answers 204.</summary>
    /// <param name="projectId">The id of the project, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="projectService">The use cases of the projects.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid projectId,
            int version,
            IProjectService projectService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => projectService.DeleteAsync(
                        accountId: accountId,
                        projectId: projectId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the projects into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="projectService">The use cases of the projects.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            IProjectService projectService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => projectService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static ProjectValuesDto ValuesOf(
            string? name,
            string? link,
            string? start,
            string? end,
            IReadOnlyList<TextRunRequestDto>? runs)
    {
        return new ProjectValuesDto(
                name: name,
                link: link,
                start: start,
                end: end,
                runs: LibraryResponses.RunsOf(runs: runs));
    }
}
