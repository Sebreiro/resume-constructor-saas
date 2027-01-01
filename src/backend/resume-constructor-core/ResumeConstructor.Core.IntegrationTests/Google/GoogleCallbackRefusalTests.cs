using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Tests of the callback of a sign-in with Google when the sign-in does not end well, on the real host with
/// the Google stand-in: the person cancelled, the provider reports another error, the flow cookie is missing,
/// changed or too old, the state is another one, the code is missing, refused or used before. Every such
/// callback is answered with a redirect to the sign-in page with one result, sets no session cookie and
/// redeems no code it has no right to redeem. An account linked to the Google account exists in most tests, so
/// a callback that wrongly went on would sign somebody in.
/// </summary>
public sealed class GoogleCallbackRefusalTests
{
    /// <summary>
    /// The person cancelled at Google: the provider sends the browser back with <c>error=access_denied</c>,
    /// and the browser returns to the sign-in page with the result <c>cancelled</c>. Nobody is signed in, and
    /// the flow cookie and the cookie of a pending sign-up are deleted, as the state matched.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_Cancelled_RedirectsWithCancelled()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client, cancel: true);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        begun.Error.ShouldBe(expected: AccessDenied);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Cancelled));
        ShouldOpenNothing(answer: answer);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// Another error value of the provider ends the sign-in with the result <c>failed</c>, also when a code
    /// that is still good comes with it: the code is not redeemed, so the provider still accepts it afterwards.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnotherErrorValue_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: begun.Code, state: begun.State, error: AnotherError),
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        HttpStatusCode redeemed = await RedeemAtTheProviderAsync(host: host, client: client, begun: begun);
        redeemed.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A callback of a browser that has no flow cookie ends with the result <c>failed</c> and no return path,
    /// since there is no flow to take one from. The code is not redeemed: the provider still accepts it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_WithoutTheFlowCookie_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client, returnTo: ReturnPath);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(
                client: otherBrowser,
                address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBeNull();
        HttpStatusCode redeemed = await RedeemAtTheProviderAsync(host: host, client: client, begun: begun);
        redeemed.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A flow cookie whose value was changed reads as none: the callback ends with the result <c>failed</c>
    /// and no return path, sets no session cookie and does not redeem the code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ChangedFlowCookie_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutCookies(host: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client, returnTo: ReturnPath);

