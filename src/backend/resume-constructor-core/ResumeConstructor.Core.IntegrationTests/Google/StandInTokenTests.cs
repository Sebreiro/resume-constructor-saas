using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the token endpoint of the Google stand-in on the real host: it answers a code once, checks the
/// client, the redirect address and the PKCE verifier, and stamps the times of a token from the clock of the
/// host. Every test has a host of its own with a test clock, so no test waits and no test shares a code or a
/// key with another one. <see cref="StandInProviderTests"/> proves the page and where the stand-in is reachable.
/// </summary>
public sealed class StandInTokenTests
{
    /// <summary>
    /// A request whose client secret is wrong, empty or missing answers 401 with the error
    /// <c>invalid_client</c> and no token.
    /// </summary>
    /// <param name="secret">The client secret the request sends, or nothing to send none.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("another-secret")]
    [InlineData("STAND-IN-TEST-SECRET")]
    [InlineData("")]
    [InlineData(null)]
    public async Task PostToken_WrongSecret_Returns401InvalidClient(string? secret)
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        form["client_secret"] = secret;

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        await ShouldBeRefusedAsync(response: response, status: HttpStatusCode.Unauthorized, error: "invalid_client");
    }

    /// <summary>A request of another client answers 401 with the error <c>invalid_client</c> and no token.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_WrongClientId_Returns401InvalidClient()
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        form["client_id"] = "another-client";

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        await ShouldBeRefusedAsync(response: response, status: HttpStatusCode.Unauthorized, error: "invalid_client");
    }

    /// <summary>
    /// A code the provider refuses answers 400 with the error <c>invalid_grant</c> and no token: a code it
    /// never gave, a code used before, a code older than 60 seconds on the clock of the host, a code sent with
    /// another redirect address, and a code sent with a wrong verifier or with none.
    /// </summary>
    /// <param name="refusal">The name of the case: what is wrong with the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(UnknownCode)]
    [InlineData(UsedCode)]
    [InlineData(OldCode)]
    [InlineData(OtherRedirectAddress)]
    [InlineData(WrongVerifier)]
    [InlineData(NoVerifier)]
    public async Task PostToken_CodeTheProviderRefuses_Returns400InvalidGrant(string refusal)
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = NewHost(clock: clock);
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        await SpoilAsync(refusal: refusal, client: client, clock: clock, form: form);

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        await ShouldBeRefusedAsync(response: response, status: HttpStatusCode.BadRequest, error: "invalid_grant");
    }

    /// <summary>
    /// A code that was refused once is gone: the same request with the right values is refused too, with the
    /// error <c>invalid_grant</c>, whatever was wrong the first time.
    /// </summary>
    /// <param name="field">The field of the form that is wrong in the first request.</param>
    /// <param name="firstStatus">The status of the answer to the first request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("code_verifier", HttpStatusCode.BadRequest)]
    [InlineData("redirect_uri", HttpStatusCode.BadRequest)]
    [InlineData("grant_type", HttpStatusCode.BadRequest)]
    [InlineData("client_secret", HttpStatusCode.Unauthorized)]
    public async Task PostToken_RefusedOnce_RemovesTheCode(string field, HttpStatusCode firstStatus)
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> right = TokenForm(code: await GetCodeAsync(client: client));
        var wrong = new Dictionary<string, string?>(dictionary: right, comparer: StringComparer.Ordinal)
        {
            [field] = "another-value",
        };
        using HttpResponseMessage first = await PostTokenAsync(client: client, form: wrong);
        first.StatusCode.ShouldBe(expected: firstStatus);

        using HttpResponseMessage second = await PostTokenAsync(client: client, form: right);

        await ShouldBeRefusedAsync(response: second, status: HttpStatusCode.BadRequest, error: "invalid_grant");
    }

    /// <summary>
    /// A code is good for 60 seconds on the clock of the host: a request at the end of that time is answered
    /// with a token.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_CodeAtTheEndOfItsLifetime_IsAnswered()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = NewHost(clock: clock);
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        clock.Advance(by: _codeLifetime);

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A request with a grant type other than <c>authorization_code</c> answers 400 with the error
    /// <c>unsupported_grant_type</c> and no token.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_OtherGrantType_Returns400UnsupportedGrantType()
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        form["grant_type"] = "refresh_token";

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        await ShouldBeRefusedAsync(
                response: response,
                status: HttpStatusCode.BadRequest,
                error: "unsupported_grant_type");
    }

    /// <summary>
    /// A request whose body is not a form answers 400 with the error <c>invalid_request</c>: the endpoint reads
    /// a form body and nothing else.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_BodyThatIsNoForm_Returns400InvalidRequest()
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        using var body = new StringContent(content: "{}", encoding: Encoding.UTF8, mediaType: "application/json");

        using HttpResponseMessage response = await client.PostAsync(
                requestUri: TokenPath,
                content: body,
                cancellationToken: TestContext.Current.CancellationToken);

        await ShouldBeRefusedAsync(response: response, status: HttpStatusCode.BadRequest, error: "invalid_request");
    }

    /// <summary>
    /// The token endpoint is outside <c>/api</c>, so the check of the request header does not apply to it: a
    /// request without the header is answered with a token, and the answer may not be stored by a cache.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_WithoutTheRequestHeader_IsAnswered()
    {
        await using ResumeApiFactory host = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request);

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        response.RequestMessage.ShouldNotBeNull().Headers.Contains(name: ApiHeaders.Request).ShouldBeFalse();
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        JsonObject tokens = await ReadJsonAsync(response: response);
        Text(node: tokens, name: "id_token").ShouldNotBeEmpty();
    }

    /// <summary>
    /// The two times of a token come from the clock of the host: <c>iat</c> is the time of the clock when the
    /// code is redeemed, and <c>exp</c> is five minutes later.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_OnATestClock_StampsIatAndExpFromIt()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = NewHost(clock: clock);
        await using WebApplicationFactory<Program> factory = WithTheStandIn(host: host);
        using HttpClient client = NewClient(factory: factory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: client));
        clock.Advance(by: _halfAMinute);

        using HttpResponseMessage response = await PostTokenAsync(client: client, form: form);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonObject payload = PayloadOf(token: Text(node: await ReadJsonAsync(response: response), name: "id_token"));
        long redeemedAt = (_start + _halfAMinute).ToUnixTimeSeconds();
        payload["iat"].ShouldNotBeNull().GetValue<long>().ShouldBe(expected: redeemedAt);
        payload["exp"].ShouldNotBeNull().GetValue<long>().ShouldBe(expected: redeemedAt + TokenLifetimeSeconds);
    }

    /// <summary>
    /// Two hosts of one process share no code: a code that one host gave is unknown to the other, which answers
    /// 400 with the error <c>invalid_grant</c>, and the first host still answers it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostToken_CodeOfAnotherHost_Returns400InvalidGrant()
    {
        await using ResumeApiFactory firstHost = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> firstFactory = WithTheStandIn(host: firstHost);
        using HttpClient first = NewClient(factory: firstFactory);
        await using ResumeApiFactory secondHost = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> secondFactory = WithTheStandIn(host: secondHost);
        using HttpClient second = NewClient(factory: secondFactory);
        Dictionary<string, string?> form = TokenForm(code: await GetCodeAsync(client: first));

        using HttpResponseMessage elsewhere = await PostTokenAsync(client: second, form: form);
        using HttpResponseMessage atHome = await PostTokenAsync(client: first, form: form);

        await ShouldBeRefusedAsync(response: elsewhere, status: HttpStatusCode.BadRequest, error: "invalid_grant");
        atHome.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>Two hosts of one process share no key: each serves a key of its own, with its own key id.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetKeys_TwoHosts_ServeDifferentKeys()
    {
        await using ResumeApiFactory firstHost = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> firstFactory = WithTheStandIn(host: firstHost);
        using HttpClient first = NewClient(factory: firstFactory);
        await using ResumeApiFactory secondHost = NewHost(clock: new TestClock(now: _start));
        await using WebApplicationFactory<Program> secondFactory = WithTheStandIn(host: secondHost);
        using HttpClient second = NewClient(factory: secondFactory);

        JsonObject firstKey = await GetKeyAsync(client: first);
        JsonObject secondKey = await GetKeyAsync(client: second);

        string[] members = ["kid", "n"];
        foreach (string member in members)
        {
            string.Equals(
                    a: Text(node: secondKey, name: member),
                    b: Text(node: firstKey, name: member),
                    comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        }
    }

    private const string Authority = "http://localhost/dev/google-stand-in";
    private const string RedirectAddress = "https://app.test/api/account/google/callback";
    private const string ClientId = "stand-in-test-client";
    private const string ClientSecret = "stand-in-test-secret";

    private const string KeysPath = "/dev/google-stand-in/keys";
    private const string AuthorizePath = "/dev/google-stand-in/authorize";
    private const string TokenPath = "/dev/google-stand-in/token";

    private const string Email = "ada@example.test";
    private const string Verifier = "verifier-of-the-test-0123456789-abcdefghijklmnopqrstuvwxyz";
    private const int TokenLifetimeSeconds = 300;

    private const string UnknownCode = "a code the provider never gave";
    private const string UsedCode = "a code used before";
    private const string OldCode = "a code older than 60 seconds";
    private const string OtherRedirectAddress = "another redirect address";
    private const string WrongVerifier = "a wrong verifier";
    private const string NoVerifier = "no verifier";

    private static readonly DateTimeOffset _start = new(
            year: 2026,
            month: 12,
            day: 31,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly TimeSpan _codeLifetime = TimeSpan.FromSeconds(seconds: 60);
    private static readonly TimeSpan _halfAMinute = TimeSpan.FromSeconds(seconds: 30);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static ResumeApiFactory NewHost(TestClock clock)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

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

    private static async Task<string> GetCodeAsync(HttpClient client)
    {
        var query = new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectAddress,
            ["response_type"] = "code",
            ["scope"] = "openid email",
            ["state"] = "state-of-the-test",
            ["nonce"] = "nonce-of-the-test",
            ["code_challenge"] = ChallengeOf(verifier: Verifier),
            ["code_challenge_method"] = "S256",
            ["action"] = "continue",
            ["email"] = Email,
            ["verified"] = "true",
        };
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: QueryHelpers.AddQueryString(uri: AuthorizePath, queryString: query),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        Uri callback = response.Headers.Location.ShouldNotBeNull();
        Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: callback.Query);
        string code = returned["code"].ToString();
        code.ShouldNotBeEmpty();
        return code;
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    private static Dictionary<string, string?> TokenForm(string code)
    {
        return new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret,
            ["redirect_uri"] = RedirectAddress,
            ["code_verifier"] = Verifier,
        };
    }

    private static async Task<HttpResponseMessage> PostTokenAsync(HttpClient client, Dictionary<string, string?> form)
    {
        List<KeyValuePair<string, string>> fields = [];
        foreach (KeyValuePair<string, string?> field in form)
        {
            if (field.Value is not null)
            {
                fields.Add(item: new KeyValuePair<string, string>(key: field.Key, value: field.Value));
            }
        }

        using var content = new FormUrlEncodedContent(nameValueCollection: fields);
        return await client.PostAsync(
                requestUri: TokenPath,
                content: content,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task SpoilAsync(
            string refusal,
            HttpClient client,
            TestClock clock,
            Dictionary<string, string?> form)
    {
        switch (refusal)
        {
            case UnknownCode:
                form["code"] = "bm90LWEtY29kZS1vZi10aGlzLXByb3ZpZGVy";
                break;
            case UsedCode:
                await UseOnceAsync(client: client, form: form);
                break;
            case OldCode:
                clock.Advance(by: _codeLifetime + _oneSecond);
                break;
            case OtherRedirectAddress:
                form["redirect_uri"] = "https://elsewhere.test/api/account/google/callback";
                break;
            case WrongVerifier:
                form["code_verifier"] = Verifier + "x";
                break;
            case NoVerifier:
                form["code_verifier"] = null;
                break;
            default:
                throw new ArgumentOutOfRangeException(paramName: nameof(refusal), actualValue: refusal, message: null);
        }
    }

    private static async Task UseOnceAsync(HttpClient client, Dictionary<string, string?> form)
    {
        using HttpResponseMessage first = await PostTokenAsync(client: client, form: form);
        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    private static async Task ShouldBeRefusedAsync(HttpResponseMessage response, HttpStatusCode status, string error)
    {
        response.StatusCode.ShouldBe(expected: status);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        JsonObject body = await ReadJsonAsync(response: response);
        Text(node: body, name: "error").ShouldBe(expected: error);
        body.ContainsKey(propertyName: "id_token").ShouldBeFalse();
        body.ContainsKey(propertyName: "access_token").ShouldBeFalse();
    }

    private static async Task<JsonObject> GetKeyAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: KeysPath,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonObject keys = await ReadJsonAsync(response: response);
        return keys["keys"].ShouldNotBeNull().AsArray().ShouldHaveSingleItem().ShouldNotBeNull().AsObject();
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

    private static JsonObject PayloadOf(string token)
    {
        string json = Encoding.UTF8.GetString(bytes: Base64Url.DecodeFromChars(source: token.Split(separator: '.')[1]));
        return JsonNode.Parse(json: json).ShouldNotBeNull().AsObject();
    }
}
