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
/// The endpoints that change the roles of the signed-in account: one adds a role to a job, one edits the role itself,
/// one deletes it with its bullets and one puts all roles of a job into another order. Whose roles they are comes from
/// the session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has
/// stored anything.
/// </summary>
internal static class RoleEndpoints
{
    /// <summary>
    /// The name of the operation that adds a role in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addRole";

    /// <summary>The name of the operation that edits a role.</summary>
    internal const string EditOperationName = "editRole";

    /// <summary>The name of the operation that deletes a role.</summary>
    internal const string DeleteOperationName = "deleteRole";

    /// <summary>The name of the operation that puts the roles of a job into another order.</summary>
    internal const string OrderOperationName = "orderRoles";

    /// <summary>
    /// Maps the four routes, each with its operation name and a ProblemDetails answer for 400, 404 and 409.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder roles = app.MapGroup(prefix: string.Empty);
        roles.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        roles.MapPost(pattern: ApiRoutes.LibraryJobRoles, handler: AddAsync)
                .WithName(endpointName: AddOperationName);
        roles.MapPut(pattern: ApiRoutes.LibraryRole, handler: EditAsync)
                .WithName(endpointName: EditOperationName);
        roles.MapDelete(pattern: ApiRoutes.LibraryRole, handler: DeleteAsync)
                .WithName(endpointName: DeleteOperationName);
        roles.MapPut(pattern: ApiRoutes.LibraryJobRolesOrder, handler: OrderAsync)
                .WithName(endpointName: OrderOperationName);
    }

    /// <summary>
    /// Adds a role at the end of the roles of a job and answers 200 with the stored role, which has no bullet yet.
    /// </summary>
    /// <param name="jobId">The id of the job, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="roleService">The use cases of the roles.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored role or the problem answer.</returns>
    internal static Task<Results<Ok<RoleResponseDto>, ProblemHttpResult>> AddAsync(
            Guid jobId,
            RoleRequestDto request,
            IRoleService roleService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => roleService.AddAsync(
                        accountId: accountId,
                        jobId: jobId,
                        values: LibraryResponses.RoleValuesOf(role: request),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.RoleOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a role other values and answers 200 with the stored role and its bullets. The body holds every value, so
    /// an end that it leaves out is removed. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="roleId">The id of the role, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="roleService">The use cases of the roles.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored role or the problem answer.</returns>
    internal static Task<Results<Ok<RoleResponseDto>, ProblemHttpResult>> EditAsync(
            Guid roleId,
            EditRoleRequestDto request,
            IRoleService roleService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => roleService.EditAsync(
                        accountId: accountId,
                        roleId: roleId,
                        version: request.Version,
                        values: new RoleValuesDto(
                                title: request.Title,
                                start: request.Start,
                                end: request.End,
                                location: request.Location),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.RoleOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Deletes a role with its bullets and answers 204. The only role of a job is refused, because a job has at least
    /// one.
    /// </summary>
    /// <param name="roleId">The id of the role, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="roleService">The use cases of the roles.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid roleId,
            int version,
            IRoleService roleService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => roleService.DeleteAsync(
                        accountId: accountId,
                        roleId: roleId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the roles of a job into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="jobId">The id of the job, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="roleService">The use cases of the roles.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            Guid jobId,
            OrderRequestDto request,
            IRoleService roleService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => roleService.ReorderAsync(
                        accountId: accountId,
                        jobId: jobId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
