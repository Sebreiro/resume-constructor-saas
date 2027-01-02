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

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoints that change the skill groups of the signed-in account: one adds a skill group, one gives it another
/// name, one deletes it with its skills and one puts all of them into another order. Whose skill groups they are comes
/// from the session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them
/// has stored anything.
/// </summary>
internal static class SkillGroupEndpoints
{
    /// <summary>
    /// The name of the operation that adds a skill group in the published contract. A client generator names the call
    /// after it.
    /// </summary>
    internal const string AddOperationName = "addSkillGroup";

    /// <summary>The name of the operation that edits a skill group.</summary>
    internal const string EditOperationName = "editSkillGroup";

    /// <summary>The name of the operation that deletes a skill group.</summary>
    internal const string DeleteOperationName = "deleteSkillGroup";

    /// <summary>The name of the operation that puts the skill groups into another order.</summary>
    internal const string OrderOperationName = "orderSkillGroups";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibrarySkillGroups,
            ItemPattern = ApiRoutes.LibrarySkillGroup,
            OrderPattern = ApiRoutes.LibrarySkillGroupsOrder,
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
    /// Adds a skill group at the end of the skill groups and answers 200 with the stored one, which has no skill yet.
    /// The library id of the body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillGroupService">The use cases of the skill groups.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored skill group or the problem answer.</returns>
    internal static Task<Results<Ok<SkillGroupResponseDto>, ProblemHttpResult>> AddAsync(
            AddSkillGroupRequestDto request,
            ISkillGroupService skillGroupService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => skillGroupService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.SkillGroupOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a skill group another name and answers 200 with the stored one and its skills, which stay as they are. The
    /// name it already has is a success that stores nothing.
    /// </summary>
    /// <param name="skillGroupId">The id of the skill group, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillGroupService">The use cases of the skill groups.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored skill group or the problem answer.</returns>
    internal static Task<Results<Ok<SkillGroupResponseDto>, ProblemHttpResult>> EditAsync(
            Guid skillGroupId,
            EditSkillGroupRequestDto request,
            ISkillGroupService skillGroupService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => skillGroupService.EditAsync(
                        accountId: accountId,
                        skillGroupId: skillGroupId,
                        version: request.Version,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.SkillGroupOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a skill group with its skills and answers 204.</summary>
    /// <param name="skillGroupId">The id of the skill group, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="skillGroupService">The use cases of the skill groups.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid skillGroupId,
            int version,
            ISkillGroupService skillGroupService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => skillGroupService.DeleteAsync(
                        accountId: accountId,
                        skillGroupId: skillGroupId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the skill groups into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillGroupService">The use cases of the skill groups.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            ISkillGroupService skillGroupService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => skillGroupService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
