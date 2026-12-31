using System;
using System.Collections.Generic;
using System.Globalization;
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
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;
using StoredAccountStore = ResumeConstructor.Core.DAL.Accounts.AccountStore;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the language route, the first route that needs a session, on the real host. A signed-in caller
/// stores a language code for the account and gets 204; the session answer and the next e-mail use it. A text
/// that is not shaped like a language code gets 400 with a field error on <c>language</c>. A call without a
/// session, with a cookie that cannot be read, or with the cookie of an account that is gone gets 401 as a
/// problem body with the code <c>NotSignedIn</c>, and never a redirect: every answer of this class is checked
/// for a <c>Location</c> header and for a status of the 300 range. The request header check comes before the
/// session is looked at. A write that the store refuses is a 500 and ends no session.
/// </summary>
public sealed class LanguageTests
{
    /// <summary>
    /// A signed-in caller who sends a language code gets 204 with no body, and the session answer then shows
    /// that code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_SignedIn_Returns204AndTheSessionShowsIt()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PutLanguageAsync(client: client, language: Spanish);
        string? shown = await LanguageOfTheSessionAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        shown.ShouldBe(expected: Spanish);
    }

    /// <summary>
    /// A code of a language the product has no texts for, <c>fr</c>, is stored as given: the answer is 204 and
    /// the session answer shows it. The app decides what it shows for such a code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_LanguageWithoutTexts_IsStored()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PutLanguageAsync(client: client, language: French);
        string? shown = await LanguageOfTheSessionAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        shown.ShouldBe(expected: French);
    }

    /// <summary>
    /// A text that is not shaped like a language code gets 400 as a problem body with the code
    /// <c>ValidationFailed</c> and one field error <c>Invalid</c> on <c>language</c>, and nothing is stored: the
    /// session answer still shows the language of the sign-up.
    /// </summary>
    /// <param name="language">The text sent as the language code.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("english")]
    [InlineData("e")]
    [InlineData("en_US")]
    public async Task PutLanguage_BadCode_Returns400WithInvalidOnLanguage(string language)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PutLanguageAsync(client: client, language: language);
        string? shown = await LanguageOfTheSessionAsync(client: client);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "ValidationFailed");
        answer.FieldErrors().ShouldBe(expected: ["language:Invalid"]);
        shown.ShouldBe(expected: TestAccounts.Language);
    }

    /// <summary>
    /// A call without a session gets 401 as <c>application/problem+json</c> with the code <c>NotSignedIn</c> and
    /// a <c>traceId</c>. The answer has no <c>Location</c> header and its status is not in the 300 range: the
    /// service never sends a caller to a sign-in page.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_NoSession_Returns401NotSignedInAsProblemDetails()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PutLanguageAsync(client: client, language: Spanish);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.HeaderNames.Contains(value: LocationHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeFalse();
        ((int)answer.StatusCode).ShouldNotBeInRange(from: FirstRedirectStatus, to: LastRedirectStatus);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// A cookie <c>rc_session</c> with a random value, which no host ever issued, is no session: the call gets
    /// 401 as a problem body with the code <c>NotSignedIn</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_BrokenCookie_Returns401NotSignedIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient(
                options: new WebApplicationFactoryClientOptions { HandleCookies = false });

        Answer answer = await PutLanguageAsync(
                client: client,
                language: Spanish,
                cookieValue: Guid.NewGuid().ToString(format: "N"));

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// The cookie of a session whose account row was removed gets 401 as a problem body with the code
    /// <c>NotSignedIn</c>, and the answer deletes the cookie: one <c>Set-Cookie</c> header for
    /// <c>rc_session</c> with no value and an expiry in the past.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_AccountGone_Returns401AndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        await RemoveAccountAsync(factory: factory, accountId: accountId);

        Answer answer = await PutLanguageAsync(client: client, language: Spanish);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        ShouldDeleteTheSessionCookie(answer: answer);
    }

    /// <summary>
    /// The request header check comes before the session is looked at: a call without the header and without a
    /// session gets 400 with the code <c>RequestHeaderMissing</c>, not 401. The same call with the header gets
    /// 401, so the 400 is the answer of the header check.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient withTheHeader = factory.CreateClient();
        using HttpClient withoutTheHeader = factory.CreateClient();
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer refused = await PutLanguageAsync(client: withoutTheHeader, language: Spanish);
        Answer notSignedIn = await PutLanguageAsync(client: withTheHeader, language: Spanish);

        ShouldBeProblem(answer: refused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        ShouldBeProblem(answer: notSignedIn, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// The account port does not retry a write that loses to another write of the same account: it throws. The
    /// use case does not hide that. On a host whose account port refuses the write of the language, the call
    /// gets 500 as a problem body without a code and without the text of the failure, the answer sets no cookie,
    /// and the caller is still signed in with the language the account had: a refused write is neither reported
    /// as stored nor taken for an account that is gone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_StoreRefusesTheWrite_Returns500AndKeepsTheSession()
    {
        await using var factory = new ResumeApiFactory(testServices: UseAStoreThatRefusesTheLanguage);
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PutLanguageAsync(client: client, language: Spanish);
        string? shown = await LanguageOfTheSessionAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Body().ContainsKey(propertyName: "code").ShouldBeFalse();
        TextOf(node: answer.Body()["traceId"]).ShouldNotBeNullOrWhiteSpace();
        answer.Text.ShouldNotContain(expected: RefusalText);
        answer.SetCookies.ShouldBeEmpty();
        shown.ShouldBe(expected: TestAccounts.Language);
    }

    /// <summary>
    /// The next e-mail of the account uses the new language. The test first waits for the verification e-mail of
    /// its own sign-up, so the one pass of the mail worker that the sign-up started has read its rows. After the
    /// change to <c>es</c> it queues a reset e-mail through the account port, which signals nobody, so the row
    /// stays stored on a host whose poll time is one hour: the stored row of that account and kind has the
    /// language <c>es</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_SignedIn_TheNextMailUsesTheNewLanguage()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        CaughtMail.Message verification = await WaitForMailAsync(folder: factory.MailFolder);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PutLanguageAsync(client: client, language: Spanish);
        bool isQueued = await QueueResetMailAsync(factory: factory, accountId: accountId);
        OutboxMessage[] rows = await ResetRowsAsync(factory: factory, accountId: accountId);

        verification.Language.ShouldBe(expected: TestAccounts.Language);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        isQueued.ShouldBeTrue();
        rows.ShouldHaveSingleItem().Language.ShouldBe(expected: Spanish);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Spanish = "es";
    private const string French = "fr";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string LocationHeader = "Location";
    private const string ProblemMediaType = "application/problem+json";
    private const string LanguageMember = "language";
    private const int FirstRedirectStatus = 300;
    private const int LastRedirectStatus = 399;
    private const string RefusalText = "ConcurrencyFailure";
    private const int MailWaitSeconds = 10;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: answer.Body()["code"]).ShouldBe(expected: code);
        TextOf(node: answer.Body()["traceId"]).ShouldNotBeNullOrWhiteSpace();
        answer.Body().ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    private static void ShouldDeleteTheSessionCookie(Answer answer)
    {
        string[] parts = answer.SetCookies.ShouldHaveSingleItem().Split(
                separator: ';',
                options: StringSplitOptions.TrimEntries);
        parts[0].ShouldBe(expected: $"{CookieName}=");
        string expires = parts
                .Where(predicate: part => part.StartsWith(
                        value: "expires=",
                        comparisonType: StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem();
        var expiry = DateTimeOffset.Parse(
                input: expires[(expires.IndexOf(value: '=', comparisonType: StringComparison.Ordinal) + 1)..],
                formatProvider: CultureInfo.InvariantCulture,
                styles: DateTimeStyles.AssumeUniversal);
        expiry.ShouldBeLessThan(expected: TimeProvider.System.GetUtcNow());
    }

    private static void UseAStoreThatRefusesTheLanguage(IServiceCollection services)
    {
        services.AddScoped<IAccountStore>(implementationFactory: provider => new RefusingStore(
                inner: ActivatorUtilities.CreateInstance<StoredAccountStore>(provider: provider)));
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static async Task<Answer> PutLanguageAsync(HttpClient client, string language, string? cookieValue = null)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Put, requestUri: ApiRoutes.AccountLanguage)
        {
            Content = JsonContent.Create(inputValue: new JsonObject { [LanguageMember] = language }),
        };
        if (cookieValue is not null)
        {
            request.Headers.Add(name: CookieHeader, value: $"{CookieName}={cookieValue}");
        }

        return await SendAsync(client: client, request: request);
    }

    private static async Task<string?> LanguageOfTheSessionAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        Answer answer = await SendAsync(client: client, request: request);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return TextOf(node: answer.Body()[LanguageMember]);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] headerNames =
        [
            .. response.Headers
                    .Select(selector: header => header.Key)
                    .Concat(second: response.Content.Headers.Select(selector: header => header.Key)),
        ];

        headerNames.Contains(value: LocationHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeFalse();
        ((int)response.StatusCode).ShouldNotBeInRange(from: FirstRedirectStatus, to: LastRedirectStatus);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: headerNames,
                setCookies: SetCookiesOf(response: response));
    }

    private static string[] SetCookiesOf(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
    }

    private static async Task<CaughtMail.Message> WaitForMailAsync(string folder)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        return await CaughtMail.WaitForAsync(folder: folder, recipient: Email, cancellationToken: bound.Token);
    }

    private static async Task<bool> QueueResetMailAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        return await accounts.QueueMailAsync(
                accountId: accountId,
                kind: MailKind.ResetPassword,
                minimumInterval: TimeSpan.Zero,
                cancellationToken: Token);
    }

    private static async Task<OutboxMessage[]> ResetRowsAsync(ResumeApiFactory factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<OutboxMessage>()
                .AsNoTracking()
                .Where(predicate: row => row.AccountId == accountId && row.Kind == MailKind.ResetPassword)
                .ToArrayAsync(cancellationToken: Token);
    }

    private static async Task RemoveAccountAsync(ResumeApiFactory factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        int removed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteDeleteAsync(cancellationToken: Token);
        removed.ShouldBe(expected: 1);
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            HeaderNames = headerNames;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> SetCookies { get; }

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

    private sealed class RefusingStore : IAccountStore
    {
        public RefusingStore(IAccountStore inner)
        {
            _inner = inner;
        }

        public Task<bool> CreateAsync(NewAccountDto account, CancellationToken cancellationToken)
        {
            return _inner.CreateAsync(account: account, cancellationToken: cancellationToken);
        }

        public Task<AccountDto?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return _inner.FindByEmailAsync(email: email, cancellationToken: cancellationToken);
        }

        public Task<AccountDto?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _inner.FindByIdAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        public Task<bool> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(message: RefusalText);
        }

        public Task<bool> QueueMailAsync(
                Guid accountId,
                MailKind kind,
                TimeSpan minimumInterval,
                CancellationToken cancellationToken)
        {
            return _inner.QueueMailAsync(
                    accountId: accountId,
                    kind: kind,
                    minimumInterval: minimumInterval,
                    cancellationToken: cancellationToken);
        }

        public Task<string?> CreateEmailVerificationTokenAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _inner.CreateEmailVerificationTokenAsync(
                    accountId: accountId,
                    cancellationToken: cancellationToken);
        }

        public Task<string?> CreatePasswordResetTokenAsync(Guid accountId, CancellationToken cancellationToken)
        {
            return _inner.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        private readonly IAccountStore _inner;
    }
}
