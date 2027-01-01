using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The one mapping from the outcome of a library use case to the answer of its route, so every library route refuses
/// alike. An item that does not exist, one that is deleted and one of another account have one outcome and so one
/// answer, which tells nobody that an id exists.
/// </summary>
internal static class LibraryAnswers
{
    /// <summary>
    /// Makes the answer of a use case that gives an item back: 200 with the item when it is done, and the refusal of
    /// its outcome otherwise.
    /// </summary>
    /// <typeparam name="TItem">What the use case gives back.</typeparam>
    /// <typeparam name="TResponse">The body of the answer 200.</typeparam>
    /// <param name="result">How the use case ended.</param>
    /// <param name="toResponse">The mapping from the item to the body of the answer.</param>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose session ends when its account is gone.</param>
    /// <returns>A task whose result is the answer 200 or the problem answer.</returns>
    internal static async Task<Results<Ok<TResponse>, ProblemHttpResult>> ToAnswerAsync<TItem, TResponse>(
            LibraryResultDto<TItem> result,
            Func<TItem, TResponse> toResponse,
            IAuthenticationService authenticationService,
            HttpContext httpContext)
            where TItem : class
            where TResponse : class
    {
        if (result is { Outcome: LibraryOutcome.Done, Item: TItem item })
        {
            return TypedResults.Ok(value: toResponse(item));
        }

        return await RefuseAsync(
                result: result,
                authenticationService: authenticationService,
                httpContext: httpContext);
    }

    /// <summary>
    /// Makes the answer of a refusal. Only an account that is gone ends the session. An outcome that is no refusal is
    /// a fault of the service and never ends a session: it throws, so the answer is 500.
    /// </summary>
    private static async Task<ProblemHttpResult> RefuseAsync<TItem>(
            LibraryResultDto<TItem> result,
            IAuthenticationService authenticationService,
            HttpContext httpContext)
            where TItem : class
    {
        return result.Outcome switch
        {
            LibraryOutcome.AccountGone => await WayInAnswers.EndTheSessionAsync(
                    authenticationService: authenticationService,
                    httpContext: httpContext),
            LibraryOutcome.Invalid => ProblemResults.Validation(errors: [.. result.Errors.Select(selector: ErrorOf)]),
            LibraryOutcome.NotFound => ProblemResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    code: ProblemCode.NotFound),
            LibraryOutcome.ItemChanged => Conflict(code: ProblemCode.ItemChanged),
            LibraryOutcome.OrderChanged => Conflict(code: ProblemCode.OrderChanged),
            LibraryOutcome.LastRole => Conflict(code: ProblemCode.LastRole),
            LibraryOutcome.ListFull => Conflict(code: ProblemCode.ListFull),
            LibraryOutcome.LibraryFull => Conflict(code: ProblemCode.LibraryFull),
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(result),
                    actualValue: result.Outcome,
                    message: "The outcome is no refusal."),
        };
    }

    private static ProblemHttpResult Conflict(ProblemCode code)
    {
        return ProblemResults.Problem(statusCode: StatusCodes.Status409Conflict, code: code);
    }

    private static FieldErrorResponseDto ErrorOf(LibraryFieldErrorDto error)
    {
        return new FieldErrorResponseDto(
                field: error.Path,
                code: FieldErrorMapping.CodeOf(kind: error.Kind),
                limit: error.Limit);
    }
}
