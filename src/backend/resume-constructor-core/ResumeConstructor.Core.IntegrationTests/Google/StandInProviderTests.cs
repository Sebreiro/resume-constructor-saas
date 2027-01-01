using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Linq;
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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the Google stand-in on the real host: a Development host whose setting <c>Google:Provider</c> is
/// <c>StandIn</c> serves a small OpenID Connect provider under <c>/dev/google-stand-in/</c>, and no other host
/// does. The tests here prove the discovery document, the keys, the page with its two actions, what the page
/// refuses, where the stand-in is not reachable, and that a host outside Development that names the stand-in
/// does not start; <see cref="StandInTokenTests"/> proves the token endpoint. Every test gives its own host the
/// <c>Google</c> settings it needs and talks to the provider as a client and a browser would, over HTTP only,
/// following no redirect by itself.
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

        Uri callback = await ContinueAsync(client: client, form: FormOf(email: Email));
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

    /// <summary>
    /// The discovery document says what a standard client needs: the response type <c>code</c>, public
    /// subjects, the signing algorithm <c>RS256</c>, the challenge method <c>S256</c>, and the client secret in
    /// the form body.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetDiscovery_HostWithTheStandIn_NamesWhatTheProviderSupports()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);

        JsonObject discovery = await GetJsonAsync(client: client, address: DiscoveryPath);

        Text(node: discovery, name: "token_endpoint").ShouldBe(expected: Authority + "/token");
        Text(node: discovery, name: "jwks_uri").ShouldBe(expected: Authority + "/keys");
        Texts(node: discovery, name: "response_types_supported").ShouldBe(expected: ["code"]);
        Texts(node: discovery, name: "subject_types_supported").ShouldBe(expected: ["public"]);
        Texts(node: discovery, name: "id_token_signing_alg_values_supported").ShouldBe(expected: ["RS256"]);
        Texts(node: discovery, name: "code_challenge_methods_supported").ShouldBe(expected: ["S256"]);
        Texts(node: discovery, name: "token_endpoint_auth_methods_supported")
                .ShouldBe(expected: ["client_secret_post"]);
    }

    /// <summary>
    /// The page is a plain HTML form sent with <c>GET</c> to the authorize path: the address, the ticked box
    /// for the verified flag, the optional subject, the two buttons continue and cancel, and the parameters of
    /// the request as hidden fields. It holds no script and no style sheet.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_NoAction_ShowsThePlainForm()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);

        using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: AuthorizeQuery());

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: "text/html");
        string page = await ReadTextAsync(response: response);
        ShouldHold(page: page, part: "<title>Google stand-in (development only)</title>");
        ShouldHold(page: page, part: "<form method=\"get\" action=\"/dev/google-stand-in/authorize\">");
        ShouldHold(page: page, part: "<input type=\"email\" id=\"email\" name=\"email\"");
        ShouldHold(
                page: page,
                part: "<input type=\"checkbox\" id=\"verified\" name=\"verified\" value=\"true\" checked>");
        ShouldHold(page: page, part: "The provider says this address is verified");
        ShouldHold(page: page, part: "<input type=\"text\" id=\"sub\" name=\"sub\">");
        ShouldHold(page: page, part: "<button type=\"submit\" name=\"action\" value=\"continue\">Continue</button>");
        ShouldHold(page: page, part: "<button type=\"submit\" name=\"action\" value=\"cancel\" formnovalidate>Cancel<");
        foreach (KeyValuePair<string, string?> parameter in AuthorizeQuery())
        {
            string field = $"<input type=\"hidden\" name=\"{parameter.Key}\" value=\"{parameter.Value}\">";
            ShouldHold(page: page, part: field);
        }

        ShouldHoldNoActiveContent(page: page);
    }

    /// <summary>
    /// A value of the request that holds markup is written into the page encoded, so it stays a value: the page
    /// gets no element from it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_ValueWithMarkup_IsWrittenEncoded()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> query = AuthorizeQuery();
        query["state"] = "\"><script>alert(1)</script>";

        using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: query);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        string page = await ReadTextAsync(response: response);
        ShouldHold(page: page, part: "name=\"state\" value=\"&quot;&gt;&lt;script&gt;alert(1)&lt;/script&gt;\">");
        ShouldHoldNoActiveContent(page: page);
    }

    /// <summary>
    /// The action cancel redirects to the registered redirect address with <c>error=access_denied</c> and the
    /// state of the request, and with no code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_Cancel_RedirectsWithAccessDeniedAndTheState()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> query = AuthorizeQuery();
        query["action"] = "cancel";

        using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: query);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        Uri location = response.Headers.Location.ShouldNotBeNull();
        Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: location.Query);
        location.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: RedirectAddress);
        returned["error"].ToString().ShouldBe(expected: "access_denied");
        returned["state"].ToString().ShouldBe(expected: State);
        returned.ContainsKey(key: "code").ShouldBeFalse();
    }

    /// <summary>
    /// One address is one account whatever its letter case: the subject is the same for both spellings, and each
    /// token holds the address as it was typed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_SameAddressInOtherCase_GivesTheSameSubject()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);

        JsonObject lower = await PayloadForAsync(client: client, form: FormOf(email: Email));
        JsonObject mixed = await PayloadForAsync(client: client, form: FormOf(email: "  Ada@Example.test "));

        Text(node: mixed, name: "sub").ShouldBe(expected: Text(node: lower, name: "sub"));
        Text(node: lower, name: "email").ShouldBe(expected: Email);
        Text(node: mixed, name: "email").ShouldBe(expected: "Ada@Example.test");
    }

    /// <summary>The subject the form names is the subject of the token, whatever the address is.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_SubjectGiven_UsesIt()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = FormOf(email: Email);
        form["sub"] = "subject-of-the-form";

        JsonObject payload = await PayloadForAsync(client: client, form: form);

        Text(node: payload, name: "sub").ShouldBe(expected: "subject-of-the-form");
        Text(node: payload, name: "email").ShouldBe(expected: Email);
    }

    /// <summary>
    /// A form whose box is not ticked sends no <c>verified</c> field, and the token then says
    /// <c>email_verified</c> with the JSON value <c>false</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_VerifiedBoxNotTicked_SaysEmailVerifiedFalse()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = FormOf(email: Email);
        form["verified"] = null;

        JsonObject payload = await PayloadForAsync(client: client, form: form);

        payload["email_verified"].ShouldNotBeNull().GetValueKind().ShouldBe(expected: JsonValueKind.False);
    }

    /// <summary>
    /// A request the provider refuses answers 400 with a short plain text and never redirects, whatever the
    /// action is: an unknown client id, another redirect address, a response type other than <c>code</c>, a
    /// missing challenge, and a challenge method that is missing or is not <c>S256</c>.
    /// </summary>
    /// <param name="parameter">The parameter of the request that the case changes.</param>
    /// <param name="value">The value the case gives the parameter, or nothing to leave the parameter out.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("client_id", "another-client")]
    [InlineData("redirect_uri", "https://elsewhere.test/api/account/google/callback")]
    [InlineData("redirect_uri", RedirectAddress + "/")]
    [InlineData("response_type", "token")]
    [InlineData("code_challenge", null)]
    [InlineData("code_challenge_method", "plain")]
    [InlineData("code_challenge_method", null)]
    public async Task GetAuthorize_RequestTheProviderRefuses_Returns400AndNeverRedirects(
            string parameter,
            string? value)
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        string?[] actions = [null, "continue", "cancel"];
        foreach (string? action in actions)
        {
            Dictionary<string, string?> query = FormOf(email: Email);
            query["action"] = action;
            query[parameter] = value;

            using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: query);

            response.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
            response.Headers.Location.ShouldBeNull();
            response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: "text/plain");
            (await ReadTextAsync(response: response)).ShouldNotBeEmpty();
        }
    }

    /// <summary>
    /// The action continue without an address shows the page again with the status 400 and gives no code: the
    /// answer is no redirect.
    /// </summary>
    /// <param name="email">The address the form sends: nothing, an empty text or blanks.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetAuthorize_ContinueWithoutAnAddress_Returns400AndGivesNoCode(string? email)
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> query = FormOf(email: email);

        using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: query);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        response.Headers.Location.ShouldBeNull();
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: "text/html");
        string page = await ReadTextAsync(response: response);
        ShouldHold(page: page, part: "<form method=\"get\" action=\"/dev/google-stand-in/authorize\">");
        ShouldHold(page: page, part: $"<input type=\"hidden\" name=\"state\" value=\"{State}\">");
        ShouldHoldNoActiveContent(page: page);
    }

    /// <summary>
    /// A Development host whose provider is <c>Google</c> has no route of the stand-in: each of its four paths
    /// is an unknown path.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetDiscovery_DevelopmentWithProviderGoogle_Returns404()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = host.WithWebHostBuilder(configuration: builder =>
        {
            UseTheStandIn(builder: builder);
            builder.UseSetting(key: "Google:Provider", value: "Google");
        });
        using HttpClient client = NewClient(factory: factory);

        await ShouldHaveNoRouteOfTheStandInAsync(client: client);
    }

    /// <summary>
    /// A host outside the Development environment whose settings name the stand-in does not start, so it never
    /// serves a request, and no route of the stand-in is reachable there. The error names the setting
    /// <c>Google:Provider</c> and does not hold the client secret the host was given.
    /// </summary>
    [Fact]
    public void CreateClient_ProductionWithStandInNamed_RefusesToStart()
    {
        using var host = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => NewClient(factory: factory));

        exception.Message.ShouldContain(expected: "Google:Provider", caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: ClientSecret, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// The published OpenAPI document of a host that serves the stand-in holds no path of the stand-in: every
    /// path of the document is under <c>/api/</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_HostWithTheStandIn_HoldsNoPathOfTheStandIn()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        await GetJsonAsync(client: client, address: DiscoveryPath);

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: "/openapi/v1.json",
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        string text = await ReadTextAsync(response: response);
        JsonObject document = JsonNode.Parse(json: text).ShouldNotBeNull().AsObject();
        string[] paths = [.. document["paths"].ShouldNotBeNull().AsObject().Select(selector: path => path.Key)];
        paths.ShouldNotBeEmpty();
        paths.Where(predicate: path => !path.StartsWith(value: "/api/", comparisonType: StringComparison.Ordinal))
                .ShouldBeEmpty();
    }

    /// <summary>
    /// A host that uses the stand-in and lacks one of its settings does not start, and the error names that
    /// setting and holds no value of another one.
    /// </summary>
    /// <param name="key">The setting the host is given as blank.</param>
    [Theory]
    [InlineData("Google:Authority")]
    [InlineData("Google:ClientId")]
    [InlineData("Google:ClientSecret")]
    public void CreateClient_StandInWithoutASetting_FailsAndNamesTheSetting(string key)
    {
        using var host = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = host.WithWebHostBuilder(configuration: builder =>
        {
            UseTheStandIn(builder: builder);
            builder.UseSetting(key: key, value: "  ");
        });

        Exception exception = Should.Throw<Exception>(actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: ClientSecret, caseSensitivity: Case.Sensitive);
    }

    private const string Authority = "http://localhost/dev/google-stand-in";
    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string ClientId = "stand-in-test-client";
    private const string ClientSecret = "stand-in-test-secret";

    private const string DiscoveryPath = "/dev/google-stand-in/.well-known/openid-configuration";
    private const string KeysPath = "/dev/google-stand-in/keys";
    private const string AuthorizePath = "/dev/google-stand-in/authorize";
    private const string TokenPath = "/dev/google-stand-in/token";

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

    private static Dictionary<string, string?> FormOf(string? email)
    {
        Dictionary<string, string?> form = AuthorizeQuery();
        form["action"] = "continue";
        form["email"] = email;
        form["verified"] = "true";
        return form;
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    private static Task<HttpResponseMessage> GetAuthorizeAsync(HttpClient client, Dictionary<string, string?> query)
    {
        return client.GetAsync(
                requestUri: QueryHelpers.AddQueryString(uri: AuthorizePath, queryString: query),
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task<Uri> ContinueAsync(HttpClient client, Dictionary<string, string?> form)
    {
        using HttpResponseMessage response = await GetAuthorizeAsync(client: client, query: form);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        return response.Headers.Location.ShouldNotBeNull();
    }

    private static async Task<JsonObject> PayloadForAsync(HttpClient client, Dictionary<string, string?> form)
    {
        Uri callback = await ContinueAsync(client: client, form: form);
        Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: callback.Query);
        JsonObject tokens = await RedeemAsync(client: client, address: TokenPath, code: returned["code"].ToString());
        return PayloadOf(token: Text(node: tokens, name: "id_token"));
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

    private static async Task ShouldHaveNoRouteOfTheStandInAsync(HttpClient client)
    {
        string[] pages = [DiscoveryPath, KeysPath, AuthorizePath];
        foreach (string path in pages)
        {
            using HttpResponseMessage response = await client.GetAsync(
                    requestUri: path,
                    cancellationToken: TestContext.Current.CancellationToken);
            response.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        }

        using var form = new FormUrlEncodedContent(nameValueCollection: []);
        using HttpResponseMessage token = await client.PostAsync(
                requestUri: TokenPath,
                content: form,
                cancellationToken: TestContext.Current.CancellationToken);
        token.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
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
        return JsonNode.Parse(json: await ReadTextAsync(response: response)).ShouldNotBeNull().AsObject();
    }

    private static Task<string> ReadTextAsync(HttpResponseMessage response)
    {
        return response.Content.ReadAsStringAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private static string Text(JsonNode node, string name)
    {
        return node[name].ShouldNotBeNull().GetValue<string>();
    }

    private static string[] Texts(JsonNode node, string name)
    {
        JsonArray items = node[name].ShouldNotBeNull().AsArray();
        return [.. items.Select(selector: item => item.ShouldNotBeNull().GetValue<string>())];
    }

    private static void ShouldHold(string page, string part)
    {
        page.ShouldContain(expected: part, caseSensitivity: Case.Sensitive);
    }

    private static void ShouldHoldNoActiveContent(string page)
    {
        page.ShouldNotContain(expected: "<script", caseSensitivity: Case.Insensitive);
        page.ShouldNotContain(expected: "<style", caseSensitivity: Case.Insensitive);
        page.ShouldNotContain(expected: "<link", caseSensitivity: Case.Insensitive);
        page.ShouldNotContain(expected: "javascript:", caseSensitivity: Case.Insensitive);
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
