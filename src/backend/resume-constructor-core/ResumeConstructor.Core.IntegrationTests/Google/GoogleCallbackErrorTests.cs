using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs that the callback of a trip to Google answers with a redirect also when the work behind it fails with
/// an error nobody expected, such as a database that cannot be written. The browser came from Google, so it
/// would show a problem body as a page with no way on. It is sent to the page where the trip ends, with the
/// result failed, and the host writes one error that names the type of the exception and nothing else of it. The
/// failure is put into the login port of the test host, on the real host with the stand-in.
/// </summary>
public sealed class GoogleCallbackErrorTests
{
    /// <summary>
    /// A sign-in whose look-up of the link fails ends on the sign-in page with the result failed and with the
    /// return path of the start. The answer uses the flow cookie up and sets no session cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_SignInFailsWithAnError_RedirectsToTheSignInPageAsFailed()
    {
        using var logs = new EveryLogEntry();
        var hooks = new LoginStoreHooks();
        await using ResumeApiFactory host = CreateFactory(logs: logs, hooks: hooks);
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        hooks.AfterFind = FailAsync;

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: browser,
                email: Email,
                subject: Subject,
                returnTo: ReturnPath);

        GoogleFlow.LocationOf(response: answer).ShouldBe(
                expected: GoogleFlow.SignInPage + "?returnTo=%2Faccount&google=failed");
        await ShouldEndTheTripAsync(answer: answer);
        ShouldHoldOneErrorWithTheTypeOnly(entries: logs.Entries);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBeNull();
    }

    /// <summary>
    /// A connect whose link cannot be stored ends on the account page with the result failed. The answer uses
    /// the flow cookie up and sets no session cookie, and the browser stays signed in to its account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectFailsWithAnError_RedirectsToTheAccountPageAsFailed()
    {
        using var logs = new EveryLogEntry();
        var hooks = new LoginStoreHooks();
        await using ResumeApiFactory host = CreateFactory(logs: logs, hooks: hooks);
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: browser, email: Email);
        await TestAccounts.SignInAsync(client: browser, email: Email);
        hooks.BeforeAdd = FailAsync;

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: browser,
                email: Email,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.AccountPage + "?google=failed");
        await ShouldEndTheTripAsync(answer: answer);
        ShouldHoldOneErrorWithTheTypeOnly(entries: logs.Entries);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "subject-of-the-error-0001";
    private const string ReturnPath = "/account";
    private const string TextOfTheError = "a-text-of-an-exception-that-no-log-may-hold";
    private const string ErrorCategory = "ResumeConstructor.Core.API.Account.GoogleCallbackEndpoint";
    private const int CallbackFailedEventId = 4000;

    private static ResumeApiFactory CreateFactory(EveryLogEntry logs, LoginStoreHooks hooks)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            HookedLoginStore.AddTo(services: services, hooks: hooks);
        });
    }

    private static Task FailAsync()
    {
        throw new InvalidOperationException(message: TextOfTheError);
    }

    private static async Task ShouldEndTheTripAsync(HttpResponseMessage answer)
    {
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        string body = await answer.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        body.ShouldBeEmpty();
    }

    private static void ShouldHoldOneErrorWithTheTypeOnly(IReadOnlyList<LoggedEntry> entries)
    {
        LoggedEntry error = entries.Where(predicate: entry => entry.Level >= LogLevel.Error).ShouldHaveSingleItem();
        error.Category.ShouldBe(expected: ErrorCategory);
        error.EventId.ShouldBe(expected: CallbackFailedEventId);
        error.Text.ShouldContain(expected: "System.InvalidOperationException");
        var text = new LoggedSecret(name: "the text of the exception", value: TextOfTheError);
        entries.Where(predicate: entry => entry.Holds(secret: text))
                .Select(selector: entry => entry.Describe())
                .ShouldBeEmpty();
    }
}
