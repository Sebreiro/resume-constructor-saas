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
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the password as a way into an account, on the real host: the route that gives a password to a
/// signed-in account that has none. The account is read from the session alone, and the body holds the new
/// password and nothing else: no address and no present password. A password is added only while the account
/// has none, under the length rule of a sign-up, and is stored as it was typed. An account that has a password
/// is refused with a code of its own and keeps its password, so a session can never replace a password. Every
/// refusal stores nothing and sets no cookie. The route is limited per client address, and no change queues or
/// sends an e-mail. No answer is a redirect: every answer of this class is checked for it.
/// </summary>
public sealed class PasswordWayInTests
{
    /// <summary>
    /// A signed-in account that has only a Google link adds a password: the answer is 204 with no body, the
    /// account then has a password hash, and another browser signs in with the address and that password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_GoogleAccount_Returns204AndThePasswordSignsIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer answer = await SetPasswordAsync(client: client, password: NewPassword);
        Answer signIn = await SignInWithPasswordAsync(client: other, password: NewPassword);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        (await ReadAccountAsync(factory: factory)).PasswordHash.ShouldNotBeNullOrWhiteSpace();
        signIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// An account that has a password cannot get another one through its session: the answer is 409 as a
    /// problem body with the code <c>PasswordAlreadySet</c>, it sets no cookie, and the stored password hash
    /// and security stamp are the ones the account had. The earlier password still signs in, and the password
    /// of the request does not.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_AccountWithAPassword_Returns409PasswordAlreadySet()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory);

