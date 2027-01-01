using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.Integration.GoogleStandIn;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs that the flows with Google write no secret to a log, on the real host with the stand-in. Browsers run
/// every flow of the phase through the routes: a sign-up with Google with the consent, a sign-out, a sign-in
/// with Google, a password that is added and removed, a connect that is refused because the Google account is
/// in use, a connect that works, a disconnect, a cancelled trip, a callback with a wrong state value and a
/// callback with a code the provider does not know. The host of the tests is asked for every level of every
/// category, down to <c>Trace</c>, and a logger provider of the tests keeps every entry whole. No entry holds a
/// code, a state value, a nonce, a Google subject, the client secret, the value of a cookie or a password, no
/// entry is at <c>Error</c> or above, and no entry of the product holds the address of an account. The web
/// host's own request lines, which hold the query of a request and so the code and the state value of a
/// callback, are never written below <c>Warning</c>, whatever level a setting asks for; the request log of the
/// product holds the path of a callback and nothing of its query.
/// </summary>
public sealed class GoogleSecretLogTests
{
    /// <summary>
    /// After all the flows no log entry, at any level, holds a secret in its message, its named values, its
    /// scopes or its exception: the code and the state value of any callback address, the state value and the
    /// nonce of any address of the provider, either Google subject, the client secret of the host, the value of
    /// any flow cookie, pending sign-up cookie or session cookie, the password that was added, or the password
    /// of the second account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GoogleFlows_FromSignUpToDisconnect_LogNoSecret()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> host = WritingEveryLevel(shared: shared);

