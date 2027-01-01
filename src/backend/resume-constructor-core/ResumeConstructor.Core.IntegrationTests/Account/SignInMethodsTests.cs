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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the route that tells which ways to sign in an account has, on the real host. A signed-in caller
/// gets 200 with exactly two values: whether the account has a password and whether it has a Google link. The
/// answer may not be stored by a cache. A call without a session, or with the session of an account that is
/// gone, gets 401 as a problem body with the code <c>NotSignedIn</c>. The session answer of an account that has
/// both ways in still holds the three members it always held, and names no way in.
/// </summary>
public sealed class SignInMethodsTests
{
    /// <summary>
    /// An account that signed up with an e-mail address and a password has a password and no Google link: the
    /// answer is 200 with exactly the members <c>hasPassword</c>, true, and <c>hasGoogle</c>, false.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_PasswordAccount_AnswersPasswordOnly()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);

        Answer answer = await GetMethodsAsync(client: client);

        ShouldTellTheWaysIn(answer: answer, hasPassword: true, hasGoogle: false);
    }

    /// <summary>
    /// An account that was made by a sign-up with Google has a Google link and no password: the answer is 200
    /// with <c>hasPassword</c>, false, and <c>hasGoogle</c>, true.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_GoogleAccount_AnswersGoogleOnly()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer answer = await GetMethodsAsync(client: client);

        ShouldTellTheWaysIn(answer: answer, hasPassword: false, hasGoogle: true);
    }

    /// <summary>
    /// After an account with a Google link added a password, the answer names both ways in. The browser that
    /// added the password asks with the session cookie it got back, so it is still signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_AfterAPasswordIsAdded_AnswersBoth()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer added = await SetPasswordAsync(client: client);
        Answer answer = await GetMethodsAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldTellTheWaysIn(answer: answer, hasPassword: true, hasGoogle: true);
    }

    /// <summary>
    /// A call without a session gets 401 as <c>application/problem+json</c> with the code <c>NotSignedIn</c>
    /// and a <c>traceId</c>, and sets no cookie. It is never a redirect.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_WithoutASession_Returns401NotSignedIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);

        Answer answer = await GetMethodsAsync(client: client);

        ShouldBeNotSignedIn(answer: answer);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The cookie of a session whose account row was removed gets 401 as a problem body with the code
    /// <c>NotSignedIn</c>, and the answer deletes the cookie: the session is ended.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_AccountGone_Returns401AndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        await RemoveAccountAsync(factory: factory, accountId: accountId);

        Answer answer = await GetMethodsAsync(client: client);

        ShouldBeNotSignedIn(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
    }

    /// <summary>
    /// The answer may not be stored by a cache: its <c>Cache-Control</c> header holds <c>no-store</c>, as the
    /// header of the session answer does.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethods_Answer_IsNotStored()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer answer = await GetMethodsAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.IsNoStore.ShouldBeTrue();
    }

    /// <summary>
    /// The session answer does not change with the ways in. For an account that has a Google link and a
    /// password it holds exactly the members <c>state</c>, <c>email</c> and <c>language</c>, and no member that
    /// names a way in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_OfAnAccountOfThisPhase_HasTheMembersOfPhase2()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        Answer added = await SetPasswordAsync(client: client);

        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        Answer session = await SendAsync(client: client, request: request);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        session.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        session.MemberNames().ShouldBe(expected: _sessionMembers);
        session.Body()["state"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "SignedIn");
        session.Body()["email"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: Email);
        session.Body()["language"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: TestAccounts.Language);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada";
    private const string NewPassword = "Another-Password-No-002";
    private const string NewPasswordMember = "newPassword";
    private const string HasPasswordMember = "hasPassword";
    private const string HasGoogleMember = "hasGoogle";
    private const string CookieName = "rc_session";
    private const string SetCookieHeader = "Set-Cookie";
    private const string LocationHeader = "Location";
    private const string NoStore = "no-store";
    private const string ExpiresAttribute = "expires=";
    private const string JsonMediaType = "application/json";
    private const string ProblemMediaType = "application/problem+json";
    private const int FirstRedirectStatus = 300;
    private const int LastRedirectStatus = 399;

    private static readonly string[] _methodMembers = [HasPasswordMember, HasGoogleMember];
    private static readonly string[] _sessionMembers = ["state", "email", "language"];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldTellTheWaysIn(Answer answer, bool hasPassword, bool hasGoogle)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.MediaType.ShouldBe(expected: JsonMediaType);
        answer.MemberNames().ShouldBe(expected: _methodMembers, ignoreOrder: true);
        answer.Body()[HasPasswordMember].ShouldNotBeNull().GetValue<bool>().ShouldBe(expected: hasPassword);
        answer.Body()[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBe(expected: hasGoogle);
    }

    private static void ShouldBeNotSignedIn(Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Body()["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "NotSignedIn");
        answer.Body()["traceId"].ShouldNotBeNull().GetValue<string>().ShouldNotBeNullOrWhiteSpace();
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
                        value: ExpiresAttribute,
                        comparisonType: StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem();
        var expiry = DateTimeOffset.Parse(
                input: expires[ExpiresAttribute.Length..],
                formatProvider: CultureInfo.InvariantCulture,
                styles: DateTimeStyles.AssumeUniversal);
        expiry.ShouldBeLessThan(expected: TimeProvider.System.GetUtcNow());
    }

    private static async Task SignInWithGoogleAsync(ResumeApiFactory factory, HttpClient client)
    {
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: factory, email: Email, subject: Subject);
        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject);

        GoogleFlow.Sets(response: callback, name: GoogleFlow.SessionCookie).ShouldBeTrue();
    }

    private static async Task<Answer> GetMethodsAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(
                method: HttpMethod.Get,
                requestUri: ApiRoutes.AccountSignInMethods);
        return await SendAsync(client: client, request: request);
    }

    private static async Task<Answer> SetPasswordAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSetPassword)
        {
            Content = JsonContent.Create(inputValue: new JsonObject { [NewPasswordMember] = NewPassword }),
        };
        return await SendAsync(client: client, request: request);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] setCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? values)
                ? [.. values]
                : [];

        response.Headers.Contains(name: LocationHeader).ShouldBeFalse();
        ((int)response.StatusCode).ShouldNotBeInRange(from: FirstRedirectStatus, to: LastRedirectStatus);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                isNoStore: response.Headers.CacheControl is { NoStore: true },
                setCookies: setCookies);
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
                bool isNoStore,
                IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            IsNoStore = isNoStore;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal bool IsNoStore { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key)];
        }
    }
}
