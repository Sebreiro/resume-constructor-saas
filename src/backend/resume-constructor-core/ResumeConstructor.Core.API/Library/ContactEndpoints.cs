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
using ContactType = ResumeConstructor.Core.API.Abstractions.Library.ContactType;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The endpoints that change the contacts of the signed-in account: one adds a contact, one edits it, one deletes it
/// and one puts all of them into another order. Whose contacts they are comes from the session alone. Every refusal is
/// the one of <see cref="LibraryAnswers"/> for its outcome, and none of them has stored anything.
/// </summary>
internal static class ContactEndpoints
{
    /// <summary>
    /// The name of the operation that adds a contact in the published contract. A client generator names the call after
    /// it.
    /// </summary>
    internal const string AddOperationName = "addContact";

    /// <summary>The name of the operation that edits a contact.</summary>
    internal const string EditOperationName = "editContact";

    /// <summary>The name of the operation that deletes a contact.</summary>
    internal const string DeleteOperationName = "deleteContact";

    /// <summary>The name of the operation that puts the contacts into another order.</summary>
    internal const string OrderOperationName = "orderContacts";

    /// <summary>
    /// Maps the four routes, each with its operation name and a ProblemDetails answer for 400, 404 and 409. The address
    /// of the order is no address of a contact, because <c>order</c> is no id.
    /// </summary>
    /// <param name="app">The group of the library routes that change something.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder contacts = app.MapGroup(prefix: string.Empty);
        contacts.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        contacts.MapPost(pattern: ApiRoutes.LibraryContacts, handler: AddAsync)
                .WithName(endpointName: AddOperationName);
        contacts.MapPut(pattern: ApiRoutes.LibraryContact, handler: EditAsync)
                .WithName(endpointName: EditOperationName);
        contacts.MapDelete(pattern: ApiRoutes.LibraryContact, handler: DeleteAsync)
                .WithName(endpointName: DeleteOperationName);
        contacts.MapPut(pattern: ApiRoutes.LibraryContactsOrder, handler: OrderAsync)
                .WithName(endpointName: OrderOperationName);
    }

    /// <summary>
    /// Adds a contact at the end of the contacts and answers 200 with the stored one. The library id of the body is
    /// only compared with the library of the session.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="contactService">The use cases of the contacts.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored contact or the problem answer.</returns>
    internal static Task<Results<Ok<ContactResponseDto>, ProblemHttpResult>> AddAsync(
            AddContactRequestDto request,
            IContactService contactService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => contactService.AddAsync(
                        accountId: accountId,
                        libraryId: request.LibraryId,
                        values: ValuesOf(type: request.Type, value: request.Value, label: request.Label),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.ContactOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Gives a contact other values and answers 200 with the stored one. The values it already has are a success that
    /// stores nothing.
    /// </summary>
    /// <param name="contactId">The id of the contact, from the address.</param>
    /// <param name="request">The body of the request.</param>
    /// <param name="contactService">The use cases of the contacts.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the stored contact or the problem answer.</returns>
    internal static Task<Results<Ok<ContactResponseDto>, ProblemHttpResult>> EditAsync(
            Guid contactId,
            EditContactRequestDto request,
            IContactService contactService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithItemAsync(
                useCase: accountId => contactService.EditAsync(
                        accountId: accountId,
                        contactId: contactId,
                        version: request.Version,
                        values: ValuesOf(type: request.Type, value: request.Value, label: request.Label),
                        cancellationToken: cancellationToken),
                toResponse: LibraryResponses.ContactOf,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>Deletes a contact and answers 204.</summary>
    /// <param name="contactId">The id of the contact, from the address.</param>
    /// <param name="version">The version the user saw, from the query of the address, which is required.</param>
    /// <param name="contactService">The use cases of the contacts.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            Guid contactId,
            int version,
            IContactService contactService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => contactService.DeleteAsync(
                        accountId: accountId,
                        contactId: contactId,
                        version: version,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Puts the contacts into another order and answers 204. The order they already have is a success that stores
    /// nothing.
    /// </summary>
    /// <param name="request">The body of the request.</param>
    /// <param name="contactService">The use cases of the contacts.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose principal names the account.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer 204 or the problem answer.</returns>
    internal static Task<Results<NoContent, ProblemHttpResult>> OrderAsync(
            OrderRequestDto request,
            IContactService contactService,
            IAuthenticationService authenticationService,
            HttpContext httpContext,
            CancellationToken cancellationToken)
    {
        return LibraryAnswers.AnswerWithoutItemAsync(
                useCase: accountId => contactService.ReorderAsync(
                        accountId: accountId,
                        ids: request.Ids,
                        cancellationToken: cancellationToken),
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    private static ContactValuesDto ValuesOf(ContactType type, string? value, string? label)
    {
        return new ContactValuesDto(type: LibraryResponses.StoredTypeOf(type: type), value: value, label: label);
    }
}
