using System;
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
using ResumeConstructor.Core.Application.Abstractions.Resumes;

namespace ResumeConstructor.Core.API.Resumes;

/// <summary>
/// The endpoints of one resume of the signed-in account as a whole: one answers it, one gives it another name and one
/// deletes it. A resume that never existed, a deleted one and one of another account get the same answer 404. Every
/// refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class ResumeEndpoints
{
    /// <summary>
    /// The name of the operation that answers one resume in the published contract. A client generator names the call
    /// after it.
    /// </summary>
    internal const string GetOperationName = "getResume";

    /// <summary>The name of the operation that gives a resume another name.</summary>
    internal const string RenameOperationName = "renameResume";

    /// <summary>The name of the operation that deletes a resume.</summary>
    internal const string DeleteOperationName = "deleteResume";

    /// <summary>Maps the route that answers one resume. It changes nothing, so it has no limit.</summary>
    /// <param name="app">The group of the routes of the resumes.</param>
    internal static void MapRead(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.Resume, handler: GetAsync)
                .WithName(endpointName: GetOperationName)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound);
    }

    /// <summary>Maps the routes that rename and delete a resume.</summary>
    /// <param name="app">The group of the routes of the resumes that change something.</param>
    internal static void MapChanges(IEndpointRouteBuilder app)
    {
        app.MapPut(pattern: ApiRoutes.Resume, handler: RenameAsync).WithName(endpointName: RenameOperationName);
        app.MapDelete(pattern: ApiRoutes.Resume, handler: DeleteAsync).WithName(endpointName: DeleteOperationName);
    }

    /// <summary>Answers 200 with a resume as it is stored.</summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> GetAsync(
            Guid resumeId,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.ReadAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a resume another name and answers 200 with the stored resume. The name it already has answers the same
    /// version, and nothing is stored.
    /// </summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> RenameAsync(
            Guid resumeId,
            RenameResumeRequestDto request,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.RenameAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        version: request.Version,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a resume and answers 204. The library stays as it is.</summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid resumeId,
            int version,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => resumeService.DeleteAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
