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
/// The endpoints that change the skills of the signed-in account: one adds a skill to a skill group, one gives it
/// another name, one deletes it and one puts all skills of a skill group into another order. Whose skills they are
/// comes from the session alone. Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of
/// them has stored anything.
/// </summary>
internal static class SkillEndpoints
{
    /// <summary>
    /// The name of the operation that adds a skill in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addSkill";

    /// <summary>The name of the operation that edits a skill.</summary>
    internal const string EditOperationName = "editSkill";

    /// <summary>The name of the operation that deletes a skill.</summary>
    internal const string DeleteOperationName = "deleteSkill";

    /// <summary>The name of the operation that puts the skills of a skill group into another order.</summary>
    internal const string OrderOperationName = "orderSkills";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibrarySkillGroupSkills,
            ItemPattern = ApiRoutes.LibrarySkill,
            OrderPattern = ApiRoutes.LibrarySkillGroupSkillsOrder,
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
    /// Adds a skill at the end of the skills of a skill group and answers 200 with the stored skill. A skill that is
    /// already in the group can be added again and is another one.
    /// </summary>
    /// <param name="skillGroupId">The id of the skill group, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillService">The use cases of the skills.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored skill or the problem answer.</returns>
    internal static Task<Results<Ok<SkillResponseDto>, ProblemHttpResult>> AddAsync(
            Guid skillGroupId,
            AddSkillRequestDto request,
            ISkillService skillService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => skillService.AddAsync(
                        accountId: accountId,
                        skillGroupId: skillGroupId,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.SkillOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a skill another name and answers 200 with the stored skill, which stays in its skill group. The name it
    /// already has is a success that stores nothing.
    /// </summary>
    /// <param name="skillId">The id of the skill, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillService">The use cases of the skills.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored skill or the problem answer.</returns>
    internal static Task<Results<Ok<SkillResponseDto>, ProblemHttpResult>> EditAsync(
            Guid skillId,
            EditSkillRequestDto request,
            ISkillService skillService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => skillService.EditAsync(
                        accountId: accountId,
                        skillId: skillId,
                        version: request.Version,
                        name: request.Name,
                        cancellationToken: cancellationToken),
                toResponse: GroupedItemResponses.SkillOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Deletes a skill and answers 204. The last skill of a skill group can be deleted too: the group stays and is
    /// empty.
    /// </summary>
    /// <param name="skillId">The id of the skill, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="skillService">The use cases of the skills.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid skillId,
            int version,
            ISkillService skillService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => skillService.DeleteAsync(
                        accountId: accountId,
                        skillId: skillId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the skills of a skill group into another order and answers 204. The order they already have is a success
    /// that stores nothing.
    /// </summary>
    /// <param name="skillGroupId">The id of the skill group, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="skillService">The use cases of the skills.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            Guid skillGroupId,
            OrderRequestDto request,
            ISkillService skillService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => skillService.ReorderAsync(
                        accountId: accountId,
                        skillGroupId: skillGroupId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
