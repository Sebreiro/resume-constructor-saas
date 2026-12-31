using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the route that sends the verification e-mail again, on the real host. It answers 204 with no body
/// for every address that is shaped like one, so the answer tells nothing about the address: an account whose
/// address is not verified gets a new verification e-mail, and an address without an account and a verified
/// account get nothing. One account gets the e-mail at most once in the mail interval, and one client address
/// may ask only as often as its limit allows. That an e-mail was queued, or that none was, is proved by the
/// mail stamp of the account and the kind, which stays when the e-mail is sent, and never by a row of the queue,
/// which the mail worker may send and delete at any moment.
/// </summary>
public sealed class ResendVerificationTests
{
    /// <summary>
    /// For an account whose address is not verified the route answers 204 with no body, and a second
    /// verification e-mail is caught whose link verifies the address: the account then signs in. The mail
    /// interval of the test host is zero.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_UnverifiedAccount_Returns204AndSendsANewMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostResendAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 2);
        MailLink.Target link = MailLink.Parse(body: mails[1].Body);
        link.Path.ShouldBe(expected: VerifyEmailPage);
        (await PostVerifyAsync(client: client, link: link)).StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await TestAccounts.SignInAsync(client: client, email: Email);
    }

    /// <summary>
    /// For an address without an account the route answers 204 with no body and does nothing: on a host that
    /// made no account, the tables of the accounts, the mail stamps and the queue stay empty, and the mail
    /// folder holds no file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_UnknownAddress_Returns204AndSendsNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PostResendAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldBeEmpty();
        (await ReadAsync<AccountMailStamp>(services: factory.Services)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(services: factory.Services)).ShouldBeEmpty();
        FilesOf(folder: factory.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// For an account whose address is verified the route answers 204 with no body and queues nothing: the
    /// account has the one mail stamp of its sign-up, of the verification kind, with the time of the sign-up,
    /// and no stamp of the kind "you already have an account", which belongs to sign-up only.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_VerifiedAccount_Returns204AndSendsNothing()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostResendAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start);
    }

    /// <summary>
    /// The answer for an account that is not verified, for a verified account and for an address without an
    /// account is one answer: the same status, the same content length, no body and the same set of header
    /// names. So the route tells nobody whether an address has an account or whether it is verified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_ThreeKindsOfAddress_AnswerAlike()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: OtherEmail);

        Answer forUnverified = await PostResendAsync(client: client, email: Email);
        Answer forVerified = await PostResendAsync(client: client, email: OtherEmail);
        Answer forUnknown = await PostResendAsync(client: client, email: UnknownEmail);

        forUnknown.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        forUnknown.Text.ShouldBeEmpty();
        foreach (Answer forKnown in new[] { forUnverified, forVerified })
        {
            forKnown.StatusCode.ShouldBe(expected: forUnknown.StatusCode);
            forKnown.ContentLength.ShouldBe(expected: forUnknown.ContentLength);
            forKnown.Text.ShouldBe(expected: forUnknown.Text);
            forKnown.HeaderNames.ShouldBe(expected: forUnknown.HeaderNames);
        }
    }

    /// <summary>
    /// On a host whose mail interval is one minute, a request one second after the sign-up answers 204 and
    /// queues nothing: the mail stamp of the verification kind still holds the time of the sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_WithinTheMailInterval_Returns204AndSendsNothing()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "Account:MailInterval",
                value: "00:01:00");
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostResendAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start);
    }

    /// <summary>
    /// The address of an account, given in another letter case and with blanks around it, finds the account:
    /// the mail stamp of the verification kind moves to the time of the request, one second after the sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_AddressInAnotherLetterCaseWithSpaces_FindsTheAccount()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostResendAsync(client: client, email: $"  {EmailInAnotherCase} ");

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start + _oneSecond);
    }

    /// <summary>
    /// An empty address and a text that is not an address answer 400 as a problem body with the code
    /// <c>ValidationFailed</c> and one field error on <c>email</c>: <c>Required</c> for an empty address and
    /// <c>InvalidEmail</c> for any other text. Nothing is queued.
    /// </summary>
    /// <param name="email">The address of the request.</param>
    /// <param name="code">The code of the field error the answer must carry.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("", "Required")]
    [InlineData("   ", "Required")]
    [InlineData("plain", "InvalidEmail")]
    [InlineData("a@b", "InvalidEmail")]
    [InlineData("a b@c.io", "InvalidEmail")]
    [InlineData("a@@b.io", "InvalidEmail")]
    public async Task PostResend_EmptyOrMalformedAddress_Returns400OnEmail(string email, string code)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PostResendAsync(client: client, email: email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: answer.Body()["code"]).ShouldBe(expected: "ValidationFailed");
        answer.FieldErrors().ShouldBe(expected: [$"email:{code}"]);
        (await ReadAsync<AccountMailStamp>(services: factory.Services)).ShouldBeEmpty();
    }

    /// <summary>
    /// On a host whose limit of the route is one request, the second request answers 429 as
    /// <c>application/problem+json</c> with the code <c>RateLimited</c>, a <c>traceId</c> and a
    /// <c>Retry-After</c> header of whole seconds.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_OverTheClientLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "RateLimits:ResendVerification:PermitLimit",
                value: "1");
        using HttpClient client = factory.CreateClient();

        Answer first = await PostResendAsync(client: client, email: Email);
        Answer second = await PostResendAsync(client: client, email: Email);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        second.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: second.Body()["code"]).ShouldBe(expected: "RateLimited");
        TextOf(node: second.Body()["traceId"]).ShouldNotBeNullOrWhiteSpace();
        int.TryParse(
                s: second.RetryAfter.ShouldHaveSingleItem(),
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture,
                result: out int retryAfterSeconds).ShouldBeTrue();
        retryAfterSeconds.ShouldBeGreaterThan(expected: 0);
    }

    /// <summary>
    /// The link of the first verification e-mail still verifies the address after a second e-mail was sent: a
    /// newer e-mail does not end an older link within its lifetime.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResend_OlderLink_StillVerifies()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);
        clock.Advance(by: _oneSecond);
        Answer resend = await PostResendAsync(client: client, email: Email);
        resend.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 2);

        Answer answer = await PostVerifyAsync(client: client, link: MailLink.Parse(body: mails[0].Body));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await TestAccounts.SignInAsync(client: client, email: Email);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string EmailInAnotherCase = "ADA.Lovelace@Example.TEST";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string UnknownEmail = "nobody@example.test";
    private const string VerifyEmailPage = "/verify-email";
    private const string ProblemMediaType = "application/problem+json";
    private const string RetryAfterHeader = "Retry-After";
    private const int MailWaitSeconds = 30;

    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);
    private static readonly TimeSpan _mailPollInterval = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static readonly DateTimeOffset _start = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            offset: TimeSpan.Zero);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(TestClock clock)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static string[] FilesOf(string folder)
    {
        return Directory.Exists(path: folder) ? Directory.GetFileSystemEntries(path: folder) : [];
    }

    private static DateTimeOffset QueuedAt(AccountMailStamp[] stamps, MailKind kind)
    {
        return stamps.Single(predicate: stamp => stamp.Kind == kind).LastQueuedAt;
    }

    private static Task<Answer> PostResendAsync(HttpClient client, string email)
    {
        return PostAsync(
                client: client,
                route: ApiRoutes.AccountResendVerification,
                body: new JsonObject { ["email"] = email });
    }

    private static Task<Answer> PostVerifyAsync(HttpClient client, MailLink.Target link)
    {
        return PostAsync(
                client: client,
                route: ApiRoutes.AccountVerifyEmail,
                body: new JsonObject { ["accountId"] = link.AccountIdText, ["token"] = link.Token });
    }

    /// <summary>
    /// Waits until the folder holds the given number of e-mails for the address of the tests and reads them, in
    /// the sending order. The wait is bounded, so a missing e-mail fails the test and never hangs it.
    /// </summary>
    private static async Task<IReadOnlyList<CaughtMail.Message>> WaitForMailsAsync(string folder, int count)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        try
        {
            while (true)
            {
                CaughtMail.Message[] mails =
                [
                    .. CaughtMail.ReadAll(folder: folder).Where(predicate: mail => string.Equals(
                            a: mail.Recipient,
                            b: Email,
                            comparisonType: StringComparison.Ordinal)),
                ];
                if (mails.Length >= count)
                {
                    return mails;
                }

                await Task.Delay(delay: _mailPollInterval, cancellationToken: bound.Token);
            }
        }
        catch (OperationCanceledException exception) when (bound.IsCancellationRequested)
        {
            throw new TimeoutException(
                    message: $"The folder {folder} did not hold {count} e-mails for {Email} before the wait ended.",
                    innerException: exception);
        }
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(IServiceProvider services)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<Answer> PostAsync(HttpClient client, string route, JsonObject body)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: route,
                value: body,
                cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        IEnumerable<string> headerNames = response.Headers.Select(selector: header => header.Key)
                .Concat(second: response.Content.Headers.Select(selector: header => header.Key));
        bool hasRetryAfter = response.Headers.TryGetValues(
                name: RetryAfterHeader,
                values: out IEnumerable<string>? retryAfter);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                contentLength: response.Content.Headers.ContentLength,
                headerNames: [.. headerNames.Order(comparer: StringComparer.OrdinalIgnoreCase)],
                retryAfter: hasRetryAfter && retryAfter is not null ? [.. retryAfter] : [],
                text: text);
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                long? contentLength,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> retryAfter,
                string text)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            ContentLength = contentLength;
            HeaderNames = headerNames;
            RetryAfter = retryAfter;
            Text = text;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal long? ContentLength { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> RetryAfter { get; }

        internal string Text { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }

        internal string[] FieldErrors()
        {
            IEnumerable<JsonObject> items = Body()["errors"] is JsonArray array ? array.OfType<JsonObject>() : [];
            return [.. items.Select(selector: item => $"{TextOf(node: item["field"])}:{TextOf(node: item["code"])}")];
        }
    }
}
