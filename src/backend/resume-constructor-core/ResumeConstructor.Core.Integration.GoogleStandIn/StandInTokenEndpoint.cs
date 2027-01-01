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
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The token endpoint of the stand-in: a client sends the code of a visit of the page as a form body and gets
/// the signed ID token of that visit. The client proves itself with its id and its secret in the form
/// (<c>client_secret_post</c>), and the code proves the visit: it is answered once, within its lifetime, for the
/// redirect address and the PKCE verifier of the request that got it. A code is taken out of the state before
/// anything else is checked, so a request that is refused spends its code too. Every answer is JSON and may not
/// be stored by a cache.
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
    /// code, an access token that opens nothing, the token type <c>Bearer</c> and the lifetime in seconds. The
    /// refusals, in this order: a body that is not a form answers 400 with the error <c>invalid_request</c>; a
    /// client id or a client secret that is not the configured one answers 401 with <c>invalid_client</c>; a
    /// grant type other than <c>authorization_code</c> answers 400 with <c>unsupported_grant_type</c>; and a
    /// code that is unknown, used or older than its lifetime, another redirect address, or a verifier whose
    /// S256 hash is not the challenge of the code answers 400 with <c>invalid_grant</c>. The switches of the
    /// state, which a test turns on through the services of its host, are handed to the signer and change the ID
    /// token only; nothing of the request is read as a switch, and the refusals stay as they are.
    /// </summary>
    /// <param name="request">The request, whose body is the form of the client.</param>
    /// <param name="options">The settings of the stand-in, which hold the client id and the client secret.</param>
    /// <param name="state">The state of the stand-in, which holds the codes.</param>
    /// <param name="signer">The signer that makes the ID token.</param>
    /// <param name="timeProvider">The clock of the host, which gives the age of the code and the times.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the answer with the tokens, or the answer with the error.</returns>
    internal static async Task<ContentHttpResult> HandleAsync(
            HttpRequest request,
            IOptions<GoogleStandInOptions> options,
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
        DateTimeOffset now = timeProvider.GetUtcNow();
        JsonObject? claims = state.Redeem(
                code: Field(form: form, name: CodeField),
                redirectAddress: Field(form: form, name: RedirectAddressField),
                challenge: ChallengeOf(verifier: Field(form: form, name: VerifierField)),
                now: now);
        if (!IsTheClient(form: form, settings: options.Value))
        {
            return Error(statusCode: StatusCodes.Status401Unauthorized, error: InvalidClient);
        }

        if (!string.Equals(
                a: Field(form: form, name: GrantTypeField),
                b: AuthorizationCode,
                comparisonType: StringComparison.Ordinal))
        {
            return Error(statusCode: StatusCodes.Status400BadRequest, error: UnsupportedGrantType);
        }

        StandInSwitches switches = state.Switches;
        return claims is null
                ? Error(statusCode: StatusCodes.Status400BadRequest, error: InvalidGrant)
                : Tokens(claims: claims, signer: signer, now: now, switches: switches);
    }

    private const string CodeField = "code";
    private const string ClientIdField = "client_id";
    private const string ClientSecretField = "client_secret";
    private const string RedirectAddressField = "redirect_uri";
    private const string VerifierField = "code_verifier";
    private const string GrantTypeField = "grant_type";
    private const string AuthorizationCode = "authorization_code";

    private const string InvalidRequest = "invalid_request";
    private const string InvalidClient = "invalid_client";
    private const string InvalidGrant = "invalid_grant";
    private const string UnsupportedGrantType = "unsupported_grant_type";

    private const string NoStore = "no-store";
    private const int AccessTokenBytes = 32;

    private static string Field(IFormCollection form, string name)
    {
        return form[name].ToString();
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    private static bool IsTheClient(IFormCollection form, GoogleStandInOptions settings)
    {
        bool sameId = SameInFixedTime(left: Field(form: form, name: ClientIdField), right: settings.ClientId);
        bool sameSecret = SameInFixedTime(
                left: Field(form: form, name: ClientSecretField),
                right: settings.ClientSecret);
        return sameId && sameSecret;
    }

    private static bool SameInFixedTime(string left, string right)
    {
        return CryptographicOperations.FixedTimeEquals(
                left: Encoding.UTF8.GetBytes(s: left),
                right: Encoding.UTF8.GetBytes(s: right));
    }

    private static ContentHttpResult Tokens(
            JsonObject claims,
            StandInTokenSigner signer,
            DateTimeOffset now,
            StandInSwitches switches)
    {
        string accessToken = Base64Url.EncodeToString(
                source: RandomNumberGenerator.GetBytes(count: AccessTokenBytes));
        string idToken = signer.CreateIdToken(
                claims: claims,
                accessToken: accessToken,
                now: now,
                switches: switches);
        var answer = new JsonObject
        {
            ["id_token"] = idToken,
            ["access_token"] = accessToken,
            ["token_type"] = "Bearer",
            ["expires_in"] = StandInTokenSigner.LifetimeSeconds,
        };
        return Json(body: answer, statusCode: StatusCodes.Status200OK);
    }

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
