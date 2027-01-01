using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Tests of the limit of the callback of a sign-in with Google, on the real host. A browser arrives at the
/// callback from the identity provider and shows whatever the answer is, so a callback over the limit is not
/// answered with the status 429 and a problem body: the browser is sent to the sign-in page with the result
/// <c>failed</c>, as after every other refusal, and the sign-in it carried is ended. Every other limited route
/// keeps the answer 429.
/// </summary>
public sealed class GoogleLimitTests
{
    /// <summary>
    /// A callback over the limit is a redirect to the sign-in page with the result <c>failed</c>: the status
    /// 302, no body, no content type, no <c>Retry-After</c> and no session cookie. The callback is a good one,
    /// of an account that is linked to the Google account, so only the limit keeps it from signing in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_OverTheLimit_RedirectsWithFailed()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithLimit(shared: shared, key: CallbackPermitLimitKey);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Uri callback = await BeginAsync(client: client);
        await UseTheLimitUpAsync(client: otherBrowser);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: FailedPage);
        string body = await answer.Content.ReadAsStringAsync(cancellationToken: Token);
        body.ShouldBeEmpty();
        answer.Content.Headers.ContentType.ShouldBeNull();
        answer.Headers.Contains(name: RetryAfterHeader).ShouldBeFalse();
        answer.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// A callback over the limit ends the sign-in it carried: the answer deletes the flow cookie, with the path
    /// the cookie was set with, whatever the return path of the start was, which the answer does not hold. It
    /// says nothing of the cookie of a pending sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_OverTheLimit_DeletesTheFlowCookie()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithLimit(shared: shared, key: CallbackPermitLimitKey);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        Uri callback = await BeginAsync(client: client, returnTo: ReturnPath);
        await UseTheLimitUpAsync(client: otherBrowser);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: callback);
        using HttpResponseMessage again = await GoogleFlow.CallbackAsync(client: client, address: callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: FailedPage);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeNull();
        GoogleFlow.LocationOf(response: again).ShouldBe(expected: FailedPage);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// The redirect belongs to the callback alone. The sign-in route over its limit still answers 429 with the
    /// problem body and <c>Retry-After</c>, as every limited route that an app calls.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_OverItsLimit_StillAnswers429()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = WithLimit(shared: shared, key: SignInPermitLimitKey);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        var body = new SignInRequestDto(email: Email, password: TestAccounts.Password);

        foreach (int unused in Enumerable.Range(start: 0, count: Limit))
        {
            using HttpResponseMessage allowed = await client.PostAsJsonAsync(
                    requestUri: ApiRoutes.AccountSignIn,
                    value: body,
                    cancellationToken: Token);
            allowed.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        }

        using HttpResponseMessage answer = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: body,
                cancellationToken: Token);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Headers.Contains(name: RetryAfterHeader).ShouldBeTrue();
        answer.Headers.Location.ShouldBeNull();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string ReturnPath = "/resumes/42";
    private const string CallbackPermitLimitKey = "RateLimits:GoogleCallback:PermitLimit";
    private const string SignInPermitLimitKey = "RateLimits:SignIn:PermitLimit";
    private const int Limit = 2;
    private const string RetryAfterHeader = "Retry-After";
    private const string ProblemMediaType = "application/problem+json";
    private const string FailedPage =
            GoogleFlow.SignInPage + "?" + GoogleResultCodes.QueryName + "=" + GoogleResultCodes.Failed;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static WebApplicationFactory<Program> WithLimit(ResumeApiFactory shared, string key)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(
                key: key,
                value: Limit.ToString(provider: CultureInfo.InvariantCulture)));
    }

    private static async Task<Uri> BeginAsync(HttpClient client, string? returnTo = null)
    {
        string address = await GoogleFlow.StartAsync(client: client, returnTo: returnTo);
        return await StandInPage.SubmitAsync(client: client, address: address, email: Email, subject: Subject);
    }

    private static async Task UseTheLimitUpAsync(HttpClient client)
    {
        List<string> locations = [];
        foreach (int unused in Enumerable.Range(start: 0, count: Limit))
        {
            using HttpResponseMessage answer = await client.GetAsync(
                    requestUri: ApiRoutes.AccountGoogleCallback,
                    cancellationToken: Token);
            locations.Add(item: GoogleFlow.LocationOf(response: answer));
        }

        locations.ShouldAllBe(elementPredicate: location => location == FailedPage);
    }
}
