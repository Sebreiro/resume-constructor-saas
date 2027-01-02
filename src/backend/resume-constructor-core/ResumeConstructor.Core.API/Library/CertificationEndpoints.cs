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
/// The endpoints that change the certifications of the signed-in account: one adds a certification, one edits it, one
/// deletes it and one puts all of them into another order. Whose certifications they are comes from the session alone.
/// Every refusal is the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class CertificationEndpoints
{
    /// <summary>
    /// The name of the operation that adds a certification in the published contract. A client generator names the call
    /// after it.
    /// </summary>
    internal const string AddOperationName = "addCertification";

    /// <summary>The name of the operation that edits a certification.</summary>
    internal const string EditOperationName = "editCertification";

    /// <summary>The name of the operation that deletes a certification.</summary>
    internal const string DeleteOperationName = "deleteCertification";

    /// <summary>The name of the operation that puts the certifications into another order.</summary>
    internal const string OrderOperationName = "orderCertifications";

    /// <summary>Maps the four routes.</summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        var routes = new KindRoutes
        {
            ListPattern = ApiRoutes.LibraryCertifications,
            ItemPattern = ApiRoutes.LibraryCertification,
            OrderPattern = ApiRoutes.LibraryCertificationsOrder,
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
    /// Adds a certification at the end of the certifications and answers 200 with the stored one. The library id of the
    /// body is only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="certificationService">The use cases of the certifications.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored certification or the problem answer.</returns>
    internal static Task<Results<Ok<CertificationResponseDto>, ProblemHttpResult>> AddAsync(
            AddCertificationRequestDto request,
            ICertificationService certificationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => certificationService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(
                                name: request.Name,
                                issuer: request.Issuer,
                                issued: request.Issued,
                                expires: request.Expires,
                                link: request.Link),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.CertificationOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a certification other values and answers 200 with the stored one. The body holds every value, so one that
    /// it leaves out is removed. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="certificationId">The id of the certification, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="certificationService">The use cases of the certifications.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored certification or the problem answer.</returns>
    internal static Task<Results<Ok<CertificationResponseDto>, ProblemHttpResult>> EditAsync(
            Guid certificationId,
            EditCertificationRequestDto request,
            ICertificationService certificationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => certificationService.EditAsync(
                        accountId: accountId,
                        certificationId: certificationId,
                        version: request.Version,
                        values: ValuesOf(
                                name: request.Name,
                                issuer: request.Issuer,
                                issued: request.Issued,
                                expires: request.Expires,
                                link: request.Link),
                        cancellationToken: cancellationToken),
                toResponse: FlatItemResponses.CertificationOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a certification and answers 204.</summary>
    /// <param name="certificationId">The id of the certification, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="certificationService">The use cases of the certifications.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid certificationId,
            int version,
            ICertificationService certificationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => certificationService.DeleteAsync(
                        accountId: accountId,
                        certificationId: certificationId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the certifications into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="certificationService">The use cases of the certifications.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            ICertificationService certificationService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => certificationService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static CertificationValuesDto ValuesOf(
            string? name,
            string? issuer,
            string? issued,
            string? expires,
            string? link)
    {
        return new CertificationValuesDto(name: name, issuer: issuer, issued: issued, expires: expires, link: link);
    }
}
