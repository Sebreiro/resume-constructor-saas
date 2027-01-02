using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Resumes;
using ResumeConstructor.Core.API.Library;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.Application.Abstractions.Resumes;

namespace ResumeConstructor.Core.API.Resumes;

/// <summary>
/// Maps the routes of the resumes, which sit under <c>/api/resumes</c>, and holds the two that name no resume: one
/// lists the resumes of the signed-in account and one makes a new one. Whose resumes they are comes from the session
/// alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored
/// anything.
/// </summary>
internal static class ResumesEndpoints
{
    /// <summary>
    /// The tag of every operation of the resumes in the published contract. A client generator names its files after
    /// it, so these routes share one tag.
    /// </summary>
    internal const string Tag = "resumes";

    /// <summary>
    /// The name of the operation that lists the resumes in the published contract. A client generator names the call
    /// after it.
    /// </summary>
    internal const string ListOperationName = "listResumes";

    /// <summary>The name of the operation that makes a resume.</summary>
    internal const string CreateOperationName = "createResume";

    /// <summary>
    /// Maps the routes of the resumes in one group, which gives each of them the tag, the need of a session, the
    /// header that keeps an answer out of every cache, and a ProblemDetails answer for 401 and 500. The routes that
    /// change something stand in a group of their own inside it, which has the limit of content changes.
    /// </summary>
    /// <param name="app">The route builder to map the routes on.</param>
    /// <returns>The same route builder, so that calls can be chained.</returns>
    internal static IEndpointRouteBuilder MapResumes(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder resumes = app.MapGroup(prefix: string.Empty);
        resumes.WithTags(Tag)
                .RequireAuthorization()
                .AddEndpointFilter<NoStoreAnswers>()
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
        resumes.MapGet(pattern: ApiRoutes.Resumes, handler: ListAsync).WithName(endpointName: ListOperationName);
        ResumeEndpoints.MapRead(app: resumes);
        MapChanges(resumes: resumes);
        return app;
    }

    /// <summary>Answers 200 with the resumes of the account, the newest first. There may be none.</summary>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the list or the problem answer.</returns>
    internal static Task<Results<Ok<ResumesResponseDto>, ProblemHttpResult>> ListAsync(
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.ListAsync(
                        accountId: accountId,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ListOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Makes a resume and answers 200 with the stored one, which says nothing about any item yet. The library id of
    /// the body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> CreateAsync(
            CreateResumeRequestDto request,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.CreateAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Maps every route that changes a resume. The group has the limit, which counts these changes together with the
    /// ones of the library, and declares the refusals that each of the routes can give.
    /// </summary>
    private static void MapChanges(RouteGroupBuilder resumes)
    {
        RouteGroupBuilder changes = resumes.MapGroup(prefix: string.Empty);
        changes.AddEndpointFilter<ContentChangeLimit>()
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict)
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests);
        changes.MapPost(pattern: ApiRoutes.Resumes, handler: CreateAsync).WithName(endpointName: CreateOperationName);
        ResumeEndpoints.MapChanges(app: changes);
        ResumeOrderEndpoints.Map(app: changes);
    }
}
