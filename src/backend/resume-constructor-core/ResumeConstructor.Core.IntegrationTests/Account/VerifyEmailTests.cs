using System;
using System.Collections.Generic;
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
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the route that verifies the e-mail address of an account, on the real host, with the link a user
/// gets: each test signs up through the sign-up route, reads the caught verification e-mail and sends the
/// account id and the token of its link, as the verification page of the app does. The right link answers 204,
/// also when it is used again, and sign-in works from then on. A link that is wrong in any way gets one answer,
/// 400 with the code <c>LinkInvalid</c>, which does not tell what was wrong. No answer of the route sets a
/// cookie: verifying an address signs nobody in. The route is under a limit per client address.
/// </summary>
public sealed class VerifyEmailTests
{
    /// <summary>
    /// The account id and the token of the link of the caught verification e-mail answer 204 with no body, and
    /// the account then signs in with its password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_LinkOfTheCaughtMail_Returns204AndSignInWorks()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        MailLink.Target link = await SignUpAndReadTheLinkAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: BodyOf(link: link));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        (await ReadAccountsAsync(factory: factory)).ShouldHaveSingleItem().EmailConfirmed.ShouldBeTrue();
        Answer signIn = await PostAsync(client: client, route: ApiRoutes.AccountSignIn, body: SignInBody());
        signIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Before the address is verified, a sign-in with the right password answers 403 as a problem body with the
    /// code <c>EmailNotVerified</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_BeforeTheVerification_Returns403EmailNotVerified()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);

