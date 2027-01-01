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
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoints that change the jobs of the signed-in account: one adds a job with its first role, one edits the job
/// itself, one deletes it with everything under it and one puts all jobs into another order. Whose jobs they are comes
/// from the session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them
/// has stored anything.
/// </summary>
internal static class JobEndpoints
{
    /// <summary>
    /// The name of the operation that adds a job in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string AddOperationName = "addJob";

    /// <summary>The name of the operation that edits a job.</summary>
    internal const string EditOperationName = "editJob";

    /// <summary>The name of the operation that deletes a job.</summary>
    internal const string DeleteOperationName = "deleteJob";

    /// <summary>The name of the operation that puts the jobs into another order.</summary>
    internal const string OrderOperationName = "orderJobs";

    /// <summary>
    /// Maps the four routes, each with its operation name and a ProblemDetails answer for 400, 404 and 409. The address
    /// of the order is no address of a job, because <c>order</c> is no id.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder jobs = app.MapGroup(prefix: string.Empty);
        jobs.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        jobs.MapPost(pattern: ApiRoutes.LibraryJobs, handler: AddAsync)
                .WithName(endpointName: AddOperationName);
        jobs.MapPut(pattern: ApiRoutes.LibraryJob, handler: EditAsync)
                .WithName(endpointName: EditOperationName);
        jobs.MapDelete(pattern: ApiRoutes.LibraryJob, handler: DeleteAsync)
                .WithName(endpointName: DeleteOperationName);
        jobs.MapPut(pattern: ApiRoutes.LibraryJobsOrder, handler: OrderAsync)
                .WithName(endpointName: OrderOperationName);
    }

    /// <summary>
    /// Adds a job with its first role at the end of the jobs, in one save, and answers 200 with the stored job and its
    /// role. The library id of the body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="jobService">The use cases of the jobs.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored job or the problem answer.</returns>
    internal static Task<Results<Ok<JobResponseDto>, ProblemHttpResult>> AddAsync(
            AddJobRequestDto request,
            IJobService jobService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => jobService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        job: new JobValuesDto(company: request.Company, description: request.Description),
                        role: LibraryResponses.RoleValuesOf(role: request.Role),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.JobOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a job another company or description and answers 200 with the stored job and everything under it. The
    /// values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="jobId">The id of the job, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="jobService">The use cases of the jobs.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored job or the problem answer.</returns>
    internal static Task<Results<Ok<JobResponseDto>, ProblemHttpResult>> EditAsync(
            Guid jobId,
            EditJobRequestDto request,
            IJobService jobService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => jobService.EditAsync(
                        accountId: accountId,
                        jobId: jobId,
                        version: request.Version,
                        values: new JobValuesDto(company: request.Company, description: request.Description),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.JobOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a job with its roles and their bullets and answers 204.</summary>
    /// <param name="jobId">The id of the job, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="jobService">The use cases of the jobs.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid jobId,
            int version,
            IJobService jobService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => jobService.DeleteAsync(
                        accountId: accountId,
                        jobId: jobId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the jobs into another order and answers 204. The order they already have is a success that stores nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="jobService">The use cases of the jobs.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            IJobService jobService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => jobService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
