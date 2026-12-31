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
/// Proofs of the route a user who forgot the password asks for a reset link, on the real host. It answers 204
/// with no body for every address that is shaped like one, so the answer tells nothing about the address: an
/// account, verified or not, gets an e-mail with one link to the reset page, and an address without an account
/// gets nothing. One account gets the e-mail at most once in the mail interval, and one client address may ask
/// only as often as its limit allows. That an e-mail was queued, or that none was, is proved by the mail stamp
/// of the account and the kind, which stays when the e-mail is sent, and never by a row of the queue, which the
/// mail worker may send and delete at any moment.
/// </summary>
public sealed class ForgotPasswordTests
{
    /// <summary>
    /// For an account whose address is verified the route answers 204 with no body, and an e-mail is caught
    /// with the subject of the reset e-mail and one link: to the page <c>/reset-password</c>, with the id of the
    /// account and a token that stands in the fragment of an address as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_VerifiedAccount_Returns204AndSendsAResetMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        _ = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostForgotAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 2);
        mails[1].Subject.ShouldBe(expected: ResetSubject);
        MailLink.Target link = MailLink.Parse(body: mails[1].Body);
        link.Path.ShouldBe(expected: ResetPasswordPage);
        link.AccountId.ShouldBe(expected: accountId);
        link.Token.ShouldMatch(regexPattern: "^[A-Za-z0-9_-]+$");
    }

    /// <summary>
    /// An account whose address is not verified gets the reset e-mail too: the link proves control of the
    /// mailbox, so the route does not ask for a verified address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_UnverifiedAccount_AlsoSendsAResetMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostForgotAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 2);
        mails[1].Subject.ShouldBe(expected: ResetSubject);
        MailLink.Parse(body: mails[1].Body).Path.ShouldBe(expected: ResetPasswordPage);
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(services: factory.Services);
        accounts.ShouldHaveSingleItem().EmailConfirmed.ShouldBeFalse();
    }

    /// <summary>
    /// For an address without an account the route answers 204 with no body and does nothing: on a host that
    /// made no account, the tables of the accounts, the mail stamps and the queue stay empty, and the mail
    /// folder holds no file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_UnknownAddress_Returns204AndSendsNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PostForgotAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldBeEmpty();
        (await ReadAsync<AccountMailStamp>(services: factory.Services)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(services: factory.Services)).ShouldBeEmpty();
        FilesOf(folder: factory.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// The answer for a verified account, for an account that is not verified and for an address without an
    /// account is one answer: the same status, the same content length, no body and the same set of header
    /// names. So the route tells nobody whether an address has an account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_KnownAndUnknownAddress_AnswerAlike()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: OtherEmail);

        Answer forUnverified = await PostForgotAsync(client: client, email: Email);
        Answer forVerified = await PostForgotAsync(client: client, email: OtherEmail);
        Answer forUnknown = await PostForgotAsync(client: client, email: UnknownEmail);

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
    /// On a host whose mail interval is one minute, a second request one second after the first answers 204
    /// like the first and queues nothing: the mail stamp of the reset kind still holds the time of the first
    /// request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_WithinTheMailInterval_Returns204AndSendsNothing()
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
        Answer first = await PostForgotAsync(client: client, email: Email);
        clock.Advance(by: _oneSecond);

        Answer second = await PostForgotAsync(client: client, email: Email);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.Text.ShouldBeEmpty();
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.Length.ShouldBe(expected: 2);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start);
        QueuedAt(stamps: stamps, kind: MailKind.ResetPassword).ShouldBe(expected: _start + _oneSecond);
    }

    /// <summary>
    /// An account that signed up in Spanish gets the Spanish subject and body of the reset e-mail, with the
    /// link to the reset page.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_AccountInSpanish_SendsTheSpanishText()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = factory.CreateClient();
        Answer signUp = await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignUp,
                body: SignUpBody(language: Spanish));
        signUp.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        _ = await WaitForMailsAsync(folder: factory.MailFolder, count: 1);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostForgotAsync(client: client, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        IReadOnlyList<CaughtMail.Message> mails = await WaitForMailsAsync(folder: factory.MailFolder, count: 2);
        mails[1].Language.ShouldBe(expected: Spanish);
        mails[1].Subject.ShouldBe(expected: SpanishResetSubject);
        mails[1].Body.ShouldStartWith(expected: SpanishResetStart, caseSensitivity: Case.Sensitive);
        MailLink.Parse(body: mails[1].Body).Path.ShouldBe(expected: ResetPasswordPage);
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
    public async Task PostForgot_EmptyOrMalformedAddress_Returns400OnEmail(string email, string code)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PostForgotAsync(client: client, email: email);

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
    public async Task PostForgot_OverTheClientLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "RateLimits:ForgotPassword:PermitLimit",
                value: "1");
        using HttpClient client = factory.CreateClient();

        Answer first = await PostForgotAsync(client: client, email: Email);
        Answer second = await PostForgotAsync(client: client, email: Email);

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
    /// A request for the address of an account, sent without the request header of the app, answers 400 with
    /// the code <c>RequestHeaderMissing</c>, and no reset e-mail is queued: the account keeps the one mail
    /// stamp of its sign-up. The header check comes before the route.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgot_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        using HttpClient withoutTheHeader = factory.CreateClient();
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer answer = await PostForgotAsync(client: withoutTheHeader, email: Email);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: answer.Body()["code"]).ShouldBe(expected: "RequestHeaderMissing");
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string UnknownEmail = "nobody@example.test";
    private const string ResetPasswordPage = "/reset-password";
    private const string ResetSubject = "Set a new password";
    private const string Spanish = "es";
    private const string SpanishResetSubject = "Crea una nueva contraseña";
    private const string SpanishResetStart = "Abre este enlace para crear una nueva contraseña";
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

    private static JsonObject SignUpBody(string language)
    {
        return new JsonObject
        {
            ["email"] = Email,
            ["password"] = TestAccounts.Password,
            ["acceptsDocuments"] = true,
            ["termsVersion"] = TestAccounts.DocumentVersion,
            ["privacyVersion"] = TestAccounts.DocumentVersion,
            ["language"] = language,
        };
    }

    private static Task<Answer> PostForgotAsync(HttpClient client, string email)
    {
        return PostAsync(
                client: client,
                route: ApiRoutes.AccountForgotPassword,
                body: new JsonObject { ["email"] = email });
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
