using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The four routes that change the items of one kind: one adds an item, one edits it, one deletes it and one puts the
/// items of a list into another order. Every kind declares its routes with it, so all of them are mapped alike. The
/// handlers stay in the class of the kind, because the published contract reads their types.
/// </summary>
internal sealed record KindRoutes
{
    /// <summary>Gets the address of the list, under which an item is added.</summary>
    internal required string ListPattern { get; init; }

    /// <summary>Gets the address of one item, under which it is edited and deleted.</summary>
    internal required string ItemPattern { get; init; }

    /// <summary>
    /// Gets the address of the order of the list. It is no address of an item, because <c>order</c> is no id.
    /// </summary>
    internal required string OrderPattern { get; init; }

    /// <summary>Gets the name of the operation that adds an item in the published contract.</summary>
    internal required string AddOperationName { get; init; }

    /// <summary>Gets the name of the operation that edits an item.</summary>
    internal required string EditOperationName { get; init; }

    /// <summary>Gets the name of the operation that deletes an item.</summary>
    internal required string DeleteOperationName { get; init; }

    /// <summary>Gets the name of the operation that puts the items into another order.</summary>
    internal required string OrderOperationName { get; init; }

    /// <summary>Gets the handler that adds an item.</summary>
    internal required Delegate AddHandler { get; init; }

    /// <summary>Gets the handler that edits an item.</summary>
    internal required Delegate EditHandler { get; init; }

    /// <summary>Gets the handler that deletes an item.</summary>
    internal required Delegate DeleteHandler { get; init; }

    /// <summary>Gets the handler that puts the items into another order.</summary>
    internal required Delegate OrderHandler { get; init; }

    /// <summary>
    /// Maps the four routes, each with its operation name and a ProblemDetails answer for 400, 404 and 409. The need of
    /// a session, the limit and the other declared answers come from the group that is given.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal void Map(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder kind = app.MapGroup(prefix: string.Empty);
        kind.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        kind.MapPost(pattern: ListPattern, handler: AddHandler).WithName(endpointName: AddOperationName);
        kind.MapPut(pattern: ItemPattern, handler: EditHandler).WithName(endpointName: EditOperationName);
        kind.MapDelete(pattern: ItemPattern, handler: DeleteHandler).WithName(endpointName: DeleteOperationName);
        kind.MapPut(pattern: OrderPattern, handler: OrderHandler).WithName(endpointName: OrderOperationName);
    }
}
