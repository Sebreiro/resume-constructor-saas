using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the request header check: a request under <c>/api/</c> that changes something is refused with 400
/// and the code <c>RequestHeaderMissing</c> unless it carries the header of <see cref="ApiHeaders"/> with its
/// value. The first proof reads the mapped routes of the host, so a route that a later change maps is covered
/// without a change of this class. Every client of the factory sends the header; a test that proves the refusal
/// removes it from its own client.
/// </summary>
public sealed class RequestHeaderTests
{
    /// <summary>
    /// Every mapped route under <c>/api/</c>, called with each of its methods that changes something and without
    /// the header, answers 400 as <c>application/problem+json</c> with the code <c>RequestHeaderMissing</c> and a
    /// <c>traceId</c>. The methods <c>GET</c>, <c>HEAD</c> and <c>OPTIONS</c> change nothing and are not called.
    /// The test fails when the host maps no such route, so it cannot pass by finding nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryMappedRoute_NotAGetWithoutTheHeader_Returns400WithTheCode()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutTheHeader(factory: factory);

        ChangingCall[] calls = ChangingCallsOf(factory: factory);

        calls.ShouldNotBeEmpty();
        foreach (ChangingCall call in calls)
        {
            using var request = new HttpRequestMessage(method: call.Method, requestUri: call.Path);
            Answer answer = await SendAsync(client: client, request: request);
            ShouldBeRefusedForTheHeader(answer: answer, call: call.ToString());
        }
    }

    /// <summary>A sign-up that carries the header passes the check and answers 204.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_WithTheHeader_PassesTheCheck()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = SignUpRequest();

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A sign-up whose header has another value than the one of the contract is refused like one without the
    /// header: the check asks for the exact value, not for the presence of the header.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_HeaderWithAnotherValue_Returns400()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutTheHeader(factory: factory);
        using HttpRequestMessage request = SignUpRequest();
        request.Headers.Add(name: ApiHeaders.Request, value: AnotherHeaderValue);

        Answer answer = await SendAsync(client: client, request: request);

        ShouldBeRefusedForTheHeader(answer: answer, call: ApiRoutes.AccountSignUp);
    }

    /// <summary>
    /// A <c>POST</c> to a path under <c>/api/</c> that no route matches is refused without the header too: the
    /// check reads the path and the method and needs no endpoint, so the answer is 400 and not 404.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Post_PathWithoutARouteAndWithoutTheHeader_Returns400()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutTheHeader(factory: factory);
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: PathWithoutARoute);

        Answer answer = await SendAsync(client: client, request: request);

        ShouldBeRefusedForTheHeader(answer: answer, call: PathWithoutARoute);
    }

    /// <summary>
    /// A sign-up that the check refuses still writes its request log line, with the method, the path and the
    /// status code 400: the check stands after request logging, so a refused request leaves a trace.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_WithoutTheHeader_WritesTheRequestLogLine()
    {
        using var logs = new CapturedLogs();
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        using HttpClient client = CreateClientWithoutTheHeader(factory: factory);
        using HttpRequestMessage request = SignUpRequest();

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        CapturedLogEntry line = logs.InCategory(category: RequestLogCategory).ShouldHaveSingleItem();
        line.Value(name: "StatusCode").ShouldBe(expected: "400");
        line.Value(name: "Method").ShouldBe(expected: "POST");
        line.Value(name: "Path").ShouldBe(expected: ApiRoutes.AccountSignUp);
    }

    /// <summary>
    /// A request that the check refuses takes no permit of the limit of its route: the check stands before the
    /// rate limiter. On a host whose limit of the route is two requests, five requests without the header and
    /// without a body, which a page of another site can make a browser send, all answer 400 with the code
    /// <c>RequestHeaderMissing</c>. The limit is still whole afterwards: two requests with the header are
    /// answered by the route, and only the third answers 429.
    /// </summary>
    /// <param name="permitLimitKey">The setting that holds the permit limit of the route.</param>
    /// <param name="path">A route under a limit policy.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("RateLimits:SignIn:PermitLimit", ApiRoutes.AccountSignIn)]
    [InlineData("RateLimits:ForgotPassword:PermitLimit", ApiRoutes.AccountForgotPassword)]
    public async Task PostLimitedRoute_WithoutTheHeader_TakesNoPermit(string permitLimitKey, string path)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: permitLimitKey, value: "2"));
        using HttpClient withTheHeader = factory.CreateClient();
        using HttpClient withoutTheHeader = factory.CreateClient();
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        for (int call = 0; call < RefusedCalls; call++)
        {
            using var refused = new HttpRequestMessage(method: HttpMethod.Post, requestUri: path);
            Answer answer = await SendAsync(client: withoutTheHeader, request: refused);
            ShouldBeRefusedForTheHeader(answer: answer, call: path);
        }

        HttpStatusCode first = await PostEmptyObjectAsync(client: withTheHeader, path: path);
        HttpStatusCode second = await PostEmptyObjectAsync(client: withTheHeader, path: path);
        HttpStatusCode third = await PostEmptyObjectAsync(client: withTheHeader, path: path);

        first.ShouldBe(expected: HttpStatusCode.BadRequest);
        second.ShouldBe(expected: HttpStatusCode.BadRequest);
        third.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>A <c>GET</c> needs no header: the service status route answers 200 without it.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_WithoutTheHeader_Returns200()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = CreateClientWithoutTheHeader(factory: factory);
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.ServiceStatus);

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A sign-up with the header and a form body, which a plain HTML form can send, answers 415 as
    /// <c>application/problem+json</c> with a <c>traceId</c> and without a code: the routes take JSON only.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_FormBodyWithTheHeader_Returns415WithoutACode()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignUp);
        request.Content = new FormUrlEncodedContent(nameValueCollection: _formBody);

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.UnsupportedMediaType);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = answer.Body();
        body.ContainsKey(propertyName: "code").ShouldBeFalse();
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
    }

    private const string ProblemMediaType = "application/problem+json";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string ApiPrefix = "/api/";
    private const string PathWithoutARoute = "/api/no-such-route";
    private const string AnotherHeaderValue = "2";
    private const string ParameterValue = "1";
    private const string Email = "ada.lovelace@example.test";
    private const string EmptyObject = "{}";
    private const string JsonMediaType = "application/json";
    private const int RefusedCalls = 5;

    private static readonly string[] _safeMethods = ["GET", "HEAD", "OPTIONS"];

    private static readonly KeyValuePair<string, string>[] _formBody =
    [
        KeyValuePair.Create(key: "email", value: Email),
        KeyValuePair.Create(key: "password", value: TestAccounts.Password),
    ];

    private static HttpClient CreateClientWithoutTheHeader(ResumeApiFactory factory)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();
        return client;
    }

    private static HttpRequestMessage SignUpRequest()
    {
        return new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignUp)
        {
            Content = JsonContent.Create(inputValue: TestAccounts.ValidSignUp(email: Email)),
        };
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text);
    }

    private static async Task<HttpStatusCode> PostEmptyObjectAsync(HttpClient client, string path)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: path)
        {
            Content = new StringContent(content: EmptyObject, encoding: Encoding.UTF8, mediaType: JsonMediaType),
        };
        Answer answer = await SendAsync(client: client, request: request);
        return answer.StatusCode;
    }

    private static void ShouldBeRefusedForTheHeader(Answer answer, string call)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: call);
        answer.MediaType.ShouldBe(expected: ProblemMediaType, customMessage: call);
        JsonObject body = answer.Body();
        TextOf(node: body["code"]).ShouldBe(expected: "RequestHeaderMissing", customMessage: call);
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace(customMessage: call);
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static ChangingCall[] ChangingCallsOf(ResumeApiFactory factory)
    {
        EndpointDataSource routes = factory.Services.GetRequiredService<EndpointDataSource>();
        return
        [
            .. routes.Endpoints
                    .OfType<RouteEndpoint>()
                    .Where(predicate: endpoint => PathOf(pattern: endpoint.RoutePattern)
                            .StartsWith(value: ApiPrefix, comparisonType: StringComparison.OrdinalIgnoreCase))
                    .SelectMany(selector: ChangingCallsOf),
        ];
    }

    private static IEnumerable<ChangingCall> ChangingCallsOf(RouteEndpoint endpoint)
    {
        IReadOnlyList<string> mapped = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];
        IReadOnlyList<string> methods = mapped.Count == 0 ? [HttpMethod.Post.Method] : mapped;
        string path = PathOf(pattern: endpoint.RoutePattern);
        return methods
                .Where(predicate: method => !_safeMethods.Contains(
                        value: method,
                        comparer: StringComparer.OrdinalIgnoreCase))
                .Select(selector: method => new ChangingCall(method: new HttpMethod(method: method), path: path));
    }

    private static string PathOf(RoutePattern pattern)
    {
        return "/" + string.Join(separator: '/', values: pattern.PathSegments.Select(selector: TextOf));
    }

    private static string TextOf(RoutePatternPathSegment segment)
    {
        return segment.IsSimple && segment.Parts[0] is RoutePatternLiteralPart literal
                ? literal.Content
                : ParameterValue;
    }

    private sealed class ChangingCall
    {
        public override string ToString()
        {
            return $"{Method.Method} {Path}";
        }

        internal ChangingCall(HttpMethod method, string path)
        {
            Method = method;
            Path = path;
        }

        internal HttpMethod Method { get; }

        internal string Path { get; }
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string? mediaType, string text)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }
    }
}
