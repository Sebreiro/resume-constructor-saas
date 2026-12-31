using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Problems;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The check against requests that a page of another site makes with the user's session cookie. A request under
/// <c>/api</c> whose method is not <c>GET</c>, <c>HEAD</c> or <c>OPTIONS</c> must carry the header
/// <see cref="ApiHeaders.Request"/> with exactly the value <see cref="ApiHeaders.RequestValue"/>: a plain HTML
/// form cannot set a custom header, and a script of another origin cannot send one without the consent of the
/// service. A request without it is answered 400 as a problem body with the code
/// <see cref="ProblemCode.RequestHeaderMissing"/>, and the next step is not called. The check reads the path and
/// the method only and needs no endpoint, so a path without a route is refused too. The path is compared without
/// regard to letter case, as routing matches it. Every other request passes. The check writes no log entry.
/// </summary>
internal sealed class RequestHeaderMiddleware
{
    /// <summary>Initializes a new instance of the <see cref="RequestHeaderMiddleware"/> class.</summary>
    /// <param name="next">The next step of the pipeline.</param>
    /// <param name="problems">The service that writes a problem body.</param>
    public RequestHeaderMiddleware(RequestDelegate next, IProblemDetailsService problems)
    {
        _next = next;
        _problems = problems;
    }

    /// <summary>Lets the request pass to the next step, or refuses it with 400 when it needs the header.</summary>
    /// <param name="context">The context of the request.</param>
    /// <returns>A task that completes when the request was passed on or refused.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        return NeedsTheHeader(request: context.Request) && !CarriesTheHeader(request: context.Request)
                ? RefuseAsync(context: context)
                : _next(context);
    }

    private const string ApiPath = "/api";

    private readonly RequestDelegate _next;
    private readonly IProblemDetailsService _problems;

    private static bool NeedsTheHeader(HttpRequest request)
    {
        return request.Path.StartsWithSegments(other: ApiPath, comparisonType: StringComparison.OrdinalIgnoreCase)
                && !HttpMethods.IsGet(method: request.Method)
                && !HttpMethods.IsHead(method: request.Method)
                && !HttpMethods.IsOptions(method: request.Method);
    }

    private static bool CarriesTheHeader(HttpRequest request)
    {
        return string.Equals(
                a: request.Headers[ApiHeaders.Request].ToString(),
                b: ApiHeaders.RequestValue,
                comparisonType: StringComparison.Ordinal);
    }

    private async Task RefuseAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        var problem = new ProblemDetails { Status = StatusCodes.Status400BadRequest };
        problem.Extensions[ProblemResults.CodeMember] = ProblemCode.RequestHeaderMissing;
        _ = await _problems.TryWriteAsync(context: new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
        });
    }
}
