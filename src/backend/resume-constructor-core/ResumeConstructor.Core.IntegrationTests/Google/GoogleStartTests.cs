using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the route that starts a sign-in with Google, on the real host with the Google stand-in. A start
/// for a sign-in answers 200 with one value, the address of the identity provider, and sets the flow cookie
/// <c>rc_google_flow</c> with its fixed attributes. The cookie holds the values of the sign-in as protected
/// text: a test reads it back through the cookie helper of the host, on a request context of its own. The
/// redirect address of the provider's address comes from the public address of the host and never from a
/// request. The lifetime of the cookie is counted on the clock of the host, so these tests move a test clock
/// and wait for nothing. A start that is refused sets no cookie: 400 for a body whose purpose cannot be read
/// and for a missing request header, 429 for a client over its limit, and 503 without a code when the
/// identity provider cannot be reached. A host whose lifetime of a cookie is not positive does not start.
/// </summary>
public sealed class GoogleStartTests
{
    /// <summary>
    /// A start for a sign-in answers 200 as JSON with exactly one member, <c>address</c>, which is an address
    /// of the authorize endpoint of the stand-in under the public address of the host. The answer may not be
    /// stored: it carries <c>Cache-Control: no-store</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_SignIn_Returns200WithTheAddressOfTheProvider()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.MediaType.ShouldBe(expected: JsonMediaType);
        answer.MemberNames().ShouldBe(expected: [AddressMember]);
        var address = new Uri(uriString: answer.Address());
        address.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: AuthorizeEndpoint);
        answer.CacheControl.ShouldBe(expected: [NoStore]);
    }

    /// <summary>
    /// A start sets exactly one cookie, read here from the <c>Set-Cookie</c> header: <c>rc_google_flow</c> with
    /// a value, <c>HttpOnly</c>, so no script reads it, <c>SameSite=Lax</c>, so the browser sends it when the
    /// provider sends it back, the path <c>/api/account/google</c>, a max age of 600 seconds, the ten minutes
    /// of the setting <c>Google:FlowLifetime</c>, and no domain. The Development host is called over plain
    /// HTTP and its session setting lets the cookie follow the request, so the cookie is not <c>Secure</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_SignIn_SetsTheFlowCookieWithItsAttributes()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        FlowCookie cookie = answer.Cookie();
        cookie.Value.ShouldNotBeNullOrWhiteSpace();
        cookie.Has(attribute: "httponly").ShouldBeTrue();
        cookie.ValueOf(attribute: "samesite").ShouldNotBeNull().ToLowerInvariant().ShouldBe(expected: "lax");
        cookie.ValueOf(attribute: "path").ShouldBe(expected: CookiePath);
        cookie.ValueOf(attribute: "max-age").ShouldBe(expected: "600");
        cookie.Has(attribute: "domain").ShouldBeFalse();
        cookie.Has(attribute: "secure").ShouldBeFalse();
    }

    /// <summary>
    /// The flow cookie is <c>Secure</c> by the setting of the session cookie: on a host whose setting
    /// <c>Session:CookieSecure</c> is <c>Always</c> the cookie carries <c>Secure</c>, though the request came
    /// over plain HTTP.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_CookieSecureAlways_SetsASecureCookie()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithSettings(
                shared: shared,
                Setting(key: CookieSecureKey, value: "Always"));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Cookie().Has(attribute: "secure").ShouldBeTrue();
    }

    /// <summary>
    /// The redirect address never follows the <c>Host</c> header of a request. A start that names another host
    /// in that header still answers an address whose <c>redirect_uri</c> is the public address of the host
    /// followed by the route of the callback, and the address itself stays at the public address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_AnyHostHeader_BuildsTheRedirectAddressFromThePublicAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using var request = new HttpRequestMessage(
                method: HttpMethod.Post,
                requestUri: ApiRoutes.AccountGoogleStart);
        request.Headers.Host = OtherHost;
        request.Content = JsonContent.Create(inputValue: GoogleFlow.SignInBody());

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Address().ShouldNotContain(expected: OtherHost);
        QueryOf(address: answer.Address())["redirect_uri"].ToString().ShouldBe(expected: RedirectAddress);
        RedirectAddress.ShouldBe(expected: PublicAddress + ApiRoutes.AccountGoogleCallback);
    }

    /// <summary>
    /// A public address that is written with a slash at its end gives the same redirect address as one without:
    /// the public address followed by the route of the callback, with one slash between them.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_PublicAddressEndsWithASlash_BuildsTheSameRedirectAddress()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithSettings(
                shared: shared,
                Setting(key: PublicAddressKey, value: PublicAddress + "/"));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        string address = await GoogleFlow.StartAsync(client: client);

        QueryOf(address: address)["redirect_uri"].ToString().ShouldBe(expected: RedirectAddress);
    }

    /// <summary>
    /// The flow cookie holds the values of the sign-in, and nobody but the service reads them. The value of the
    /// cookie, as text and as the bytes it encodes, contains neither the state value, nor the nonce, nor the
    /// PKCE verifier. Read back through the cookie helper of the host it holds the state value and the nonce of
    /// the address, the verifier whose hash is the challenge of the address, the purpose of a sign-in, no
    /// account, the return path that was given and the time of the test clock.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_FlowCookie_HoldsTheStateOfTheAddressAndIsNotReadable()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody(returnTo: ReturnPath));
        GoogleFlowState flow = Take(host: host, cookieValue: answer.Cookie().Value).ShouldNotBeNull();

        Dictionary<string, StringValues> query = QueryOf(address: answer.Address());
        flow.State.ShouldBe(expected: query["state"].ToString());
        flow.Nonce.ShouldBe(expected: query["nonce"].ToString());
        ChallengeOf(verifier: flow.CodeVerifier).ShouldBe(expected: query["code_challenge"].ToString());
        flow.Purpose.ShouldBe(expected: GooglePurpose.SignIn);
        flow.AccountId.ShouldBeNull();
        flow.ReturnTo.ShouldBe(expected: ReturnPath);
        flow.IssuedAt.ShouldBe(expected: _start);
        string[] readable = [answer.Cookie().Value, BytesAsText(cookieValue: answer.Cookie().Value)];
        string[] secrets = [flow.State, flow.Nonce, flow.CodeVerifier];
        foreach (string secret in secrets)
        {
            readable.Where(predicate: text => Holds(text: text, value: secret)).ShouldBeEmpty();
        }
    }

    /// <summary>
    /// No value of the sign-in reaches a log. After a start, no log entry of the host, in its message, its
    /// named values, its exception or the scopes around it, holds the state value, the nonce, the PKCE verifier
    /// or the value of the flow cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_SignIn_WritesNoValueOfTheFlowToALog()
    {
        using var logs = new EveryLogEntry();
        await using var host = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody(returnTo: ReturnPath));
        GoogleFlowState flow = Take(host: host, cookieValue: answer.Cookie().Value).ShouldNotBeNull();

        LoggedSecret[] secrets =
        [
            new(name: "the state value", value: flow.State),
            new(name: "the nonce", value: flow.Nonce),
            new(name: "the verifier", value: flow.CodeVerifier),
            new(name: "the flow cookie", value: answer.Cookie().Value),
        ];
        EveryLogEntry.ShouldHoldNone(entries: logs.Entries, secrets: secrets);
    }

    /// <summary>
    /// Two starts of one browser share no value, and the second takes the place of the first. Each answer holds
    /// a state value of its own, and each sets the cookie of the same name and path with a value of its own,
    /// so the browser keeps the second one only: the earlier flow of that browser has ended. The second cookie
    /// holds the state value of the second address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_Twice_GivesANewStateEachTime()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer first = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        Answer second = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        string firstState = QueryOf(address: first.Address())["state"].ToString();
        string secondState = QueryOf(address: second.Address())["state"].ToString();
        secondState.ShouldNotBe(expected: firstState, comparer: StringComparer.Ordinal);
        second.Cookie().Value.ShouldNotBe(expected: first.Cookie().Value, comparer: StringComparer.Ordinal);
        second.Cookie().ValueOf(attribute: "path").ShouldBe(expected: first.Cookie().ValueOf(attribute: "path"));
        GoogleFlowState flow = Take(host: host, cookieValue: second.Cookie().Value).ShouldNotBeNull();
        flow.State.ShouldBe(expected: secondState);
    }

    /// <summary>
    /// The return path is kept as it came when it has at most 512 characters, and it is not kept when it is
    /// longer: the start still answers 200, and the flow cookie then holds no return path.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_ReturnToLongerThan512Characters_IsNotKept()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        string longest = "/" + new string(c: 'a', count: LongestReturnPath - 1);
        string tooLong = longest + "a";

        Answer kept = await PostAsync(client: client, body: GoogleFlow.SignInBody(returnTo: longest));
        Answer dropped = await PostAsync(client: client, body: GoogleFlow.SignInBody(returnTo: tooLong));

        dropped.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        Take(host: host, cookieValue: kept.Cookie().Value).ShouldNotBeNull().ReturnTo.ShouldBe(expected: longest);
        Take(host: host, cookieValue: dropped.Cookie().Value).ShouldNotBeNull().ReturnTo.ShouldBeNull();
    }

    /// <summary>
    /// The flow cookie always fits into a browser, which drops a cookie of more than 4096 bytes. A character
    /// outside ASCII, an ampersand and a plus sign take six bytes each in the payload, so a path of 512 of them
    /// is not kept although it has no more characters than the limit, and one of 333 is. The whole header of
    /// each start is small enough, and a sign-in that was started with the long path ends well.
    /// </summary>
    /// <param name="character">The character the path is made of.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData('\u044f')]
    [InlineData('&')]
    [InlineData('+')]
    public async Task PostGoogleStart_ReturnToOfWideCharacters_SetsACookieABrowserKeeps(char character)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        string shorter = "/" + new string(c: character, count: LongestWideReturnPath - 1);
        string longest = "/" + new string(c: character, count: LongestReturnPath - 1);

        using HttpResponseMessage kept = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: GoogleFlow.SignInBody(returnTo: shorter),
                cancellationToken: Token);
        using HttpResponseMessage dropped = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: GoogleFlow.SignInBody(returnTo: longest),
                cancellationToken: Token);
        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                returnTo: longest);

        string keptCookie = GoogleFlow.SetCookieOf(response: kept, name: GoogleFlow.FlowCookie).ShouldNotBeNull();
        string droppedCookie = GoogleFlow.SetCookieOf(response: dropped, name: GoogleFlow.FlowCookie)
                .ShouldNotBeNull();
        keptCookie.Length.ShouldBeLessThanOrEqualTo(expected: GreatestCookie);
        droppedCookie.Length.ShouldBeLessThanOrEqualTo(expected: GreatestCookie);
        Take(host: host, cookieValue: GoogleFlow.CookieValueOf(setCookie: keptCookie))
                .ShouldNotBeNull()
                .ReturnTo.ShouldBe(expected: shorter);
        Take(host: host, cookieValue: GoogleFlow.CookieValueOf(setCookie: droppedCookie))
                .ShouldNotBeNull()
                .ReturnTo.ShouldBeNull();
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignUpPage);
    }

    /// <summary>
    /// A visitor who is signed in may start a sign-in: the start answers 200 and sets the flow cookie, which
    /// names no account, and the answer sets no other cookie, so the session stays as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_SignedInCaller_StartsAFlow()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        GoogleFlowState flow = Take(host: host, cookieValue: answer.Cookie().Value).ShouldNotBeNull();
        flow.Purpose.ShouldBe(expected: GooglePurpose.SignIn);
        flow.AccountId.ShouldBeNull();
    }

    /// <summary>
    /// A body with members the contract does not name is read as if they were not there: the start answers
    /// 200, and the flow cookie holds the state value of the address and no account, not the values the body
    /// tried to give.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_BodyWithUnknownMembers_ReadsTheBodyWithoutThem()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        JsonObject body = GoogleFlow.SignInBody();
        body["state"] = GivenState;
        body["accountId"] = Guid.NewGuid().ToString();

        Answer answer = await PostAsync(client: client, body: body);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        GoogleFlowState flow = Take(host: host, cookieValue: answer.Cookie().Value).ShouldNotBeNull();
        flow.State.ShouldBe(expected: QueryOf(address: answer.Address())["state"].ToString());
        flow.State.ShouldNotBe(expected: GivenState, comparer: StringComparer.Ordinal);
        flow.AccountId.ShouldBeNull();
    }

    /// <summary>
    /// The lifetime of the flow cookie is counted on the clock of the host and not by the browser. One second
    /// before the ten minutes of <c>Google:FlowLifetime</c> are over the cookie still reads; at ten minutes it
    /// reads as none, though a client may still send it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TakeFlow_CookieOlderThanItsLifetimeOnTheTestClock_ReadsAsNone()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        string cookieValue = answer.Cookie().Value;

        clock.Advance(by: _flowLifetime - _oneSecond);
        GoogleFlowState? young = Take(host: host, cookieValue: cookieValue);
        clock.Advance(by: _oneSecond);
        GoogleFlowState? old = Take(host: host, cookieValue: cookieValue);

        young.ShouldNotBeNull();
        old.ShouldBeNull();
    }

    /// <summary>
    /// A flow cookie that the client changed or made reads as none, and no read throws: a value with one
    /// changed character, a value cut short, a text that was never protected and an empty value.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TakeFlow_ChangedCookieValue_ReadsAsNone()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        string cookieValue = answer.Cookie().Value;
        int middle = cookieValue.Length / 2;
        char other = cookieValue[middle] == 'A' ? 'B' : 'A';
        string changed = cookieValue[..middle] + other + cookieValue[(middle + 1)..];

        string[] values = [changed, cookieValue[..middle], "never-protected", string.Empty];
        GoogleFlowState?[] flows = [.. values.Select(selector: value => Take(host: host, cookieValue: value))];

        Take(host: host, cookieValue: cookieValue).ShouldNotBeNull();
        flows.Where(predicate: flow => flow is not null).ShouldBeEmpty();
    }

    /// <summary>
    /// Every read deletes the flow cookie, so it is used once: the answer of a read of a good cookie, of a
    /// changed cookie and of a request without the cookie each carries one <c>Set-Cookie</c> header that
    /// empties <c>rc_google_flow</c>, with the path the cookie was set with and an expiry in the past.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TakeFlow_AnyRead_DeletesTheCookieWithItsPath()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        DefaultHttpContext[] requests =
        [
            RequestWith(cookieValue: answer.Cookie().Value),
            RequestWith(cookieValue: "never-protected"),
            new DefaultHttpContext(),
        ];
        GoogleCookies cookies = host.Services.GetRequiredService<GoogleCookies>();

        foreach (DefaultHttpContext request in requests)
        {
            _ = cookies.TakeFlow(httpContext: request);

            string? header = request.Response.Headers.SetCookie.ToArray().ShouldHaveSingleItem();
            var deleted = new FlowCookie(header: header.ShouldNotBeNull());
            deleted.Name.ShouldBe(expected: CookieName);
            deleted.Value.ShouldBeEmpty();
            deleted.ValueOf(attribute: "path").ShouldBe(expected: CookiePath);
            deleted.ValueOf(attribute: "expires").ShouldNotBeNull().ShouldContain(expected: "1970");
        }
    }
    /// <summary>
    /// A body whose purpose cannot be read is refused before the route runs, as on every route: no member
    /// <c>purpose</c>, the name <c>Unknown</c>, which is no value of the contract, a name the contract does
    /// not have, a name in another casing and the number of a value. Each answers 400 as a problem body with a
    /// trace id and, like every body that cannot be read, without a code and without field errors. No flow
    /// cookie is set.
    /// </summary>
    /// <param name="body">The text of the body that is sent.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"purpose\":\"Unknown\"}")]
    [InlineData("{\"purpose\":\"NotAPurpose\"}")]
    [InlineData("{\"purpose\":\"signIn\"}")]
    [InlineData("{\"purpose\":1}")]
    public async Task PostGoogleStart_MissingOrUnknownPurpose_Returns400AndSetsNoCookie(string body)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using var request = new HttpRequestMessage(
                method: HttpMethod.Post,
                requestUri: ApiRoutes.AccountGoogleStart);
        request.Content = new StringContent(content: body, encoding: Encoding.UTF8, mediaType: JsonMediaType);

        Answer answer = await SendAsync(client: client, request: request);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: null);
        answer.Body().ContainsKey(propertyName: "errors").ShouldBeFalse();
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The start changes what the browser holds, so it is under the request header check: a start without
    /// the header <c>X-RC-Request</c> answers 400 with the code <c>RequestHeaderMissing</c> and sets no cookie,
    /// and the same start with the header answers 200.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient withTheHeader = GoogleFlow.CreateClient(factory: host);
        using HttpClient withoutTheHeader = GoogleFlow.CreateClient(factory: host);
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer refused = await PostAsync(client: withoutTheHeader, body: GoogleFlow.SignInBody());
        Answer started = await PostAsync(client: withTheHeader, body: GoogleFlow.SignInBody());

        ShouldBeProblem(answer: refused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        refused.SetCookies.ShouldBeEmpty();
        started.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// When the identity provider cannot be reached there is no address to go to. The Production test host
    /// has no provider it can reach, so its start answers 503 as a problem body with a trace id and without a
    /// member <c>code</c>: the app shows its general failure text. No flow cookie is set.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_ProviderNotReachable_Returns503WithoutACodeAndSetsNoCookie()
    {
        await using var host = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer answer = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.ServiceUnavailable, code: null);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The route is under the limit of starts per client address: on a host whose limit is two starts, the
    /// first two answer 200 and the third answers 429 as a problem body with the code <c>RateLimited</c> and
    /// a <c>Retry-After</c> header, and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_OverTheLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithSettings(
                shared: shared,
                Setting(key: StartPermitLimitKey, value: "2"));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        Answer first = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        Answer second = await PostAsync(client: client, body: GoogleFlow.SignInBody());
        Answer third = await PostAsync(client: client, body: GoogleFlow.SignInBody());

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        ShouldBeProblem(answer: third, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        third.RetryAfterSeconds().ShouldBeGreaterThan(expected: 0);
        third.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The request header check runs before the limit, so a start without the header takes no permit and is
    /// refused for the header alone. On a host whose limit is one start, two starts without the header answer
    /// 400 with the code <c>RequestHeaderMissing</c> and leave the permit: the start with the header that
    /// follows answers 200. The next start with the header answers 429, and a start without the header still
    /// answers 400 for the header then, not 429.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleStart_LimitedRequestWithoutTheHeader_IsRefusedForTheHeader()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithSettings(
                shared: shared,
                Setting(key: StartPermitLimitKey, value: "1"));
        using HttpClient withTheHeader = GoogleFlow.CreateClient(factory: host);
        using HttpClient withoutTheHeader = GoogleFlow.CreateClient(factory: host);
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer firstRefused = await PostAsync(client: withoutTheHeader, body: GoogleFlow.SignInBody());
        Answer secondRefused = await PostAsync(client: withoutTheHeader, body: GoogleFlow.SignInBody());
        Answer started = await PostAsync(client: withTheHeader, body: GoogleFlow.SignInBody());
        Answer limited = await PostAsync(client: withTheHeader, body: GoogleFlow.SignInBody());
        Answer refusedOverTheLimit = await PostAsync(client: withoutTheHeader, body: GoogleFlow.SignInBody());

        ShouldBeProblem(answer: firstRefused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        ShouldBeProblem(answer: secondRefused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        started.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        ShouldBeProblem(answer: limited, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        ShouldBeProblem(
                answer: refusedOverTheLimit,
                statusCode: HttpStatusCode.BadRequest,
                code: "RequestHeaderMissing");
    }

    /// <summary>
    /// A host whose lifetime of the flow cookie or of the cookie of a pending sign-up is zero does not start,
    /// and the one failure it reports names that setting: a cookie cannot be given no lifetime by a wrong
    /// number.
    /// </summary>
    /// <param name="key">The key of the lifetime that is set to zero.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Google:FlowLifetime")]
    [InlineData("Google:SignUpLifetime")]
    public async Task CreateClient_GoogleLifetimeZero_FailsAndNamesTheSetting(string key)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithSettings(
                shared: shared,
                Setting(key: key, value: "00:00:00"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => host.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string PublicAddress = "https://app.test";
    private const string AuthorizeEndpoint = PublicAddress + "/dev/google-stand-in/authorize";
    private const string RedirectAddress = "https://app.test/api/account/google/callback";
    private const string OtherHost = "other-site.example";
    private const string CookieName = "rc_google_flow";
    private const string CookiePath = "/api/account/google";
    private const string ReturnPath = "/account";
    private const string GivenState = "a-state-value-the-body-gave";
    private const string AddressMember = "address";
    private const string JsonMediaType = "application/json";
    private const string ProblemMediaType = "application/problem+json";
    private const string NoStore = "no-store";
    private const string SetCookieHeader = "Set-Cookie";
    private const string CacheControlHeader = "Cache-Control";
    private const string RetryAfterHeader = "Retry-After";
    private const string StartPermitLimitKey = "RateLimits:GoogleStart:PermitLimit";
    private const string CookieSecureKey = "Session:CookieSecure";
    private const string PublicAddressKey = "App:PublicAddress";
    private const int LongestReturnPath = 512;
    private const int LongestWideReturnPath = 333;

    /// <summary>The greatest size of a cookie, with its name and attributes, that every browser keeps.</summary>
    private const int GreatestCookie = 4096;

    private static readonly DateTimeOffset _start = new(
            year: 2027,
            month: 1,
            day: 1,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static readonly TimeSpan _flowLifetime = TimeSpan.FromMinutes(minutes: 10);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateHost(TestClock clock)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static KeyValuePair<string, string> Setting(string key, string value)
    {
        return KeyValuePair.Create(key: key, value: value);
    }

    private static WebApplicationFactory<Program> WithSettings(
            ResumeApiFactory shared,
            params KeyValuePair<string, string>[] settings)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (KeyValuePair<string, string> setting in settings)
            {
                builder.UseSetting(key: setting.Key, value: setting.Value);
            }
        });
    }

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string? code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Code().ShouldBe(expected: code);
        answer.Body()["traceId"].ShouldNotBeNull().GetValue<string>().ShouldNotBeNullOrWhiteSpace();
        answer.Body().ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    private static Dictionary<string, StringValues> QueryOf(string address)
    {
        return QueryHelpers.ParseQuery(queryString: new Uri(uriString: address).Query);
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    private static bool Holds(string text, string value)
    {
        return text.Contains(value: value, comparisonType: StringComparison.Ordinal);
    }

    private static string BytesAsText(string cookieValue)
    {
        return Encoding.Latin1.GetString(bytes: WebEncoders.Base64UrlDecode(input: cookieValue));
    }

    private static DefaultHttpContext RequestWith(string cookieValue)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{CookieName}={cookieValue}";
        return context;
    }

    private static GoogleFlowState? Take(WebApplicationFactory<Program> host, string cookieValue)
    {
        GoogleCookies cookies = host.Services.GetRequiredService<GoogleCookies>();
        return cookies.TakeFlow(httpContext: RequestWith(cookieValue: cookieValue));
    }

    private static async Task<Answer> PostAsync(HttpClient client, JsonNode body)
    {
        using var request = new HttpRequestMessage(
                method: HttpMethod.Post,
                requestUri: ApiRoutes.AccountGoogleStart);
        request.Content = JsonContent.Create(inputValue: body);
        return await SendAsync(client: client, request: request);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                setCookies: ValuesOf(response: response, header: SetCookieHeader),
                cacheControl: ValuesOf(response: response, header: CacheControlHeader),
                retryAfter: ValuesOf(response: response, header: RetryAfterHeader));
    }

    private static string[] ValuesOf(HttpResponseMessage response, string header)
    {
        return response.Headers.TryGetValues(name: header, values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
    }

    /// <summary>One answer of the start route, read whole before the response is disposed.</summary>
    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> setCookies,
                IReadOnlyList<string> cacheControl,
                IReadOnlyList<string> retryAfter)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            SetCookies = setCookies;
            CacheControl = cacheControl;
            _retryAfter = retryAfter;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal IReadOnlyList<string> CacheControl { get; }

        internal JsonObject Body()
        {
            return JsonNode.Parse(json: Text).ShouldNotBeNull().AsObject();
        }

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key).Order(comparer: StringComparer.Ordinal)];
        }

        internal string Address()
        {
            return Body()[AddressMember].ShouldNotBeNull().GetValue<string>();
        }

        internal string? Code()
        {
            return Body()["code"]?.GetValue<string>();
        }

        internal int RetryAfterSeconds()
        {
            string value = _retryAfter.ShouldHaveSingleItem();
            int.TryParse(
                    s: value,
                    style: NumberStyles.None,
                    provider: CultureInfo.InvariantCulture,
                    result: out int seconds).ShouldBeTrue(customMessage: value);
            return seconds;
        }

        internal FlowCookie Cookie()
        {
            var cookie = new FlowCookie(header: SetCookies.ShouldHaveSingleItem());
            cookie.Name.ShouldBe(expected: CookieName);
            return cookie;
        }

        private readonly IReadOnlyList<string> _retryAfter;
    }

    /// <summary>One <c>Set-Cookie</c> header, split into the name, the value and the attributes.</summary>
    private sealed class FlowCookie
    {
        internal FlowCookie(string header)
        {
            string[] parts = header.Split(separator: ';', options: StringSplitOptions.TrimEntries);
            (Name, Value) = Pair(part: parts[0]);
            _attributes = parts.Skip(count: 1).Select(selector: Pair).ToDictionary(
                    keySelector: pair => pair.Name,
                    elementSelector: pair => pair.Value,
                    comparer: StringComparer.OrdinalIgnoreCase);
        }

        internal string Name { get; }

        internal string Value { get; }

        internal bool Has(string attribute)
        {
            return _attributes.ContainsKey(key: attribute);
        }

        internal string? ValueOf(string attribute)
        {
            return _attributes.TryGetValue(key: attribute, value: out string? value) ? value : null;
        }

        private readonly Dictionary<string, string> _attributes;

        private static (string Name, string Value) Pair(string part)
        {
            int equals = part.IndexOf(value: '=', comparisonType: StringComparison.Ordinal);
            return equals < 0
                    ? (Name: part, Value: string.Empty)
                    : (Name: part[..equals], Value: part[(equals + 1)..]);
        }
    }
}
