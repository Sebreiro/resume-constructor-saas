using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the session route and the sign-out route on the real host. The session route always answers 200:
/// with the state <c>SignedIn</c>, the e-mail address and the language for a valid session, and with the state
/// <c>SignedOut</c> and no other member otherwise. A cookie that is broken, or whose account is gone, reads as
/// signed out and is deleted, and the two answers do not differ. No answer may be stored by a cache. Sign-out
/// always answers 204 and deletes the session cookie of the browser that calls it, and of no other browser. No
/// answer of the two routes is a redirect: every answer of this class is checked for it.
/// </summary>
public sealed class SessionTests
{
    /// <summary>
    /// A request without a cookie answers 200 with a JSON body whose only member is <c>state</c>, with the value
    /// <c>SignedOut</c>, and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_NoCookie_Returns200SignedOutWithoutOtherMembers()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await GetSessionAsync(client: client);

        ShouldBeSignedOut(answer: answer);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// After a sign-in the session answers 200 with exactly the members <c>state</c>, <c>email</c> and
    /// <c>language</c>: the state <c>SignedIn</c>, the address of the account and its language. The answer holds
    /// no id of the account and no security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_AfterSignIn_Returns200SignedInWithAddressAndLanguage()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await GetSessionAsync(client: client);

        ShouldBeSignedIn(answer: answer, email: Email, language: TestAccounts.Language);
    }

    /// <summary>
    /// A cookie <c>rc_session</c> with a random value, which no host ever issued, answers 200 with the state
    /// <c>SignedOut</c> and no other member, and the answer deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_BrokenCookie_Returns200SignedOut()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutCookies(factory: factory);

        Answer answer = await GetSessionAsync(client: client, cookieValue: RandomCookieValue());

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
    }

    /// <summary>
    /// The cookie of a session whose account row was removed answers 200 with the state <c>SignedOut</c> and no
    /// other member, and the answer deletes the cookie: the next call of the same browser carries no cookie and
    /// gets none back.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_AccountGone_Returns200SignedOutAndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        await RemoveAccountAsync(factory: factory, accountId: accountId);

        Answer answer = await GetSessionAsync(client: client);
        Answer next = await GetSessionAsync(client: client);

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
        ShouldBeSignedOut(answer: next);
        next.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// A signed-out visitor does not learn from the answer whether a cookie was once valid: the cookie of a
    /// session whose account is gone and a cookie with a random value get the same status, the same media type,
    /// the same body and the same set of answer header names.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_CookieOfARemovedAccountAndBrokenCookie_AnswerAlike()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutCookies(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string onceValid = await SignInAndReadTheCookieAsync(client: client);
        await RemoveAccountAsync(factory: factory, accountId: accountId);

        Answer gone = await GetSessionAsync(client: client, cookieValue: onceValid);
        Answer broken = await GetSessionAsync(client: client, cookieValue: RandomCookieValue());

        ShouldBeSignedOut(answer: gone);
        broken.StatusCode.ShouldBe(expected: gone.StatusCode);
        broken.MediaType.ShouldBe(expected: gone.MediaType);
        broken.Text.ShouldBe(expected: gone.Text);
        broken.HeaderNames.ShouldBe(expected: gone.HeaderNames);
    }

    /// <summary>
    /// The session answer may not be stored by a cache in either state: signed out and signed in, its
    /// <c>Cache-Control</c> header holds <c>no-store</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_AnyState_IsNotCacheable()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer signedOut = await GetSessionAsync(client: client);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        Answer signedIn = await GetSessionAsync(client: client);

        ShouldBeSignedOut(answer: signedOut);
        signedOut.IsNoStore.ShouldBeTrue();
        ShouldBeSignedIn(answer: signedIn, email: Email, language: TestAccounts.Language);
        signedIn.IsNoStore.ShouldBeTrue();
    }

    /// <summary>
    /// Sign-out of a signed-in browser answers 204 with no body and one <c>Set-Cookie</c> header that deletes
    /// <c>rc_session</c>: no value and an expiry in the past. The session then reads as signed out.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignOut_SignedIn_Returns204AndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await PostSignOutAsync(client: client);
        Answer session = await GetSessionAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        ShouldDeleteTheSessionCookie(answer: answer);
        ShouldBeSignedOut(answer: session);
    }

    /// <summary>Sign-out needs no session: a visitor without a cookie gets 204 with no body too.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignOut_NoSession_Returns204()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        Answer answer = await PostSignOutAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
    }

    /// <summary>
    /// A sign-out without the request header, as a form of another site would send it, answers 400 as a problem
    /// body with the code <c>RequestHeaderMissing</c>, sets no cookie and ends no session: the browser is still
    /// signed in afterwards. The same call with the header answers 204.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignOut_WithoutTheRequestHeader_Returns400()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer refused = await PostSignOutAsync(client: client, withTheHeader: false);
        Answer session = await GetSessionAsync(client: client);
        Answer accepted = await PostSignOutAsync(client: client);

        refused.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        refused.MediaType.ShouldBe(expected: ProblemMediaType);
        refused.Member(name: "code").ShouldBe(expected: "RequestHeaderMissing");
        refused.SetCookies.ShouldBeEmpty();
        ShouldBeSignedIn(answer: session, email: Email, language: TestAccounts.Language);
        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Sign-out ends the session of the browser that calls it and no other: of two clients signed in to one
    /// account, the one that signs out reads as signed out and the other still reads as signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignOut_OneClient_LeavesTheOtherClientSignedIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient first = factory.CreateClient();
        using HttpClient second = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: first, email: Email);
        await TestAccounts.SignInAsync(client: first, email: Email);
        await TestAccounts.SignInAsync(client: second, email: Email);

        Answer signOut = await PostSignOutAsync(client: first);
        Answer sessionOfFirst = await GetSessionAsync(client: first);
        Answer sessionOfSecond = await GetSessionAsync(client: second);

        signOut.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeSignedOut(answer: sessionOfFirst);
        ShouldBeSignedIn(answer: sessionOfSecond, email: Email, language: TestAccounts.Language);
    }

    /// <summary>
    /// The session use case tells whether a security stamp is still the stamp of an account: the stored stamp of
    /// the account answers true, any other stamp answers false, and an id without an account answers false. The
    /// test project does not reference the ports of the application layer, so the use case is found by its name.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task IsStampCurrentAsync_SameAndOtherStamp_AnswersTrueAndFalse()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string stamp = await ReadStampAsync(factory: factory, accountId: accountId);
        IServiceProvider services = factory.Services;

        bool same = await IsStampCurrentAsync(services: services, accountId: accountId, stamp: stamp);
        bool other = await IsStampCurrentAsync(services: services, accountId: accountId, stamp: OtherStamp);
        bool unknown = await IsStampCurrentAsync(services: services, accountId: Guid.NewGuid(), stamp: stamp);

        stamp.ShouldNotBeNullOrWhiteSpace();
        same.ShouldBeTrue();
        other.ShouldBeFalse();
        unknown.ShouldBeFalse();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string LocationHeader = "Location";
    private const string JsonMediaType = "application/json";
    private const string ProblemMediaType = "application/problem+json";
    private const string OtherStamp = "another-stamp";
    private const string PortAssembly = "ResumeConstructor.Core.Application.Abstractions";
    private const string PortTypeName = PortAssembly + ".Account.ISessionService";
    private const string StampMethodName = "IsStampCurrentAsync";
    private const int FirstRedirectStatus = 300;
    private const int FirstClientErrorStatus = 400;

    private static readonly string[] _signedOutMembers = ["state"];
    private static readonly string[] _signedInMembers = ["email", "language", "state"];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static HttpClient CreateClientWithoutCookies(ResumeApiFactory factory)
    {
        return factory.CreateClient(options: new WebApplicationFactoryClientOptions { HandleCookies = false });
    }

    private static string RandomCookieValue()
    {
        return Guid.NewGuid().ToString(format: "N");
    }

    private static void ShouldBeSignedOut(Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.MediaType.ShouldBe(expected: JsonMediaType);
        answer.MemberNames().ShouldBe(expected: _signedOutMembers);
        answer.Member(name: "state").ShouldBe(expected: "SignedOut");
    }

    private static void ShouldBeSignedIn(Answer answer, string email, string language)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.MediaType.ShouldBe(expected: JsonMediaType);
        answer.MemberNames().ShouldBe(expected: _signedInMembers);
        answer.Member(name: "state").ShouldBe(expected: "SignedIn");
        answer.Member(name: "email").ShouldBe(expected: email);
        answer.Member(name: "language").ShouldBe(expected: language);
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

    private static async Task<Answer> GetSessionAsync(HttpClient client, string? cookieValue = null)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        if (cookieValue is not null)
        {
            request.Headers.Add(name: CookieHeader, value: $"{CookieName}={cookieValue}");
        }

        return await SendAsync(client: client, request: request);
    }

    private static async Task<Answer> PostSignOutAsync(HttpClient client, bool withTheHeader = true)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignOut);
        if (!withTheHeader)
        {
            client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();
        }

        try
        {
            return await SendAsync(client: client, request: request);
        }
        finally
        {
            if (!withTheHeader)
            {
                client.DefaultRequestHeaders.Add(name: ApiHeaders.Request, value: ApiHeaders.RequestValue);
            }
        }
    }

    private static async Task<string> SignInAndReadTheCookieAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignIn)
        {
            Content = JsonContent.Create(
                    inputValue: new SignInRequestDto(email: Email, password: TestAccounts.Password)),
        };

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        string pair = answer.SetCookies.ShouldHaveSingleItem().Split(separator: ';')[0];
        pair.ShouldStartWith(expected: $"{CookieName}=");
        string value = pair[(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] headerNames =
        [
            .. response.Headers
                    .Select(selector: header => header.Key)
                    .Concat(second: response.Content.Headers.Select(selector: header => header.Key))
                    .Order(comparer: StringComparer.OrdinalIgnoreCase),
        ];

        headerNames.Contains(value: LocationHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeFalse();
        ((int)response.StatusCode is >= FirstRedirectStatus and < FirstClientErrorStatus).ShouldBeFalse();
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: headerNames,
                setCookies: SetCookiesOf(response: response),
                isNoStore: response.Headers.CacheControl is { NoStore: true });
    }

    private static string[] SetCookiesOf(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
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

    private static async Task<string> ReadStampAsync(ResumeApiFactory factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        StoredAccount account = await context.Set<StoredAccount>().AsNoTracking().SingleAsync(
                predicate: stored => stored.Id == accountId,
                cancellationToken: Token);
        return account.SecurityStamp.ShouldNotBeNull();
    }

    private static async Task<bool> IsStampCurrentAsync(IServiceProvider services, Guid accountId, string stamp)
    {
        Type port = Assembly.Load(assemblyString: PortAssembly)
                .GetType(name: PortTypeName, throwOnError: false)
                .ShouldNotBeNull(customMessage: $"The application layer has no port {PortTypeName}.");
        MethodInfo method = port.GetMethod(name: StampMethodName)
                .ShouldNotBeNull(customMessage: $"The port {PortTypeName} has no method {StampMethodName}.");
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        object service = scope.ServiceProvider.GetRequiredService(serviceType: port);
        object? running = method.Invoke(obj: service, parameters: [accountId, stamp, Token]);
        return await running.ShouldBeAssignableTo<Task<bool>>().ShouldNotBeNull();
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> setCookies,
                bool isNoStore)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            HeaderNames = headerNames;
            SetCookies = setCookies;
            IsNoStore = isNoStore;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal bool IsNoStore { get; }

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key).Order(comparer: StringComparer.Ordinal)];
        }

        internal string? Member(string name)
        {
            return Body()[name]?.GetValue<string>();
        }

        private JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }
    }
}