        Answer answer = await PostAsync(client: client, route: ApiRoutes.AccountSignIn, body: SignInBody());

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Forbidden, code: "EmailNotVerified");
    }

    /// <summary>
    /// The same link used a second time within its lifetime answers 204 again, and the address stays verified:
    /// a page that sends its request twice shows no error.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_SameLinkAgain_Returns204Again()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        MailLink.Target link = await SignUpAndReadTheLinkAsync(factory: factory, client: client, email: Email);
        Answer first = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: BodyOf(link: link));

        Answer second = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: BodyOf(link: link));

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.Text.ShouldBeEmpty();
        (await ReadAccountsAsync(factory: factory)).ShouldHaveSingleItem().EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// A link that is wrong in one way answers 400 as a problem body with the code <c>LinkInvalid</c> and no
    /// field errors, and the answer is the answer of every other wrong link: the same status, the same media
    /// type, the same header names and the same body but for the trace id. The ways are a changed token, the
    /// token of another account, the id of no account, an id that is no id, an empty id, an empty token and the
    /// reset token of the same account. No wrong link verifies an address.
    /// </summary>
    /// <param name="wrongLink">The way the link of the test is wrong.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(ChangedToken)]
    [InlineData(TokenOfAnotherAccount)]
    [InlineData(UnknownAccount)]
    [InlineData(IdThatIsNoId)]
    [InlineData(EmptyId)]
    [InlineData(EmptyToken)]
    [InlineData(ResetToken)]
    public async Task PostVerifyEmail_WrongLink_Returns400LinkInvalid(string wrongLink)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Dictionary<string, JsonObject> wrongLinks = await WrongLinksAsync(factory: factory, client: client);

        Answer answer = await PostAsync(
                client: client,
                route: ApiRoutes.AccountVerifyEmail,
                body: wrongLinks[wrongLink]);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        answer.Body().ContainsKey(propertyName: "errors").ShouldBeFalse();
        foreach (KeyValuePair<string, JsonObject> other in wrongLinks)
        {
            Answer forOther = await PostAsync(
                    client: client,
                    route: ApiRoutes.AccountVerifyEmail,
                    body: other.Value);
            forOther.StatusCode.ShouldBe(expected: answer.StatusCode, customMessage: other.Key);
            forOther.MediaType.ShouldBe(expected: answer.MediaType, customMessage: other.Key);
            forOther.HeaderNames.ShouldBe(expected: answer.HeaderNames, customMessage: other.Key);
            forOther.MemberNames().ShouldBe(expected: answer.MemberNames(), customMessage: other.Key);
            forOther.TextWithoutTheTraceId().ShouldBe(
                    expected: answer.TextWithoutTheTraceId(),
                    customMessage: other.Key);
        }

        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);
        accounts.Length.ShouldBe(expected: 2);
        accounts.ShouldAllBe(elementPredicate: account => !account.EmailConfirmed);
    }

    /// <summary>
    /// Neither the 400 of a wrong link nor the 204 of the right one sets a cookie, and the browser that
    /// verified the address is still signed out: a link that somebody else opens gives no session.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_AnyAnswer_SetsNoCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        MailLink.Target link = await SignUpAndReadTheLinkAsync(factory: factory, client: client, email: Email);

        Answer wrong = await PostAsync(
                client: client,
                route: ApiRoutes.AccountVerifyEmail,
                body: Body(accountId: link.AccountIdText, token: Changed(token: link.Token)));
        Answer right = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: BodyOf(link: link));

        wrong.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        wrong.SetCookies.ShouldBeEmpty();
        right.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        right.SetCookies.ShouldBeEmpty();
        (await SessionStateAsync(client: client)).ShouldBe(expected: "SignedOut");
    }

    /// <summary>
    /// The right link sent without the request header of the app answers 400 with the code
    /// <c>RequestHeaderMissing</c>, and the address is not verified: the header check comes before the route.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        MailLink.Target link = await SignUpAndReadTheLinkAsync(factory: factory, client: client, email: Email);
        using HttpClient withoutTheHeader = factory.CreateClient();
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer answer = await PostAsync(
                client: withoutTheHeader,
                route: ApiRoutes.AccountVerifyEmail,
                body: BodyOf(link: link));

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        (await ReadAccountsAsync(factory: factory)).ShouldHaveSingleItem().EmailConfirmed.ShouldBeFalse();
    }

    /// <summary>
    /// The route is under a limit per client address, with the numbers of the limit of the route that sends the
    /// verification e-mail again and a count of its own. On a host where that number is one request, the first
    /// use of a link is answered by the route, the second answers 429 as a problem body with the code
    /// <c>RateLimited</c> and a <c>Retry-After</c> header, and the first request for the e-mail again still
    /// passes: the two routes do not share their permits.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_OverTheClientLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(
                        key: "RateLimits:ResendVerification:PermitLimit",
                        value: "1"));
        using HttpClient client = factory.CreateClient();
        JsonObject link = Body(accountId: Guid.NewGuid().ToString(format: IdFormat), token: "no-token");

        Answer first = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: link);
        Answer second = await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: link);
        Answer sendAgain = await PostAsync(
                client: client,
                route: ApiRoutes.AccountResendVerification,
                body: new JsonObject { ["email"] = Email });

        ShouldBeProblem(answer: first, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        ShouldBeProblem(answer: second, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        second.HeaderNames.Contains(value: RetryAfterHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeTrue();
        sendAgain.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The link helper of the tests reads the one link of a caught verification e-mail: the page
    /// <c>/verify-email</c>, the id of the account that signed up, and a token of letters, digits, hyphens and
    /// underscores only, so it stands in the fragment of an address as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Parse_LinkOfACaughtMail_GivesPageIdAndToken()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        CaughtMail.Message mail = await WaitForMailAsync(factory: factory, recipient: Email);

        MailLink.Target link = MailLink.Parse(body: mail.Body);

        link.Path.ShouldBe(expected: "/verify-email");
        link.AccountId.ShouldBe(expected: (await ReadAccountsAsync(factory: factory)).ShouldHaveSingleItem().Id);
        link.Token.ShouldMatch(regexPattern: "^[A-Za-z0-9_-]+$");
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string ProblemMediaType = "application/problem+json";
    private const string SetCookieHeader = "Set-Cookie";
    private const string RetryAfterHeader = "Retry-After";
    private const string TraceIdMember = "traceId";
    private const string IdFormat = "D";
    private const int MailWaitSeconds = 30;

    private const string ChangedToken = "a changed token";
    private const string TokenOfAnotherAccount = "the token of another account";
    private const string UnknownAccount = "the id of no account";
    private const string IdThatIsNoId = "an id that is no id";
    private const string EmptyId = "an empty id";
    private const string EmptyToken = "an empty token";
    private const string ResetToken = "the reset token of the same account";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: answer.Body()["code"]).ShouldBe(expected: code);
        TextOf(node: answer.Body()[TraceIdMember]).ShouldNotBeNullOrWhiteSpace();
        answer.Body().ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static JsonObject Body(string accountId, string token)
    {
        return new JsonObject { ["accountId"] = accountId, ["token"] = token };
    }

    private static JsonObject BodyOf(MailLink.Target link)
    {
        return Body(accountId: link.AccountIdText, token: link.Token);
    }

    private static JsonObject SignInBody()
    {
        return new JsonObject { ["email"] = Email, ["password"] = TestAccounts.Password };
    }

    /// <summary>
    /// Changes one character in the middle of a token, so the text is still shaped like a token and is not the
    /// token that was sent.
    /// </summary>
    private static string Changed(string token)
    {
        int middle = token.Length / 2;
        char replacement = token[middle] == 'A' ? 'B' : 'A';
        return string.Concat(str0: token[..middle], str1: replacement.ToString(), str2: token[(middle + 1)..]);
    }

    private static async Task<Dictionary<string, JsonObject>> WrongLinksAsync(
            ResumeApiFactory factory,
            HttpClient client)
    {
        MailLink.Target own = await SignUpAndReadTheLinkAsync(factory: factory, client: client, email: Email);
        MailLink.Target other = await SignUpAndReadTheLinkAsync(
                factory: factory,
                client: client,
                email: OtherEmail);
        string resetToken = await CreateResetTokenAsync(factory: factory, accountId: own.AccountId);
        string unknownId = Guid.NewGuid().ToString(format: IdFormat);
        return new Dictionary<string, JsonObject>(comparer: StringComparer.Ordinal)
        {
            [ChangedToken] = Body(accountId: own.AccountIdText, token: Changed(token: own.Token)),
            [TokenOfAnotherAccount] = Body(accountId: own.AccountIdText, token: other.Token),
            [UnknownAccount] = Body(accountId: unknownId, token: own.Token),
            [IdThatIsNoId] = Body(accountId: "not-an-id", token: own.Token),
            [EmptyId] = Body(accountId: string.Empty, token: own.Token),
            [EmptyToken] = Body(accountId: own.AccountIdText, token: string.Empty),
            [ResetToken] = Body(accountId: own.AccountIdText, token: resetToken),
        };
    }

    private static async Task<MailLink.Target> SignUpAndReadTheLinkAsync(
            ResumeApiFactory factory,
            HttpClient client,
            string email)
    {
        await TestAccounts.SignUpAsync(client: client, email: email);
        CaughtMail.Message mail = await WaitForMailAsync(factory: factory, recipient: email);
        return MailLink.Parse(body: mail.Body);
    }

    private static async Task<CaughtMail.Message> WaitForMailAsync(ResumeApiFactory factory, string recipient)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        return await CaughtMail.WaitForAsync(
                folder: factory.MailFolder,
                recipient: recipient,
                cancellationToken: bound.Token);
    }

    private static async Task<string> CreateResetTokenAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        string? token = await accounts.CreatePasswordResetTokenAsync(
                accountId: accountId,
                cancellationToken: Token);
        return token.ShouldNotBeNull();
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<string?> SessionStateAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.AccountSession,
                cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        return TextOf(node: JsonNode.Parse(json: text).ShouldNotBeNull()["state"]);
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
        bool hasCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? cookies);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: [.. headerNames.Order(comparer: StringComparer.OrdinalIgnoreCase)],
                setCookies: hasCookies && cookies is not null ? [.. cookies] : []);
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

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key).Order(comparer: StringComparer.Ordinal)];
        }

        internal string TextWithoutTheTraceId()
        {
            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }
    }
}
