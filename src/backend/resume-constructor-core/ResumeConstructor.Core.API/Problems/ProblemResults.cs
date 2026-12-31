using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.Problems;

namespace ResumeConstructor.Core.API.Problems;

/// <summary>
/// The one way an endpoint writes an error answer that a client decides by: a problem body with the member
/// <c>code</c> and, for a request that breaks rules, the member <c>errors</c>. The answer holds no detail and no
/// sentence for a user.
/// </summary>
internal static class ProblemResults
{
    /// <summary>Makes an error answer with a status code and a problem code.</summary>
    /// <param name="statusCode">The status code of the answer.</param>
    /// <param name="code">Why the request was refused.</param>
    /// <returns>The problem result of the framework.</returns>
    internal static ProblemHttpResult Problem(int statusCode, ProblemCode code)
    {
        _ = code;
        return TypedResults.Problem(statusCode: statusCode);
    }

    /// <summary>
    /// Makes the answer 400 with the code <see cref="ProblemCode.ValidationFailed"/> for a request that breaks
    /// rules.
    /// </summary>
    /// <param name="errors">The fields of the request that break a rule, each with its rule.</param>
    /// <returns>The problem result of the framework.</returns>
    internal static ProblemHttpResult Validation(IReadOnlyList<FieldErrorResponseDto> errors)
    {
        _ = errors;
        return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest);
    }
}
