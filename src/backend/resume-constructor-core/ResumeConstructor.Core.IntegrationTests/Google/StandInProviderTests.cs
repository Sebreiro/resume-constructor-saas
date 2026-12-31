using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the Google stand-in on the real host: a Development host whose setting <c>Google:Provider</c> is
/// <c>StandIn</c> serves a small OpenID Connect provider under <c>/dev/google-stand-in/</c>. Every test gives
/// its own host the <c>Google</c> settings it needs and talks to the provider as a client and a browser would,
/// over HTTP only, following no redirect by itself.
/// </summary>
public sealed class StandInProviderTests
{
    /// <summary>
    /// One visit of the page ends in a signed ID token: the discovery document names the endpoints, the action
    /// continue redirects to the registered redirect address with a code and the state, the token endpoint
    /// redeems the code, the signature of the ID token verifies against the key of the keys route, and the
    /// token holds the issuer, the audience, the two times, the subject, the address, its flag, the nonce and
    /// the hash of the access token.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_CodeFromThePage_AnswersASignedIdTokenWithTheClaims()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        JsonObject discovery = await GetJsonAsync(client: client, address: DiscoveryPath);
        Text(node: discovery, name: "issuer").ShouldBe(expected: Authority);
        Text(node: discovery, name: "authorization_endpoint").ShouldBe(expected: PublicAddress + AuthorizePath);

