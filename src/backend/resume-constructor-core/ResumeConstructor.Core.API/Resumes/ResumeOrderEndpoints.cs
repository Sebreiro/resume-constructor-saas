using System;
using System.Linq;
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
/// The endpoints that change what a resume shows and where: one ticks items or leaves them out, one puts the items of
/// one list in an order, and one puts the sections in an order. None of them asks for a version or raises one, and each
/// answers the whole resume as it is stored then. A list is handed to the use case as it came. Every refusal is the one
/// of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class ResumeOrderEndpoints
{
    /// <summary>
    /// The name of the operation that ticks items or leaves them out in the published contract. A client generator
    /// names the call after it.
    /// </summary>
    internal const string ShowItemsOperationName = "showResumeItems";

    /// <summary>The name of the operation that puts the items of one list in an order.</summary>
    internal const string OrderItemsOperationName = "orderResumeItems";

    /// <summary>The name of the operation that puts the sections in an order.</summary>
    internal const string OrderSectionsOperationName = "orderResumeSections";

    /// <summary>Maps the three routes.</summary>
    /// <param name="app">The group of the routes of the resumes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(pattern: ApiRoutes.ResumeItemsShown, handler: ShowItemsAsync)
                .WithName(endpointName: ShowItemsOperationName);
        app.MapPut(pattern: ApiRoutes.ResumeItemsOrder, handler: OrderItemsAsync)
                .WithName(endpointName: OrderItemsOperationName);
        app.MapPut(pattern: ApiRoutes.ResumeSectionsOrder, handler: OrderSectionsAsync)
                .WithName(endpointName: OrderSectionsOperationName);
    }

    /// <summary>Ticks items or leaves them out and answers 200 with the stored resume.</summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> ShowItemsAsync(
            Guid resumeId,
            ShowItemsRequestDto request,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.ShowItemsAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        isShown: request.IsShown,
                        itemIds: request.ItemIds,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Puts the items of one list in an order and answers 200 with the stored resume.</summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> OrderItemsAsync(
            Guid resumeId,
            OrderResumeItemsRequestDto request,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.OrderItemsAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        itemIds: request.ItemIds,
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Puts the sections in an order and answers 200 with the stored resume.</summary>
    /// <param name="resumeId">The id of the resume, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="resumeService">The use cases of the resumes.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored resume or the problem answer.</returns>
    internal static Task<Results<Ok<ResumeResponseDto>, ProblemHttpResult>> OrderSectionsAsync(
            Guid resumeId,
            OrderSectionsRequestDto request,
            IResumeService resumeService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => resumeService.OrderSectionsAsync(
                        accountId: accountId,
                        resumeId: resumeId,
                        places: [.. request.Sections.Select(selector: ResumeResponses.PlaceOf)],
                        cancellationToken: cancellationToken),
                toResponse: ResumeResponses.ResumeOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }
}
