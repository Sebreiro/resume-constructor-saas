using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Session;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The sign-out endpoint. It ends the session of the browser that calls it: the answer deletes the session
/// cookie. It needs no session, so a visitor without one gets the same answer, and it ends no session of
/// another browser. No answer is a redirect.
/// </summary>
internal static class SignOutEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "signOut";

    /// <summary>
    /// Maps the sign-out route at <see cref="ApiRoutes.AccountSignOut"/>, with its operation name, the tag of the
    /// account routes, the answer 204 and a ProblemDetails answer for 400 and 500. The 400 is the answer of the
    /// request header check, which every route that changes something is under. The route takes no limit and
    /// requires no session.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: ApiRoutes.AccountSignOut, handler: HandleAsync)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Signs the request out of the session scheme, which deletes the session cookie of the browser, and answers
    /// 204 with no body, whether the request carried a session or not.
    /// </summary>
    /// <param name="authenticationService">The service that signs a request out of a scheme.</param>
    /// <param name="httpContext">The request, whose answer deletes the cookie.</param>
    /// <returns>A task whose result is the 204 answer.</returns>
    internal static async Task<NoContent> HandleAsync(
            IAuthenticationService authenticationService,
            HttpContext httpContext)
    {
        await authenticationService.SignOutAsync(
                context: httpContext,
                scheme: SessionAuthentication.Scheme,
                properties: null);
        return TypedResults.NoContent();
    }
}
