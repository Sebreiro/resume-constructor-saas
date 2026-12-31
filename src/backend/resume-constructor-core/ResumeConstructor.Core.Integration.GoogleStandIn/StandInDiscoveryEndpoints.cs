using System.Buffers.Text;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The two routes a client reads before it talks to the stand-in: the OpenID Connect discovery document and the
/// set of public keys. Both answer JSON and are left out of the published OpenAPI document.
/// </summary>
internal static class StandInDiscoveryEndpoints
{
    /// <summary>The path of the discovery document, where a client looks for it under the authority.</summary>
    internal const string ConfigurationPath = GoogleStandInRegistration.BasePath + "/.well-known/openid-configuration";

    /// <summary>The last segment of the path of the keys, which the discovery document adds to the issuer.</summary>
    internal const string KeysSegment = "/keys";

    /// <summary>The path of the public keys.</summary>
    internal const string KeysPath = GoogleStandInRegistration.BasePath + KeysSegment;

    /// <summary>The content type of every JSON answer of the stand-in.</summary>
    internal const string JsonContentType = "application/json";

    /// <summary>Maps the discovery document and the keys, both outside the published contract.</summary>
    /// <param name="app">The route builder to map the routes on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: ConfigurationPath, handler: GetConfiguration).ExcludeFromDescription();
        app.MapGet(pattern: KeysPath, handler: GetKeys).ExcludeFromDescription();
    }

    /// <summary>
    /// Answers the discovery document. The issuer, the token endpoint and the address of the keys are built from
    /// the setting <c>Google:Authority</c>, where the backend reaches the stand-in; the authorize address is
    /// built from the setting <c>App:PublicAddress</c>, where the browser is.
    /// </summary>
    /// <param name="options">The settings of the stand-in.</param>
    /// <returns>The 200 answer with the document.</returns>
    internal static ContentHttpResult GetConfiguration(IOptions<GoogleStandInOptions> options)
    {
        string issuer = options.Value.Issuer;
        var document = new JsonObject
        {
            ["issuer"] = issuer,
            ["authorization_endpoint"] = options.Value.AuthorizeAddress,
            ["token_endpoint"] = issuer + StandInTokenEndpoint.Segment,
            ["jwks_uri"] = issuer + KeysSegment,
            ["response_types_supported"] = new JsonArray("code"),
            ["subject_types_supported"] = new JsonArray("public"),
            ["id_token_signing_alg_values_supported"] = new JsonArray(StandInTokenSigner.Algorithm),
            ["code_challenge_methods_supported"] = new JsonArray("S256"),
            ["token_endpoint_auth_methods_supported"] = new JsonArray("client_secret_post"),
        };
        return Json(body: document);
    }

    /// <summary>Answers the key set with the one public key of the stand-in, the key that signs its tokens.</summary>
    /// <param name="state">The state of the stand-in, which holds the key.</param>
    /// <returns>The 200 answer with the key set.</returns>
    internal static ContentHttpResult GetKeys(StandInState state)
    {
        var key = new JsonObject
        {
            ["kty"] = "RSA",
            ["use"] = "sig",
            ["alg"] = StandInTokenSigner.Algorithm,
            ["kid"] = state.KeyId,
            ["n"] = Base64Url.EncodeToString(source: state.Modulus.Span),
            ["e"] = Base64Url.EncodeToString(source: state.Exponent.Span),
        };
        return Json(body: new JsonObject { ["keys"] = new JsonArray(key) });
    }

    private static ContentHttpResult Json(JsonObject body)
    {
        return TypedResults.Text(
                content: body.ToJsonString(),
                contentType: JsonContentType,
                contentEncoding: Encoding.UTF8);
    }
}
