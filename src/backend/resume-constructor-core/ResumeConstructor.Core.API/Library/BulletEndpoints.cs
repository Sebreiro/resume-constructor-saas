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
/// The endpoints that change the bullets of the signed-in account: one adds a bullet to a role, one gives it another
/// text, one deletes it and one puts all bullets of a role into another order. Whose bullets they are comes from the
/// session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored
/// anything.
/// </summary>
internal static class BulletEndpoints
{
    /// <summary>
    /// The name of the operation that adds a bullet in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addBullet";

    /// <summary>The name of the operation that edits a bullet.</summary>
    internal const string EditOperationName = "editBullet";

    /// <summary>The name of the operation that deletes a bullet.</summary>
    internal const string DeleteOperationName = "deleteBullet";

    /// <summary>The name of the operation that puts the bullets of a role into another order.</summary>
    internal const string OrderOperationName = "orderBullets";

    /// <summary>
    /// Maps the four routes, each with its operation name and a ProblemDetails answer for 400, 404 and 409.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder bullets = app.MapGroup(prefix: string.Empty);
        bullets.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        bullets.MapPost(pattern: ApiRoutes.LibraryRoleBullets, handler: AddAsync)
                .WithName(endpointName: AddOperationName);
        bullets.MapPut(pattern: ApiRoutes.LibraryBullet, handler: EditAsync)
                .WithName(endpointName: EditOperationName);
        bullets.MapDelete(pattern: ApiRoutes.LibraryBullet, handler: DeleteAsync)
                .WithName(endpointName: DeleteOperationName);
        bullets.MapPut(pattern: ApiRoutes.LibraryRoleBulletsOrder, handler: OrderAsync)
                .WithName(endpointName: OrderOperationName);
    }

    /// <summary>
    /// Adds a bullet at the end of the bullets of a role and answers 200 with the stored bullet. Its text is the stored
    /// form of what was sent: joined runs, single blanks and one paragraph.
    /// </summary>
    /// <param name="roleId">The id of the role, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="bulletService">The use cases of the bullets.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored bullet or the problem answer.</returns>
    internal static Task<Results<Ok<BulletResponseDto>, ProblemHttpResult>> AddAsync(
            Guid roleId,
            AddBulletRequestDto request,
            IBulletService bulletService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => bulletService.AddAsync(
                        accountId: accountId,
                        roleId: roleId,
                        runs: LibraryResponses.RunsOf(runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.BulletOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a bullet another text and answers 200 with the stored bullet. A text that looks the same as the stored one
    /// is a success that stores nothing.
    /// </summary>
    /// <param name="bulletId">The id of the bullet, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="bulletService">The use cases of the bullets.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored bullet or the problem answer.</returns>
    internal static Task<Results<Ok<BulletResponseDto>, ProblemHttpResult>> EditAsync(
            Guid bulletId,
            EditBulletRequestDto request,
            IBulletService bulletService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => bulletService.EditAsync(
                        accountId: accountId,
                        bulletId: bulletId,
                        version: request.Version,
                        runs: LibraryResponses.RunsOf(runs: request.Runs),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.BulletOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a bullet and answers 204.</summary>
    /// <param name="bulletId">The id of the bullet, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="bulletService">The use cases of the bullets.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid bulletId,
            int version,
            IBulletService bulletService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => bulletService.DeleteAsync(
                        accountId: accountId,
                        bulletId: bulletId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the bullets of a role into another order and answers 204. The order they already have is a success that
    /// stores nothing.
    /// </summary>
    /// <param name="roleId">The id of the role, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="bulletService">The use cases of the bullets.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            Guid roleId,
            OrderRequestDto request,
            IBulletService bulletService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => bulletService.ReorderAsync(
                        accountId: accountId,
                        roleId: roleId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