        Answer answer = await SetPasswordAsync(client: client, password: NewPassword);
        Answer withTheNew = await SignInWithPasswordAsync(client: other, password: NewPassword);
        Answer withTheEarlier = await SignInWithPasswordAsync(client: other, password: TestAccounts.Password);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Conflict, code: "PasswordAlreadySet");
        answer.SetCookies.ShouldBeEmpty();
        ShouldBeUnchanged(after: await ReadAccountAsync(factory: factory), before: before);
        ShouldBeProblem(answer: withTheNew, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        withTheEarlier.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A new password that breaks the length rule of a sign-up, 12 to 128 characters, gets 400 as a problem
    /// body with the code <c>ValidationFailed</c> and one field error on <c>newPassword</c>: <c>Required</c>
    /// for an empty one, <c>TooShort</c> with the limit 12 for 11 characters and <c>TooLong</c> with the limit
    /// 128 for 129 characters. Nothing is stored: the account has no password hash and the security stamp it
    /// had, and the answer sets no cookie.
    /// </summary>
    /// <param name="length">The number of characters of the new password.</param>
    /// <param name="fieldError">The field error of the answer: the field, the code and the limit.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0, "newPassword:Required:")]
    [InlineData(11, "newPassword:TooShort:12")]
    [InlineData(129, "newPassword:TooLong:128")]
    public async Task PostSetPassword_BrokenLength_Returns400WithTheFieldError(int length, string fieldError)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        StoredAccount before = await ReadAccountAsync(factory: factory);

        Answer answer = await SetPasswordAsync(client: client, password: new string(c: 'p', count: length));

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "ValidationFailed");
        answer.FieldErrors().ShouldBe(expected: [fieldError]);
        answer.SetCookies.ShouldBeEmpty();
        StoredAccount after = await ReadAccountAsync(factory: factory);
        after.PasswordHash.ShouldBeNull();
        ShouldBeUnchanged(after: after, before: before);
    }

    /// <summary>
    /// A password with spaces at its ends is stored as it was typed, as the reset route stores it: the password
    /// with its spaces signs in, and the same text without them does not.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_PasswordWithSpacesAtItsEnds_IsStoredAsTyped()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer answer = await SetPasswordAsync(client: client, password: PasswordWithSpaces);
        Answer trimmed = await SignInWithPasswordAsync(client: other, password: PasswordWithSpaces.Trim());
        Answer asTyped = await SignInWithPasswordAsync(client: other, password: PasswordWithSpaces);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: trimmed, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        asTyped.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A call without a session gets 401 as a problem body with the code <c>NotSignedIn</c> and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_WithoutASession_Returns401NotSignedIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);

        Answer answer = await SetPasswordAsync(client: client, password: NewPassword);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The session of an account whose row was removed is ended: the call gets 401 as a problem body with the
    /// code <c>NotSignedIn</c>, and the answer deletes the session cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_AccountGone_Returns401AndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        await RemoveAccountAsync(factory: factory);

        Answer answer = await SetPasswordAsync(client: client, password: NewPassword);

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
    public async Task PostSetPassword_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient withTheHeader = GoogleFlow.CreateClient(factory: factory);
        using HttpClient withoutTheHeader = GoogleFlow.CreateClient(factory: factory);
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer refused = await SetPasswordAsync(client: withoutTheHeader, password: NewPassword);
        Answer notSignedIn = await SetPasswordAsync(client: withTheHeader, password: NewPassword);

        ShouldBeProblem(answer: refused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        ShouldBeProblem(answer: notSignedIn, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// The route is under the limit of the route that uses a reset link, per client address, because it costs
    /// one password hash. On a host where that number is two requests, the first request adds the password, the
    /// second is answered by the route, and the third gets 429 as a problem body with the code
    /// <c>RateLimited</c> and a <c>Retry-After</c> header. The two routes take one limit and count together:
    /// the use of a reset link by the same client is then over the limit too.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_OverTheLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(
                        key: "RateLimits:ForgotPassword:PermitLimit",
                        value: "2"));
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer first = await SetPasswordAsync(client: client, password: NewPassword);
        Answer second = await SetPasswordAsync(client: client, password: NewPassword);
        Answer third = await SetPasswordAsync(client: client, password: NewPassword);
        Answer reset = await UseAResetLinkAsync(client: client);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: second, statusCode: HttpStatusCode.Conflict, code: "PasswordAlreadySet");
        ShouldBeProblem(answer: third, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        third.HeaderNames.Contains(value: RetryAfterHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeTrue();
        ShouldBeProblem(answer: reset, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
    }

    /// <summary>
    /// Adding a password sends no notice: after the change the host stores no mail stamp and no row of the
    /// e-mail queue, and its mail folder holds no e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_Done_QueuesNoMail()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer answer = await SetPasswordAsync(client: client, password: NewPassword);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldHaveNoMailAsync(factory: factory);
    }

    /// <summary>
    /// An account that has a password and a Google link removes the password: the answer is 204 with no body,
    /// and the account has no password hash. A sign-in with the removed password is then answered exactly as a
    /// sign-in with a wrong password was before: the same status, code, media type, body apart from the trace
    /// id, and answer headers. The sign-in with Google still opens the account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_AccountWithBothWays_Returns204AndThePasswordNoLongerSignsIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        Answer added = await SetPasswordAsync(client: client, password: NewPassword);
        Answer wrong = await SignInWithPasswordAsync(client: other, password: WrongPassword);

        Answer answer = await RemovePasswordAsync(client: client);
        Answer removed = await SignInWithPasswordAsync(client: other, password: NewPassword);
        await GoogleSignInAsync(client: other);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        (await ReadAccountAsync(factory: factory)).PasswordHash.ShouldBeNull();
        ShouldBeProblem(answer: wrong, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        removed.StatusCode.ShouldBe(expected: wrong.StatusCode);
        removed.MediaType.ShouldBe(expected: wrong.MediaType);
        removed.BodyWithoutTheTraceId().ShouldBe(expected: wrong.BodyWithoutTheTraceId());
        removed.HeaderNames.ShouldBe(expected: wrong.HeaderNames);
        removed.SetCookies.ShouldBeEmpty();
        (await GoogleFlow.SignedInEmailAsync(client: other)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The password of an account that has no Google link is its last way in and is not removed: the answer is
    /// 409 as a problem body with the code <c>LastSignInMethod</c>, it sets no cookie, the stored password hash
    /// and security stamp are the ones the account had, and the password still signs in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_PasswordIsTheLastWayIn_Returns409LastSignInMethodAndChangesNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory);

        Answer answer = await RemovePasswordAsync(client: client);
        Answer signIn = await SignInWithPasswordAsync(client: other, password: TestAccounts.Password);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Conflict, code: "LastSignInMethod");
        answer.SetCookies.ShouldBeEmpty();
        StoredAccount after = await ReadAccountAsync(factory: factory);
        after.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        ShouldBeUnchanged(after: after, before: before);
        signIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Removing the password of an account that has none changes nothing, and the state that was asked for
    /// holds already: the answer is 204 with no body and sets no cookie, the account keeps its security stamp,
    /// and another browser of the account is still signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_AccountWithoutAPassword_Returns204AndChangesNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        await GoogleSignInAsync(client: other);
        StoredAccount before = await ReadAccountAsync(factory: factory);

        Answer answer = await RemovePasswordAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        answer.SetCookies.ShouldBeEmpty();
        StoredAccount after = await ReadAccountAsync(factory: factory);
        after.PasswordHash.ShouldBeNull();
        ShouldBeUnchanged(after: after, before: before);
        (await GoogleFlow.SignedInEmailAsync(client: other)).ShouldBe(expected: Email);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A call without a session gets 401 as a problem body with the code <c>NotSignedIn</c> and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_WithoutASession_Returns401NotSignedIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);

        Answer answer = await RemovePasswordAsync(client: client);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The session of an account whose row was removed is ended: the call gets 401 as a problem body with the
    /// code <c>NotSignedIn</c>, and the answer deletes the session cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_AccountGone_Returns401AndDeletesTheCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);
        await RemoveAccountAsync(factory: factory);

        Answer answer = await RemovePasswordAsync(client: client);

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
    public async Task PostRemovePassword_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient withTheHeader = GoogleFlow.CreateClient(factory: factory);
        using HttpClient withoutTheHeader = GoogleFlow.CreateClient(factory: factory);
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer refused = await RemovePasswordAsync(client: withoutTheHeader);
        Answer notSignedIn = await RemovePasswordAsync(client: withTheHeader);

        ShouldBeProblem(answer: refused, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        ShouldBeProblem(answer: notSignedIn, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// A removed password can be added again with another value. The browser that made the changes stays signed
    /// in through all of them, because each answer gave it the session cookie again. Afterwards the second
    /// password signs in and the first, which was removed, does not.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_ThenSetPassword_Works()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        using HttpClient other = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer added = await SetPasswordAsync(client: client, password: NewPassword);
        Answer removed = await RemovePasswordAsync(client: client);
        Answer addedAgain = await SetPasswordAsync(client: client, password: ThirdPassword);
        Answer withTheFirst = await SignInWithPasswordAsync(client: other, password: NewPassword);
        Answer withTheSecond = await SignInWithPasswordAsync(client: other, password: ThirdPassword);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        removed.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        addedAgain.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: withTheFirst, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        withTheSecond.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// No change of the password as a way in sends a notice. After a password was added, removed and added
    /// again, the host stores no mail stamp and no row of the e-mail queue, and its mail folder holds no e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostWayInChange_AnyChange_QueuesNoMail()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: factory);
        await SignInWithGoogleAsync(factory: factory, client: client);

        Answer added = await SetPasswordAsync(client: client, password: NewPassword);
        Answer removed = await RemovePasswordAsync(client: client);
        Answer addedAgain = await SetPasswordAsync(client: client, password: ThirdPassword);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        removed.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        addedAgain.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldHaveNoMailAsync(factory: factory);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada";
    private const string NewPassword = "Another-Password-No-002";
    private const string ThirdPassword = "A-Third-Password-No-003";
    private const string WrongPassword = "Not-The-Password-No-004";
    private const string PasswordWithSpaces = "  Spaces-Are-Kept-No-005  ";
    private const string NoLinkToken = "no-token";
    private const string IdFormat = "D";
    private const string TraceIdMember = "traceId";
    private const string EmailMember = "email";
    private const string PasswordMember = "password";
    private const string NewPasswordMember = "newPassword";
    private const string CookieName = "rc_session";
    private const string SetCookieHeader = "Set-Cookie";
    private const string LocationHeader = "Location";
    private const string RetryAfterHeader = "Retry-After";
    private const string ExpiresAttribute = "expires=";
    private const string ProblemMediaType = "application/problem+json";
    private const int FirstRedirectStatus = 300;
    private const int LastRedirectStatus = 399;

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

    private static void ShouldBeUnchanged(StoredAccount after, StoredAccount before)
    {
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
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

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static async Task ShouldHaveNoMailAsync(ResumeApiFactory factory)
    {
        (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(factory: factory)).ShouldBeEmpty();
        CaughtMail.ReadAll(folder: factory.MailFolder).ShouldBeEmpty();
    }

    private static async Task SignInWithGoogleAsync(WebApplicationFactory<Program> factory, HttpClient client)
    {
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: factory, email: Email, subject: Subject);
        await GoogleSignInAsync(client: client);
    }

    private static async Task GoogleSignInAsync(HttpClient client)
    {
        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject);

        GoogleFlow.Sets(response: callback, name: GoogleFlow.SessionCookie).ShouldBeTrue();
    }

    private static async Task<Answer> SetPasswordAsync(HttpClient client, string password)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountSetPassword,
                body: new JsonObject { [NewPasswordMember] = password });
    }

    private static async Task<Answer> RemovePasswordAsync(HttpClient client)
    {
        return await PostAsync(client: client, route: ApiRoutes.AccountRemovePassword, body: null);
    }

    private static async Task<Answer> UseAResetLinkAsync(HttpClient client)
    {
        var link = new JsonObject
        {
            ["accountId"] = Guid.NewGuid().ToString(format: IdFormat),
            ["token"] = NoLinkToken,
            [NewPasswordMember] = NewPassword,
        };
        return await PostAsync(client: client, route: ApiRoutes.AccountResetPassword, body: link);
    }

    private static async Task<Answer> SignInWithPasswordAsync(HttpClient client, string password)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignIn,
                body: new JsonObject { [EmailMember] = Email, [PasswordMember] = password });
    }

    private static async Task<Answer> PostAsync(HttpClient client, string route, JsonObject? body)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(inputValue: body);
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] headerNames = [.. response.Headers.Select(selector: header => header.Key)];
        string[] setCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? values)
                ? [.. values]
                : [];

        headerNames.Contains(value: LocationHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeFalse();
        ((int)response.StatusCode).ShouldNotBeInRange(from: FirstRedirectStatus, to: LastRedirectStatus);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: headerNames,
                setCookies: setCookies);
    }

    private static async Task<StoredAccount> ReadAccountAsync(WebApplicationFactory<Program> factory)
    {
        return (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(WebApplicationFactory<Program> factory)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task RemoveAccountAsync(WebApplicationFactory<Program> factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        int removed = await context.Set<StoredAccount>().ExecuteDeleteAsync(cancellationToken: Token);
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

        internal string BodyWithoutTheTraceId()
        {
            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }

        internal string[] FieldErrors()
        {
            IEnumerable<JsonObject> items = Body()["errors"] is JsonArray array ? array.OfType<JsonObject>() : [];
            return [.. items.Select(selector: LineOf)];
        }

        private static string LineOf(JsonObject item)
        {
            string limit = item["limit"] is JsonNode node
                    ? node.GetValue<int>().ToString(provider: CultureInfo.InvariantCulture)
                    : string.Empty;
            return $"{TextOf(node: item["field"])}:{TextOf(node: item["code"])}:{limit}";
        }
    }
}