        using HttpResponseMessage answer = await GetWithTheFlowCookieAsync(
                client: client,
                path: begun.Callback.PathAndQuery,
                flowCookie: Changed(value: begun.FlowCookie));

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: answer);
        HttpStatusCode redeemed = await RedeemAtTheProviderAsync(host: host, client: client, begun: begun);
        redeemed.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A flow cookie that was issued its lifetime ago reads as none, so the callback ends with the result
    /// <c>failed</c>; one second earlier the same callback signs the linked account in. The clock of the host
    /// is a test clock, and the person finishes at Google only after the wait, so the code itself is new.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_FlowCookieOlderThanItsLifetime_RedirectsWithFailed()
    {
        var clock = new TestClock(now: _start);
        await using var host = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient inTime = GoogleFlow.CreateClient(factory: host);
        using HttpClient tooLate = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        string addressInTime = await GoogleFlow.StartAsync(client: inTime);
        clock.Advance(by: _oneSecond);
        string addressTooLate = await GoogleFlow.StartAsync(client: tooLate);
        clock.Advance(by: _flowLifetime - _oneSecond - _oneSecond);
        using HttpResponseMessage young = await FinishAsync(client: inTime, address: addressInTime);
        clock.Advance(by: _oneSecond + _oneSecond);
        using HttpResponseMessage old = await FinishAsync(client: tooLate, address: addressTooLate);

        GoogleFlow.LocationOf(response: young).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: young, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        GoogleFlow.LocationOf(response: old).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: old);
    }

    /// <summary>
    /// A callback whose state is not the one of the flow cookie ends with the result <c>failed</c>, sets no
    /// session cookie and redeems nothing: the provider still accepts the code afterwards. The flow cookie is
    /// deleted, so the flow cannot be finished any more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnotherState_RedirectsWithFailedAndRedeemsNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: begun.Code, state: Changed(value: begun.State), error: null),
                cancellationToken: Token);
        using HttpResponseMessage again = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: answer);
        GoogleFlow.LocationOf(response: again).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        HttpStatusCode redeemed = await RedeemAtTheProviderAsync(host: host, client: client, begun: begun);
        redeemed.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// The state is compared before anything else is read or changed. A callback with another state and the
    /// value <c>error=access_denied</c> is answered with <c>failed</c> and not with <c>cancelled</c>, so the
    /// error value was not read, and the answer says nothing of the cookie of a pending sign-up, so a sign-up
    /// the browser has started stays in place.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnotherStateWithAnErrorValue_RedirectsWithFailedAndKeepsThePendingSignUp()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpResponseMessage pending = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject);
        Begun begun = await BeginAsync(client: client, cancel: true);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: null, state: Changed(value: begun.State), error: AccessDenied),
                cancellationToken: Token);

        GoogleFlow.Sets(response: pending, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeNull();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
    }

    /// <summary>
    /// A callback is used once. The same callback again, from a browser that kept its flow cookie although the
    /// first answer deleted it, ends with the result <c>failed</c> and sets no session cookie: the provider
    /// redeems a code once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_SameCallbackAgain_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutCookies(host: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage first = await GetWithTheFlowCookieAsync(
                client: client,
                path: begun.Callback.PathAndQuery,
                flowCookie: begun.FlowCookie);
        using HttpResponseMessage second = await GetWithTheFlowCookieAsync(
                client: client,
                path: begun.Callback.PathAndQuery,
                flowCookie: begun.FlowCookie);

        GoogleFlow.LocationOf(response: first).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: first, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        GoogleFlow.LocationOf(response: second).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: second);
    }

    /// <summary>
    /// A callback with the right state and no code, and no error value either, ends with the result
    /// <c>failed</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_MissingCode_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: null, state: begun.State, error: null),
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// A code the provider does not redeem ends the sign-in with the result <c>failed</c>, with the right flow
    /// cookie and the right state.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_CodeTheProviderRefuses_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: Changed(value: begun.Code), state: begun.State, error: null),
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWith(code: GoogleResultCodes.Failed));
        ShouldOpenNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// The callback reads the code, the state and the error value of its address and nothing else. Values a
    /// provider or anybody else adds change nothing: a return path and a result in the address of the callback
    /// do not reach the address the browser is sent to, and the linked account is signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ExtraQueryValues_AreIgnored()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(client: client);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: begun.Callback.PathAndQuery + ExtraValues,
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A refusal of a callback whose flow cookie could be read keeps the return path of the start: the address
    /// of the sign-in page holds it unchanged as one value, before the result.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_RefusalWithAReadableFlowCookie_KeepsTheReturnTo()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Begun begun = await BeginAsync(client: client, returnTo: ReturnPath, cancel: true);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        string location = GoogleFlow.LocationOf(response: answer);
        string returnTo = $"{GoogleFlow.ReturnToName}={Uri.EscapeDataString(stringToEscape: ReturnPath)}";
        string result = $"{GoogleResultCodes.QueryName}={GoogleResultCodes.Cancelled}";
        location.ShouldBe(expected: $"{GoogleFlow.SignInPage}?{returnTo}&{result}");
        Dictionary<string, StringValues> query = GoogleFlow.QueryOf(address: location);
        query.Keys.ShouldBe(expected: [GoogleFlow.ReturnToName, GoogleResultCodes.QueryName]);
        query[GoogleFlow.ReturnToName].ToString().ShouldBe(expected: ReturnPath);
    }

    /// <summary>
    /// No refusal signs anybody in. For each way a callback is refused, with an account linked to the Google
    /// account in place: the answer is a redirect to the sign-in page with a result, it sets no session cookie,
    /// and the browser is signed out afterwards.
    /// </summary>
    /// <param name="refusal">Which way the callback is refused.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Cancel)]
    [InlineData(ErrorValue)]
    [InlineData(OtherState)]
    [InlineData(NoCode)]
    [InlineData(RefusedCode)]
    [InlineData(NoFlowCookie)]
    public async Task Callback_AnyRefusal_SetsNoSessionCookie(string refusal)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Begun begun = await BeginAsync(
                client: client,
                cancel: string.Equals(a: refusal, b: Cancel, comparisonType: StringComparison.Ordinal));
        HttpClient caller = string.Equals(a: refusal, b: NoFlowCookie, comparisonType: StringComparison.Ordinal)
                ? otherBrowser
                : client;

        using HttpResponseMessage answer = await caller.GetAsync(
                requestUri: RefusedCallback(begun: begun, refusal: refusal),
                cancellationToken: Token);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldStartWith(expected: GoogleFlow.SignInPage + "?");
        GoogleFlow.QueryOf(address: location).Keys.ShouldBe(expected: [GoogleResultCodes.QueryName]);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: caller)).ShouldBeNull();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string ReturnPath = "/resumes/42?tab=history&note=a b";
    private const string AccessDenied = "access_denied";
    private const string AnotherError = "server_error";
    private const string ExtraValues =
            "&returnTo=https%3A%2F%2Fother-site.example%2F&google=connected&scope=openid&authuser=0&hd=example.test";

    private const string Cancel = "the person cancelled";
    private const string ErrorValue = "another error value";
    private const string OtherState = "another state";
    private const string NoCode = "no code";
    private const string RefusedCode = "a code the provider refuses";
    private const string NoFlowCookie = "no flow cookie";
    private const string CodeName = "code";
    private const string StateName = "state";
    private const string ErrorName = "error";
    private const string AddressMember = "address";
    private const string CookieHeader = "Cookie";
    private const string TokenPath = "/dev/google-stand-in/token";
    private const string ClientIdKey = "Google:ClientId";
    private const string ClientSecretKey = "Google:ClientSecret";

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

    private static string SignInPageWith(string code)
    {
        return $"{GoogleFlow.SignInPage}?{GoogleResultCodes.QueryName}={code}";
    }

    private static void ShouldOpenNothing(HttpResponseMessage answer)
    {
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
    }

    private static string Changed(string value)
    {
        int middle = value.Length / 2;
        char other = value[middle] == 'A' ? 'B' : 'A';
        return string.Concat(str0: value[..middle], str1: other.ToString(), str2: value[(middle + 1)..]);
    }

    private static string CallbackPath(string? code, string? state, string? error)
    {
        var values = new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            [CodeName] = code,
            [StateName] = state,
            [ErrorName] = error,
        };
        return QueryHelpers.AddQueryString(uri: ApiRoutes.AccountGoogleCallback, queryString: values);
    }

    private static string RefusedCallback(Begun begun, string refusal)
    {
        return refusal switch
        {
            ErrorValue => CallbackPath(code: begun.Code, state: begun.State, error: AnotherError),
            OtherState => CallbackPath(code: begun.Code, state: Changed(value: begun.State), error: null),
            NoCode => CallbackPath(code: null, state: begun.State, error: null),
            RefusedCode => CallbackPath(code: Changed(value: begun.Code), state: begun.State, error: null),
            _ => begun.Callback.PathAndQuery,
        };
    }

    private static HttpClient CreateClientWithoutCookies(WebApplicationFactory<Program> host)
    {
        return host.CreateClient(options: new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
    }

    private static async Task<Begun> BeginAsync(HttpClient client, string? returnTo = null, bool cancel = false)
    {
        using HttpResponseMessage started = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: GoogleFlow.SignInBody(returnTo: returnTo),
                cancellationToken: Token);
        started.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode body = (await started.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
        string flowCookie = GoogleFlow.CookieValueOf(
                setCookie: GoogleFlow.SetCookieOf(response: started, name: GoogleFlow.FlowCookie).ShouldNotBeNull());
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: body[AddressMember].ShouldNotBeNull().GetValue<string>(),
                email: Email,
                subject: Subject,
                cancel: cancel);
        return new Begun(callback: callback, flowCookie: flowCookie);
    }

    private static async Task<HttpResponseMessage> FinishAsync(HttpClient client, string address)
    {
        Uri callback = await StandInPage.SubmitAsync(client: client, address: address, email: Email, subject: Subject);
        return await GoogleFlow.CallbackAsync(client: client, address: callback);
    }

    private static async Task<HttpResponseMessage> GetWithTheFlowCookieAsync(
            HttpClient client,
            string path,
            string flowCookie)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: path);
        request.Headers.Add(name: CookieHeader, value: $"{GoogleFlow.FlowCookie}={flowCookie}");
        return await client.SendAsync(request: request, cancellationToken: Token);
    }

    private static async Task<HttpStatusCode> RedeemAtTheProviderAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            Begun begun)
    {
        var browser = new DefaultHttpContext();
        browser.Request.Headers.Cookie = $"{GoogleFlow.FlowCookie}={begun.FlowCookie}";
        GoogleFlowState flow = host.Services.GetRequiredService<GoogleCookies>()
                .TakeFlow(httpContext: browser)
                .ShouldNotBeNull();
        IConfiguration settings = host.Services.GetRequiredService<IConfiguration>();
        var form = new Dictionary<string, string>(comparer: StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            [CodeName] = begun.Code,
            ["client_id"] = settings[key: ClientIdKey].ShouldNotBeNull(),
            ["client_secret"] = settings[key: ClientSecretKey].ShouldNotBeNull(),
            ["redirect_uri"] = GoogleFlow.PublicAddress + ApiRoutes.AccountGoogleCallback,
            ["code_verifier"] = flow.CodeVerifier,
        };
        using var content = new FormUrlEncodedContent(nameValueCollection: form);
        using HttpResponseMessage response = await client.PostAsync(
                requestUri: TokenPath,
                content: content,
                cancellationToken: Token);
        return response.StatusCode;
    }

    private sealed class Begun
    {
        internal Begun(Uri callback, string flowCookie)
        {
            Callback = callback;
            FlowCookie = flowCookie;
            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(queryString: callback.Query);
            Code = query.TryGetValue(key: CodeName, value: out StringValues code) ? code.ToString() : string.Empty;
            State = query[StateName].ToString();
            Error = query.TryGetValue(key: ErrorName, value: out StringValues error) ? error.ToString() : null;
        }

        internal Uri Callback { get; }

        internal string FlowCookie { get; }

        internal string Code { get; }

        internal string State { get; }

        internal string? Error { get; }
    }
}
