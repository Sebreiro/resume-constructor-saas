using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The endpoint that tells the page that finishes a sign-up with Google whose sign-up is pending. The page
/// cannot read the cookie of a pending sign-up itself, because no script reads it, so it asks here. The
/// endpoint needs no session and always answers 200: with the state
/// <see cref="GooglePendingSignUpState.Pending"/> and the e-mail address Google reported when the browser
/// carries a cookie of a pending sign-up that can be read and is not too old, and with the state
/// <see cref="GooglePendingSignUpState.None"/> and no other member for every other request. It only reads the
/// cookie, through <see cref="GoogleCookies"/>: it never sets, renews or deletes it, and it asks no use case
/// and no stored data. The answer never holds the subject of the Google account, and it may not be stored by a
/// cache.
/// </summary>
internal static class GooglePendingSignUpEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "getGooglePendingSignUp";

    /// <summary>
    /// Maps the route at <see cref="ApiRoutes.AccountGooglePendingSignUp"/>, with its operation name, the tag
    /// of the account routes, the answer 200 and a ProblemDetails answer for 500. The route takes no limit and
    /// requires no session.
    /// </summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ApiRoutes.AccountGooglePendingSignUp, handler: Handle)
                .WithName(endpointName: OperationName)
                .WithTags(AccountEndpoints.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Answers 200 with whether a sign-up with Google is pending in the browser that asks. A request without
    /// the cookie, with a cookie that cannot be read and with a cookie that is too old are answered alike, so
    /// the answer does not tell whether a cookie was once valid. The answer carries
    /// <c>Cache-Control: no-store</c> in every state.
    /// </summary>
    /// <param name="cookies">The helper that reads the cookie of a pending sign-up.</param>
    /// <param name="httpContext">The request that carries the cookie, whose answer gets the cache header.</param>
    /// <returns>The 200 answer with the state.</returns>
    internal static Ok<GooglePendingSignUpResponseDto> Handle(GoogleCookies cookies, HttpContext httpContext)
    {
        httpContext.Response.Headers.CacheControl = NoStore;
        GooglePendingSignUp? pending = cookies.ReadPendingSignUp(httpContext: httpContext);
        return TypedResults.Ok(value: pending is null
                ? new GooglePendingSignUpResponseDto(state: GooglePendingSignUpState.None, email: null)
                : new GooglePendingSignUpResponseDto(state: GooglePendingSignUpState.Pending, email: pending.Email));
    }

    private const string NoStore = "no-store";
}
