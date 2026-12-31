using System;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The token endpoint of the stand-in: a client sends the code of a visit of the page as a form body and gets
/// the signed ID token of that visit. A code is answered once: it is taken out of the state when it is read.
/// Every answer is JSON and may not be stored by a cache.
/// </summary>
internal static class StandInTokenEndpoint
{
    /// <summary>The last segment of the path, which the discovery document adds to the issuer.</summary>
    internal const string Segment = "/token";

    /// <summary>The path of the token endpoint.</summary>
    internal const string Path = GoogleStandInRegistration.BasePath + Segment;

    /// <summary>Maps the token endpoint, outside the published contract.</summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(pattern: Path, handler: HandleAsync).ExcludeFromDescription();
    }

    /// <summary>
    /// Reads the form of the request, takes its code out of the state and answers 200 with the ID token of the
    /// code, an access token that opens nothing, the token type <c>Bearer</c> and the lifetime in seconds. A
    /// request whose body is not a form answers 400 with the error <c>invalid_request</c>, and a code the state
    /// does not hold answers 400 with the error <c>invalid_grant</c>.
    /// </summary>
    /// <param name="request">The request, whose body is the form of the client.</param>
    /// <param name="state">The state of the stand-in, which holds the codes.</param>
    /// <param name="signer">The signer that makes the ID token.</param>
    /// <param name="timeProvider">The clock of the host, which gives the times of the token.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer with the tokens, or the answer with the error.</returns>
    internal static async Task<ContentHttpResult> HandleAsync(
            HttpRequest request,
            StandInState state,
            StandInTokenSigner signer,
            TimeProvider timeProvider,
            CancellationToken cancellationToken)
    {
        request.HttpContext.Response.Headers.CacheControl = NoStore;
        if (!request.HasFormContentType)
        {
            return Error(statusCode: StatusCodes.Status400BadRequest, error: InvalidRequest);
        }

        IFormCollection form = await request.ReadFormAsync(cancellationToken: cancellationToken);
        JsonObject? claims = state.Redeem(code: form[CodeField].ToString());
        if (claims is null)
        {
            return Error(statusCode: StatusCodes.Status400BadRequest, error: InvalidGrant);
        }

        string accessToken = Base64Url.EncodeToString(
                source: RandomNumberGenerator.GetBytes(count: AccessTokenBytes));
        var answer = new JsonObject
        {
            ["id_token"] = signer.CreateIdToken(
                    claims: claims,
                    accessToken: accessToken,
                    now: timeProvider.GetUtcNow()),
            ["access_token"] = accessToken,
            ["token_type"] = "Bearer",
            ["expires_in"] = StandInTokenSigner.LifetimeSeconds,
        };
        return Json(body: answer, statusCode: StatusCodes.Status200OK);
    }

    private const string CodeField = "code";
    private const string InvalidRequest = "invalid_request";
    private const string InvalidGrant = "invalid_grant";
    private const string NoStore = "no-store";
    private const int AccessTokenBytes = 32;

    private static ContentHttpResult Error(int statusCode, string error)
    {
        return Json(body: new JsonObject { ["error"] = error }, statusCode: statusCode);
    }

    private static ContentHttpResult Json(JsonObject body, int statusCode)
    {
        return TypedResults.Text(
                content: body.ToJsonString(),
                contentType: StandInDiscoveryEndpoints.JsonContentType,
                contentEncoding: Encoding.UTF8,
                statusCode: statusCode);
    }
}
