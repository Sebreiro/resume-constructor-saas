using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.Problems;

namespace ResumeConstructor.Core.API.Problems;

/// <summary>
/// The one way an endpoint writes an error answer that a client decides by: a problem body with the member
/// <c>code</c> and, for a request that breaks rules, the member <c>errors</c>. Both members travel in the
/// extensions of the problem, so they are written beside its <c>traceId</c>. The answer holds no detail and no
/// sentence for a user. One answer of an endpoint holds no code, <see cref="Unavailable"/>: a client has
/// nothing to decide by it.
/// </summary>
internal static class ProblemResults
{
    /// <summary>The name of the member of an error answer that holds its <see cref="ProblemCode"/>.</summary>
    internal const string CodeMember = "code";

    /// <summary>The name of the member of an error answer that holds its field errors.</summary>
    internal const string ErrorsMember = "errors";

    /// <summary>Makes an error answer with a status code and a problem code.</summary>
    /// <param name="statusCode">The status code of the answer.</param>
    /// <param name="code">Why the request was refused.</param>
    /// <returns>The problem result of the framework, with the code in its extensions.</returns>
    internal static ProblemHttpResult Problem(int statusCode, ProblemCode code)
    {
        return TypedResults.Problem(
                statusCode: statusCode,
                extensions: new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
                {
                    [CodeMember] = code,
                });
    }

    /// <summary>
    /// Makes the answer 400 with the code <see cref="ProblemCode.ValidationFailed"/> for a request that breaks
    /// rules.
    /// </summary>
    /// <param name="errors">The fields of the request that break a rule, each with its rule.</param>
    /// <returns>The problem result of the framework, with the code and the field errors in its extensions.</returns>
    internal static ProblemHttpResult Validation(IReadOnlyList<FieldErrorResponseDto> errors)
    {
        return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
                {
                    [CodeMember] = ProblemCode.ValidationFailed,
                    [ErrorsMember] = errors,
                });
    }

    /// <summary>
    /// Makes the answer 503 for a request that could not be served because a service outside the product did
    /// not answer: today only the start of a sign-in with Google, when the identity provider cannot be
    /// reached. It is the one answer of the product with the status 503, and the one answer of an endpoint
    /// without a code: nothing in the request was wrong and the same request may succeed later, so the app
    /// shows its general failure text, as for every error answer without a code.
    /// </summary>
    /// <returns>The problem result of the framework, with no code in its extensions.</returns>
    internal static ProblemHttpResult Unavailable()
    {
        return TypedResults.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