        Uri callback = await ContinueAsync(client: client);
        Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: callback.Query);
        JsonObject tokens = await RedeemAsync(
                client: client,
                address: Text(node: discovery, name: "token_endpoint"),
                code: returned["code"].ToString());

        callback.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: RedirectAddress);
        returned["state"].ToString().ShouldBe(expected: State);
        Text(node: tokens, name: "token_type").ShouldBe(expected: "Bearer");
        tokens["expires_in"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: TokenLifetimeSeconds);
        string idToken = Text(node: tokens, name: "id_token");
        JsonObject keys = await GetJsonAsync(client: client, address: Text(node: discovery, name: "jwks_uri"));
        ShouldBeSignedByTheServedKey(token: idToken, keys: keys);
        ShouldHoldTheClaims(payload: PayloadOf(token: idToken), accessToken: Text(node: tokens, name: "access_token"));
    }

    private const string Authority = "http://localhost/dev/google-stand-in";
    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string ClientId = "stand-in-test-client";
    private const string ClientSecret = "stand-in-test-secret";

    private const string DiscoveryPath = "/dev/google-stand-in/.well-known/openid-configuration";
    private const string AuthorizePath = "/dev/google-stand-in/authorize";

    private const string Email = "ada@example.test";
    private const string State = "state-of-the-test";
    private const string Nonce = "nonce-of-the-test";
    private const string Verifier = "verifier-of-the-test-0123456789-abcdefghijklmnopqrstuvwxyz";
    private const int TokenLifetimeSeconds = 300;
    private const int SubjectLength = 21;

    private static readonly TimeSpan _clockTolerance = TimeSpan.FromMinutes(minutes: 2);

    private static WebApplicationFactory<Program> WithTheStandIn(ResumeApiFactory host)
    {
        return host.WithWebHostBuilder(configuration: UseTheStandIn);
    }

    private static void UseTheStandIn(IWebHostBuilder builder)
    {
        builder.UseSetting(key: "Google:Provider", value: "StandIn");
        builder.UseSetting(key: "Google:Authority", value: Authority);
        builder.UseSetting(key: "Google:ClientId", value: ClientId);
        builder.UseSetting(key: "Google:ClientSecret", value: ClientSecret);
    }

    private static HttpClient NewClient(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(options: new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    private static Dictionary<string, string?> AuthorizeQuery()
    {
        return new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectAddress,
            ["response_type"] = "code",
            ["scope"] = "openid email",
            ["state"] = State,
            ["nonce"] = Nonce,
            ["code_challenge"] = ChallengeOf(verifier: Verifier),
            ["code_challenge_method"] = "S256",
            ["prompt"] = "select_account",
        };
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    private static async Task<Uri> ContinueAsync(HttpClient client)
    {
        Dictionary<string, string?> query = AuthorizeQuery();
        query["action"] = "continue";
        query["email"] = Email;
        query["verified"] = "true";
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: QueryHelpers.AddQueryString(uri: AuthorizePath, queryString: query),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        return response.Headers.Location.ShouldNotBeNull();
    }

    private static async Task<JsonObject> RedeemAsync(HttpClient client, string address, string code)
    {
        var fields = new Dictionary<string, string>(comparer: StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret,
            ["redirect_uri"] = RedirectAddress,
            ["code_verifier"] = Verifier,
        };
        using var form = new FormUrlEncodedContent(nameValueCollection: fields);
        using HttpResponseMessage response = await client.PostAsync(
                requestUri: address,
                content: form,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return await ReadJsonAsync(response: response);
    }

    private static async Task<JsonObject> GetJsonAsync(HttpClient client, string address)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: address,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return await ReadJsonAsync(response: response);
    }

    private static async Task<JsonObject> ReadJsonAsync(HttpResponseMessage response)
    {
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: "application/json");
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return JsonNode.Parse(json: text).ShouldNotBeNull().AsObject();
    }

    private static string Text(JsonNode node, string name)
    {
        return node[name].ShouldNotBeNull().GetValue<string>();
    }

    private static JsonObject Decode(string part)
    {
        string json = Encoding.UTF8.GetString(bytes: Base64Url.DecodeFromChars(source: part));
        return JsonNode.Parse(json: json).ShouldNotBeNull().AsObject();
    }

    private static JsonObject PayloadOf(string token)
    {
        return Decode(part: token.Split(separator: '.')[1]);
    }

    private static void ShouldBeSignedByTheServedKey(string token, JsonObject keys)
    {
        string[] parts = token.Split(separator: '.');
        parts.Length.ShouldBe(expected: 3);
        JsonObject header = Decode(part: parts[0]);
        JsonObject key = keys["keys"].ShouldNotBeNull().AsArray().ShouldHaveSingleItem().ShouldNotBeNull().AsObject();
        Text(node: header, name: "alg").ShouldBe(expected: "RS256");
        Text(node: key, name: "kid").ShouldBe(expected: Text(node: header, name: "kid"));
        Text(node: key, name: "kty").ShouldBe(expected: "RSA");
        Text(node: key, name: "use").ShouldBe(expected: "sig");
        Text(node: key, name: "alg").ShouldBe(expected: "RS256");
        using var rsa = RSA.Create(parameters: new RSAParameters
        {
            Modulus = Base64Url.DecodeFromChars(source: Text(node: key, name: "n")),
            Exponent = Base64Url.DecodeFromChars(source: Text(node: key, name: "e")),
        });

        rsa.VerifyData(
                data: Encoding.ASCII.GetBytes(s: parts[0] + "." + parts[1]),
                signature: Base64Url.DecodeFromChars(source: parts[2]),
                hashAlgorithm: HashAlgorithmName.SHA256,
                padding: RSASignaturePadding.Pkcs1).ShouldBeTrue();
    }

    private static void ShouldHoldTheClaims(JsonObject payload, string accessToken)
    {
        Text(node: payload, name: "iss").ShouldBe(expected: Authority);
        Text(node: payload, name: "aud").ShouldBe(expected: ClientId);
        Text(node: payload, name: "sub").ShouldBe(expected: DefaultSubjectOf(email: Email));
        Text(node: payload, name: "email").ShouldBe(expected: Email);
        payload["email_verified"].ShouldNotBeNull().GetValueKind().ShouldBe(expected: JsonValueKind.True);
        Text(node: payload, name: "nonce").ShouldBe(expected: Nonce);
        Text(node: payload, name: "at_hash").ShouldBe(expected: LeftHalfOfTheHash(text: accessToken));
        long issuedAt = payload["iat"].ShouldNotBeNull().GetValue<long>();
        long expiresAt = payload["exp"].ShouldNotBeNull().GetValue<long>();
        (expiresAt - issuedAt).ShouldBe(expected: TokenLifetimeSeconds);
        DateTimeOffset.FromUnixTimeSeconds(seconds: issuedAt).ShouldBe(
                expected: TimeProvider.System.GetUtcNow(),
                tolerance: _clockTolerance);
    }

    private static string DefaultSubjectOf(string email)
    {
        byte[] hash = SHA256.HashData(source: Encoding.UTF8.GetBytes(s: email.ToUpperInvariant()));
        return Convert.ToHexStringLower(inArray: hash)[..SubjectLength];
    }

    private static string LeftHalfOfTheHash(string text)
    {
        byte[] hash = SHA256.HashData(source: Encoding.ASCII.GetBytes(s: text));
        return Base64Url.EncodeToString(source: hash.AsSpan(start: 0, length: hash.Length / 2));
    }
}