        IReadOnlyList<LoggedSecret> secrets = await RunTheGoogleFlowsAsync(host: host);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldHoldTheFlows(entries: entries);
        string[] found =
        [
            .. secrets
                    .SelectMany(selector: secret => entries
                            .Where(predicate: entry => entry.Holds(secret: secret))
                            .Select(selector: entry => $"{secret.Name} in {entry.Describe()}"))
                    .Distinct(comparer: StringComparer.Ordinal),
        ];
        found.ShouldBeEmpty();
    }

    /// <summary>
    /// All the flows, with their refused connect, their cancelled trip and their two failed callbacks, write no
    /// log entry at <c>Error</c> or <c>Critical</c>: a refusal of a request is not an error of the service.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GoogleFlows_FromSignUpToDisconnect_LogNoError()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> host = WritingEveryLevel(shared: shared);

        _ = await RunTheGoogleFlowsAsync(host: host);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldHoldTheFlows(entries: entries);
        string[] errors =
        [
            .. entries.Where(predicate: entry => entry.Level >= LogLevel.Error)
                    .Select(selector: entry => entry.Describe()),
        ];
        errors.ShouldBeEmpty();
    }

    /// <summary>
    /// A log line of the product names an account by its id, never by its address: after all the flows no
    /// entry of a category of the product holds the e-mail address of either account, in any letter case. The
    /// flows made the product write, so the proof is not empty.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GoogleFlows_LogLines_NameAnAccountByItsId()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> host = WritingEveryLevel(shared: shared);
        LoggedSecret[] addresses =
        [
            new LoggedSecret(name: "the address of the account", value: Email, ignoresCase: true),
            new LoggedSecret(name: "the address of the second account", value: OtherEmail, ignoresCase: true),
        ];

        _ = await RunTheGoogleFlowsAsync(host: host);

        LoggedEntry[] ofTheProduct =
        [
            .. logs.Entries.Where(predicate: entry => entry.Category.StartsWith(
                    value: ProductNamespace,
                    comparisonType: StringComparison.Ordinal)),
        ];
        ofTheProduct.Length.ShouldBeGreaterThan(expected: 1);
        string[] found =
        [
            .. addresses
                    .SelectMany(selector: address => ofTheProduct
                            .Where(predicate: entry => entry.Holds(secret: address))
                            .Select(selector: entry => $"{address.Name} in {entry.Describe()}"))
                    .Distinct(comparer: StringComparer.Ordinal),
        ];
        found.ShouldBeEmpty();
    }

    /// <summary>
    /// The web host writes a line of its own when a request starts and when it ends, and both hold the query of
    /// the request. A level setting cannot turn these lines on: with the default level and a level rule for
    /// their category at <c>Trace</c>, written as the name of the category, as a pattern with a star before or
    /// after the name, or as the longest pattern that fits the category, a sign-in with Google leaves no entry
    /// of that category below <c>Warning</c>. This holds for a rule under the name of a log provider too, its
    /// default level and its rule for the category, although the framework prefers such a rule to every rule
    /// without a provider. The other categories still write at the lowest levels, and the request log still
    /// holds the callback.
    /// </summary>
    /// <param name="setting">The level rule of the settings that names the category of the request lines.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics")]
    [InlineData("Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics*")]
    [InlineData("Logging:LogLevel:*Microsoft.AspNetCore.Hosting.Diagnostics")]
    [InlineData("Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics*Microsoft.AspNetCore.Hosting.Diagnostics")]
    [InlineData(ProviderLevels + "Default")]
    [InlineData(ProviderLevels + "Microsoft.AspNetCore.Hosting.Diagnostics")]
    [InlineData(ProviderLevels + "Microsoft.AspNetCore.Hosting.Diagnostics*Microsoft.AspNetCore.Hosting.Diagnostics")]
    public async Task Host_RequestLineCategorySetToTheLowestLevel_WritesNoLineOfThatCategoryBelowWarning(
            string setting)
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: DefaultLevelSetting, value: EveryLevel);
            builder.UseSetting(key: setting, value: EveryLevel);
        });
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(
                client: browser,
                email: Email,
                subject: Subject);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        GoogleFlow.LocationOf(response: callback).ShouldBe(expected: GoogleFlow.SignUpPage);
        entries.Any(predicate: entry => IsRequestLogOf(entry: entry, route: ApiRoutes.AccountGoogleCallback))
                .ShouldBeTrue();
        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
        string[] requestLines =
        [
            .. entries
                    .Where(predicate: entry => IsSame(first: entry.Category, second: RequestLineCategory)
                            && entry.Level < LogLevel.Warning)
                    .Select(selector: entry => entry.Describe())
                    .Distinct(comparer: StringComparer.Ordinal),
        ];
        requestLines.ShouldBeEmpty();
    }

    /// <summary>
    /// The request log of the product writes one line for each callback, a sign-in that goes on and a trip
    /// that was cancelled, and the path of each line is exactly the path of the route. The whole line, with
    /// its named values and the scopes around it, holds neither the code nor the state value of the callback,
    /// no cookie value, and no name of a value of the query.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnyRequest_IsLoggedWithItsPathAndWithoutItsQuery()
    {
        using var whole = new EveryLogEntry();
        using var values = new CapturedLogs();
        await using var host = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: whole);
            services.AddSingleton<ILoggerProvider>(implementationInstance: values);
        });
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        var trail = new SecretTrail();

        using HttpResponseMessage goesOn = await TripAsync(trail: trail, client: browser, start: SignInStart);
        Uri cancelled = await GoToTheProviderAsync(trail: trail, client: browser, start: SignInStart, cancel: true);
        using HttpResponseMessage afterCancel = await CallbackAsync(trail: trail, client: browser, address: cancelled);

        GoogleFlow.LocationOf(response: goesOn).ShouldBe(expected: GoogleFlow.SignUpPage);
        ResultOf(answer: afterCancel).ShouldBe(expected: GoogleResultCodes.Cancelled);
        string?[] paths =
        [
            .. values.RequestLines()
                    .Select(selector: line => line.Value(name: "Path"))
                    .Where(predicate: path => path is not null && path.Contains(
                            value: CallbackName,
                            comparisonType: StringComparison.OrdinalIgnoreCase)),
        ];
        paths.ShouldBe(expected: [ApiRoutes.AccountGoogleCallback, ApiRoutes.AccountGoogleCallback]);
        LoggedEntry[] lines =
        [
            .. whole.Entries.Where(predicate: entry => IsRequestLogOf(
                    entry: entry,
                    route: ApiRoutes.AccountGoogleCallback)),
        ];
        lines.Length.ShouldBe(expected: 2);
        foreach (LoggedSecret secret in trail.Secrets.Concat(second: _queryNames))
        {
            lines.Any(predicate: line => line.Holds(secret: secret)).ShouldBeFalse(customMessage: secret.Name);
        }
    }

    /// <summary>
    /// No settings file of the host holds a level rule under the name of a log provider: the levels of the host
    /// have one place. The floor under the request lines holds for such a rule too, and this keeps the files
    /// from relying on it.
    /// </summary>
    [Fact]
    public void SettingsFiles_OfTheHost_HoldNoRuleOfALogProvider()
    {
        string[] files = Directory.GetFiles(
                path: RepositoryRoot.PathOf(relativePath: HostProjectPath),
                searchPattern: "appsettings*.json");

        files.Length.ShouldBeGreaterThan(expected: 1);
        foreach (string file in files)
        {
            IConfigurationSection logging = new ConfigurationBuilder()
                    .AddJsonFile(path: file)
                    .Build()
                    .GetSection(key: "Logging");
            string[] rulesOfAProvider =
            [
                .. logging.GetChildren()
                        .Where(predicate: section => !IsSame(first: section.Key, second: LevelSection))
                        .SelectMany(selector: section => section.GetSection(key: LevelSection).GetChildren())
                        .Select(selector: rule => rule.Path),
            ];
            rulesOfAProvider.ShouldBeEmpty(customMessage: file);
        }
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string Subject = "104857600123456789012";
    private const string OtherSubject = "209715200987654321098";
    private const string AddedPassword = "Added-Password-No-005";
    private const string WrongState = "a-state-value-nobody-issued-0123456789";
    private const string ForgedCode = "a-code-the-provider-never-made-0123456789";
    private const string CallbackName = "callback";
    private const string CodeName = "code";
    private const string StateName = "state";
    private const string NonceName = "nonce";
    private const string AddressMember = "address";
    private const string NewPasswordMember = "newPassword";
    private const string SetCookieHeader = "Set-Cookie";
    private const string EveryLevel = "Trace";
    private const string LevelSection = "LogLevel";
    private const string ProviderLevels =
            "Logging:ResumeConstructor.Core.IntegrationTests.Infrastructure.EveryLogEntry:LogLevel:";
    private const string DefaultLevelSetting = "Logging:LogLevel:Default";
    private const string RequestLineCategory = "Microsoft.AspNetCore.Hosting.Diagnostics";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string ProductNamespace = "ResumeConstructor.";
    private const string HostProjectPath =
            "src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot";

    private const string ClientSecretSetting = "Google:ClientSecret";

    private static readonly string[] _levelSettings =
    [
        DefaultLevelSetting,
        "Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics",
        "Logging:LogLevel:Microsoft.AspNetCore.Routing",
    ];

    private static readonly string[] _routesOfTheFlows =
    [
        ApiRoutes.AccountGoogleStart,
        ApiRoutes.AccountGoogleCallback,
        ApiRoutes.AccountGooglePendingSignUp,
        ApiRoutes.AccountGoogleSignUp,
        ApiRoutes.AccountGoogleUnlink,
        ApiRoutes.AccountSignInMethods,
        ApiRoutes.AccountSetPassword,
        ApiRoutes.AccountRemovePassword,
        ApiRoutes.AccountSignOut,
        GoogleStandInRegistration.BasePath + "/authorize",
        GoogleStandInRegistration.BasePath + "/token",
    ];

    private static readonly string[] _kindsOfSecret =
    [
        "the code of an address",
        "the state of an address",
        "the nonce of an address",
        "the value of the cookie " + GoogleFlow.FlowCookie,
        "the value of the cookie " + GoogleFlow.PendingSignUpCookie,
        "the value of the cookie " + GoogleFlow.SessionCookie,
    ];

    /// <summary>The names of the values of a query, as an address writes them.</summary>
    private static readonly LoggedSecret[] _queryNames =
    [
        new LoggedSecret(name: "the name of the code in a query", value: CodeName + "="),
        new LoggedSecret(name: "the name of the state value in a query", value: StateName + "="),
        new LoggedSecret(name: "the start of a query", value: "?"),
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>Gets the body of a start for a sign-in: a new one for each start.</summary>
    private static JsonObject SignInStart
    {
        get { return GoogleFlow.SignInBody(); }
    }

    /// <summary>Gets the body of a start for a connect: a new one for each start.</summary>
    private static JsonObject ConnectStart
    {
        get { return GoogleFlow.ConnectBody(); }
    }

    private static ResumeApiFactory CreateFactory(EveryLogEntry logs)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
    }

    /// <summary>
    /// Derives a host that is asked for every level: the default level and the two categories the settings
    /// file of the host names are set to <c>Trace</c>, the same settings as the proof of the account flow
    /// uses, so no entry of the flows is held back by a setting.
    /// </summary>
    private static WebApplicationFactory<Program> WritingEveryLevel(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (string setting in _levelSettings)
            {
                builder.UseSetting(key: setting, value: EveryLevel);
            }
        });
    }

    /// <summary>
    /// The capture saw the flows and saw every level: it holds the line of the request log of every route of
    /// the flows, of the product and of the stand-in, an entry of the product's own code and an entry below
    /// <c>Information</c>.
    /// </summary>
    private static void ShouldHoldTheFlows(IReadOnlyList<LoggedEntry> entries)
    {
        foreach (string route in _routesOfTheFlows)
        {
            entries.Any(predicate: entry => IsRequestLogOf(entry: entry, route: route))
                    .ShouldBeTrue(customMessage: route);
        }

        entries.Any(predicate: entry => entry.Category.StartsWith(
                value: ProductNamespace,
                comparisonType: StringComparison.Ordinal)).ShouldBeTrue();
        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
    }

    private static bool IsRequestLogOf(LoggedEntry entry, string route)
    {
        return IsSame(first: entry.Category, second: RequestLogCategory)
                && entry.Text.Contains(value: route, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(a: first, b: second, comparisonType: StringComparison.Ordinal);
    }

    /// <summary>Reads the result code of the address an answer of the callback sends the browser to.</summary>
    private static string ResultOf(HttpResponseMessage answer)
    {
        string location = GoogleFlow.LocationOf(response: answer);
        return GoogleFlow.QueryOf(address: location)[GoogleResultCodes.QueryName].ToString();
    }

    /// <summary>
    /// Runs every flow with Google through the routes, in three browsers, and expects the planned end of every
    /// step. It answers the secrets the flows used, each with its name, and it fails when the flows did not
    /// use a secret of every kind.
    /// </summary>
    private static async Task<IReadOnlyList<LoggedSecret>> RunTheGoogleFlowsAsync(WebApplicationFactory<Program> host)
    {
        var trail = new SecretTrail();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = GoogleFlow.CreateClient(factory: host);
        await SignUpWithGoogleAsync(trail: trail, browser: browser);
        await SignOutAndSignInWithGoogleAsync(trail: trail, browser: browser);
        await AddAndRemoveAPasswordAsync(trail: trail, browser: browser);
        await ConnectAndDisconnectAsync(host: host, trail: trail, browser: otherBrowser);
        await MakeTheTripsThatFailAsync(trail: trail, visitor: visitor);
        string? clientSecret = host.Services.GetRequiredService<IConfiguration>()[ClientSecretSetting];
        trail.Add(name: "the client secret", value: clientSecret.ShouldNotBeNull());
        trail.Add(name: "the Google subject", value: Subject);
        trail.Add(name: "the Google subject of the second account", value: OtherSubject);
        trail.Add(name: "the password that was added", value: AddedPassword);
        trail.Add(name: "the password of the second account", value: TestAccounts.Password);
        trail.Add(name: "the wrong state value", value: WrongState);
        trail.Add(name: "the code the provider does not know", value: ForgedCode);
        IReadOnlyList<LoggedSecret> secrets = trail.Secrets;
        string[] names = [.. secrets.Select(selector: secret => secret.Name)];
        foreach (string kind in _kindsOfSecret)
        {
            names.Contains(value: kind, comparer: StringComparer.Ordinal).ShouldBeTrue(customMessage: kind);
        }

        return secrets;
    }

    /// <summary>
    /// A sign-up with Google: the trip to the provider, the callback that starts the sign-up, the page that
    /// asks whose sign-up is pending, the acceptance, and the ways in of the new account.
    /// </summary>
    private static async Task SignUpWithGoogleAsync(SecretTrail trail, HttpClient browser)
    {
        using HttpResponseMessage callback = await TripAsync(trail: trail, client: browser, start: SignInStart);
        GoogleFlow.LocationOf(response: callback).ShouldBe(expected: GoogleFlow.SignUpPage);
        await GetAsync(client: browser, route: ApiRoutes.AccountGooglePendingSignUp);
        using HttpResponseMessage accepted = await GoogleFlow.AcceptAsync(client: browser);
        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        trail.AddCookiesOf(response: accepted);
        await GetAsync(client: browser, route: ApiRoutes.AccountSignInMethods);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
    }

    private static async Task SignOutAndSignInWithGoogleAsync(SecretTrail trail, HttpClient browser)
    {
        await PostAsync(trail: trail, client: browser, route: ApiRoutes.AccountSignOut, body: null);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBeNull();
        using HttpResponseMessage callback = await TripAsync(trail: trail, client: browser, start: SignInStart);
        GoogleFlow.LocationOf(response: callback).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
    }

    private static async Task AddAndRemoveAPasswordAsync(SecretTrail trail, HttpClient browser)
    {
        await PostAsync(
                trail: trail,
                client: browser,
                route: ApiRoutes.AccountSetPassword,
                body: new JsonObject { [NewPasswordMember] = AddedPassword });
        await PostAsync(trail: trail, client: browser, route: ApiRoutes.AccountRemovePassword, body: null);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The flows of a second account, which has a password: a connect of the Google account of the first
    /// account, which is refused as in use, a connect of another Google account, which works, and the
    /// disconnect.
    /// </summary>
    private static async Task ConnectAndDisconnectAsync(
            WebApplicationFactory<Program> host,
            SecretTrail trail,
            HttpClient browser)
    {
        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: browser, email: OtherEmail);
        await PostAsync(
                trail: trail,
                client: browser,
                route: ApiRoutes.AccountSignIn,
                body: new JsonObject { ["email"] = OtherEmail, ["password"] = TestAccounts.Password });
        using HttpResponseMessage inUse = await TripAsync(trail: trail, client: browser, start: ConnectStart);
        ResultOf(answer: inUse).ShouldBe(expected: GoogleResultCodes.GoogleInUse);
        using HttpResponseMessage connected = await TripAsync(
                trail: trail,
                client: browser,
                start: ConnectStart,
                email: OtherEmail,
                subject: OtherSubject);
        ResultOf(answer: connected).ShouldBe(expected: GoogleResultCodes.Connected);
        await PostAsync(trail: trail, client: browser, route: ApiRoutes.AccountGoogleUnlink, body: null);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: OtherEmail);
    }

    /// <summary>
    /// The trips of a visitor that end without a sign-in: a trip that is cancelled at the provider, a callback
    /// whose state value is not the one of the flow cookie, and a callback whose code the provider never made.
    /// </summary>
    private static async Task MakeTheTripsThatFailAsync(SecretTrail trail, HttpClient visitor)
    {
        Uri cancelled = await GoToTheProviderAsync(trail: trail, client: visitor, start: SignInStart, cancel: true);
        using HttpResponseMessage afterCancel = await CallbackAsync(trail: trail, client: visitor, address: cancelled);
        ResultOf(answer: afterCancel).ShouldBe(expected: GoogleResultCodes.Cancelled);

        Uri withAState = await GoToTheProviderAsync(trail: trail, client: visitor, start: SignInStart);
        using HttpResponseMessage afterWrongState = await CallbackAsync(
                trail: trail,
                client: visitor,
                address: WithQueryValue(address: withAState, name: StateName, value: WrongState));
        ResultOf(answer: afterWrongState).ShouldBe(expected: GoogleResultCodes.Failed);

        Uri withACode = await GoToTheProviderAsync(trail: trail, client: visitor, start: SignInStart);
        using HttpResponseMessage afterForgedCode = await CallbackAsync(
                trail: trail,
                client: visitor,
                address: WithQueryValue(address: withACode, name: CodeName, value: ForgedCode));
        ResultOf(answer: afterForgedCode).ShouldBe(expected: GoogleResultCodes.Failed);
    }

    /// <summary>Replaces one value of the query of an address and keeps every other value.</summary>
    private static Uri WithQueryValue(Uri address, string name, string value)
    {
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(queryString: address.Query);
        query.ContainsKey(key: name).ShouldBeTrue(customMessage: name);
        query[name] = value;
        return new Uri(uriString: QueryHelpers.AddQueryString(
                uri: address.GetLeftPart(part: UriPartial.Path),
                queryString: query));
    }

    /// <summary>
    /// One whole trip of a browser: the start, the page of the stand-in with the button continue, and the
    /// callback. It returns the answer of the callback, which the caller disposes.
    /// </summary>
    private static async Task<HttpResponseMessage> TripAsync(
            SecretTrail trail,
            HttpClient client,
            JsonObject start,
            string email = Email,
            string subject = Subject)
    {
        Uri callback = await GoToTheProviderAsync(
                trail: trail,
                client: client,
                start: start,
                email: email,
                subject: subject);
        return await CallbackAsync(trail: trail, client: client, address: callback);
    }

    /// <summary>
    /// Starts a flow through the start route and sends the form of the page of the stand-in. It notes the flow
    /// cookie of the start, the state value and the nonce of the address of the provider, and the code and
    /// the state value of the callback address the stand-in answers, which it returns.
    /// </summary>
    private static async Task<Uri> GoToTheProviderAsync(
            SecretTrail trail,
            HttpClient client,
            JsonObject start,
            string email = Email,
            string subject = Subject,
            bool cancel = false)
    {
        using HttpResponseMessage started = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: start,
                cancellationToken: Token);
        started.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        trail.AddCookiesOf(response: started);
        JsonNode? answer = await started.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        string address = answer.ShouldNotBeNull()[AddressMember].ShouldNotBeNull().GetValue<string>();
        trail.AddQueryOf(address: new Uri(uriString: address));
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: address,
                email: email,
                subject: subject,
                cancel: cancel);
        trail.AddQueryOf(address: callback);
        return callback;
    }

    private static async Task<HttpResponseMessage> CallbackAsync(SecretTrail trail, HttpClient client, Uri address)
    {
        HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: address);
        trail.AddCookiesOf(response: answer);
        return answer;
    }

    private static async Task GetAsync(HttpClient client, string route)
    {
        using HttpResponseMessage response = await client.GetAsync(requestUri: route, cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: route);
    }

    private static async Task PostAsync(SecretTrail trail, HttpClient client, string route, JsonObject? body)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(inputValue: body);
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: route);
        trail.AddCookiesOf(response: response);
    }

    /// <summary>
    /// The secrets a browser met on its way, each with the name a failed test calls it by: the value of every
    /// cookie an answer set, and the code, the state value and the nonce of every address the browser was
    /// sent to. A value is kept once.
    /// </summary>
    private sealed class SecretTrail
    {
        /// <summary>Gets the secrets noted so far.</summary>
        internal IReadOnlyList<LoggedSecret> Secrets
        {
            get { return [.. _secrets]; }
        }

        /// <summary>Notes a secret. A value that is empty would be found in every entry, so it is refused.</summary>
        internal void Add(string name, string value)
        {
            value.ShouldNotBeNullOrWhiteSpace(customMessage: name);
            if (_values.Add(item: value))
            {
                _secrets.Add(item: new LoggedSecret(name: name, value: value));
            }
        }

        /// <summary>Notes the value of every cookie an answer sets; a cookie an answer deletes has none.</summary>
        internal void AddCookiesOf(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? headers))
            {
                return;
            }

            foreach (string header in headers)
            {
                string pair = header.Split(separator: ';')[0];
                int equals = pair.IndexOf(value: '=', comparisonType: StringComparison.Ordinal);
                if (equals > 0 && equals < pair.Length - 1)
                {
                    Add(name: $"the value of the cookie {pair[..equals]}", value: pair[(equals + 1)..]);
                }
            }
        }

        /// <summary>
        /// Notes the code, the state value and the nonce of the query of an address, each as the address
        /// writes it and, when that differs, as it reads after decoding.
        /// </summary>
        internal void AddQueryOf(Uri address)
        {
            string[] pairs = address.Query.TrimStart(trimChar: '?').Split(
                    separator: '&',
                    options: StringSplitOptions.RemoveEmptyEntries);
            foreach (string pair in pairs)
            {
                int equals = pair.IndexOf(value: '=', comparisonType: StringComparison.Ordinal);
                if (equals <= 0 || equals == pair.Length - 1 || !_secretNames.Contains(value: pair[..equals]))
                {
                    continue;
                }

                string name = $"the {pair[..equals]} of an address";
                string written = pair[(equals + 1)..];
                Add(name: name, value: written);
                Add(name: name, value: Uri.UnescapeDataString(stringToUnescape: written));
            }
        }

        private static readonly string[] _secretNames = [CodeName, StateName, NonceName];

        private readonly List<LoggedSecret> _secrets = [];
        private readonly HashSet<string> _values = new(comparer: StringComparer.Ordinal);
    }
}
