using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Http;

/// <summary>
/// Proofs of the codes an error answer carries: an endpoint writes a code and field errors through
/// <see cref="ProblemResults"/>, an answer the framework writes gets a code by its status for 401 and 429 only,
/// and a JSON body that cannot be bound answers 400 as a problem body in every environment. The routes that
/// answer a chosen status and a validation problem exist only in the tests.
/// </summary>
public sealed class ProblemCodeTests
{
    /// <summary>
    /// A route that answers through <see cref="ProblemResults.Validation"/> gives 400 as
    /// <c>application/problem+json</c> with the code <c>ValidationFailed</c>, a <c>traceId</c>, no detail, and
    /// two field errors with their pinned names: the first with its limit, the second without the member
    /// <c>limit</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Problem_WithFieldErrors_WritesCodeAndErrors()
    {
        ProblemAnswer answer = await GetAsync(path: ValidationPath);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = answer.Body();
        TextOf(node: body["code"]).ShouldBe(expected: "ValidationFailed");
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
        body.ContainsKey(propertyName: "detail").ShouldBeFalse();
        JsonObject[] errors = body["errors"] is JsonArray items ? [.. items.OfType<JsonObject>()] : [];
        errors.Length.ShouldBe(expected: 2);
        TextOf(node: errors[0]["field"]).ShouldBe(expected: "password");
        TextOf(node: errors[0]["code"]).ShouldBe(expected: "TooShort");
        JsonNode? limit = errors[0]["limit"];
        limit.ShouldNotBeNull();
        limit.GetValue<int>().ShouldBe(expected: PasswordLimit);
        TextOf(node: errors[1]["field"]).ShouldBe(expected: "email");
        TextOf(node: errors[1]["code"]).ShouldBe(expected: "Required");
        errors[1].ContainsKey(propertyName: "limit").ShouldBeFalse();
    }

    /// <summary>
    /// An answer the framework writes for an empty 401 carries the code <c>NotSignedIn</c>, and for an empty 429
    /// the code <c>RateLimited</c>, as <c>application/problem+json</c> with a <c>traceId</c>.
    /// </summary>
    /// <param name="statusCode">The status code the test route answers with.</param>
    /// <param name="code">The code the answer carries.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(401, "NotSignedIn")]
    [InlineData(429, "RateLimited")]
    public async Task StatusAnswer_401And429_CarryTheirCodes(int statusCode, string code)
    {
        ProblemAnswer answer = await GetAsync(path: StatusPath(statusCode: statusCode));

        answer.StatusCode.ShouldBe(expected: (HttpStatusCode)statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = answer.Body();
        TextOf(node: body["code"]).ShouldBe(expected: code);
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// An answer the framework writes for an empty 404, 415 or 500 is a problem body with a <c>traceId</c> and
    /// without the member <c>code</c>: no other status than 401 and 429 gets a code by itself.
    /// </summary>
    /// <param name="statusCode">The status code the test route answers with.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(404)]
    [InlineData(415)]
    [InlineData(500)]
    public async Task StatusAnswer_404And415And500_CarryNoCode(int statusCode)
    {
        ProblemAnswer answer = await GetAsync(path: StatusPath(statusCode: statusCode));

        answer.StatusCode.ShouldBe(expected: (HttpStatusCode)statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = answer.Body();
        body.ContainsKey(propertyName: "code").ShouldBeFalse();
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// A sign-up whose JSON body lacks required members answers 400 as <c>application/problem+json</c> with a
    /// <c>traceId</c>, in Development and in Production, and the body holds no detail, no exception text and no
    /// name of a type or of a missing member.
    /// </summary>
    /// <param name="environment">The host environment.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task PostSignUp_BodyWithoutARequiredMember_Returns400ProblemInDevelopmentAndProduction(
            string environment)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignUp);
        request.Content = new StringContent(
                content: BodyWithoutMembers,
                encoding: Encoding.UTF8,
                mediaType: JsonMediaType);

        ProblemAnswer answer = await SendAsync(request: request, environment: environment);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = answer.Body();
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
        body.ContainsKey(propertyName: "detail").ShouldBeFalse();
        foreach (string text in _bindingFailureTexts)
        {
            answer.Text.ShouldNotContain(expected: text, caseSensitivity: Case.Insensitive);
        }
    }

    private const string ProblemMediaType = "application/problem+json";
    private const string JsonMediaType = "application/json";
    private const string ValidationPath = "/test/problem/validation";
    private const string StatusPathPrefix = "/test/status/";
    private const string BodyWithoutMembers = """{"email":"ada@example.test"}""";
    private const int PasswordLimit = 12;

    private static readonly string[] _bindingFailureTexts =
    [
        "Exception",
        "SignUpRequestDto",
        "password",
        "deserializ",
        "   at ",
    ];

    private static string StatusPath(int statusCode)
    {
        return StatusPathPrefix + statusCode.ToString(provider: CultureInfo.InvariantCulture);
    }

    private static async Task<ProblemAnswer> GetAsync(string path)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: path);
        return await SendAsync(request: request, environment: Environments.Development);
    }

    private static async Task<ProblemAnswer> SendAsync(HttpRequestMessage request, string environment)
    {
        await using var factory = new ResumeApiFactory(environment: environment, testServices: TestRoutes.AddTo);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return new ProblemAnswer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text);
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private sealed class ProblemAnswer
    {
        internal ProblemAnswer(HttpStatusCode statusCode, string? mediaType, string text)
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

    private sealed class TestRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                builder.Use(middleware: Answer);
            };
        }

        internal static void AddTo(IServiceCollection services)
        {
            services.AddTransient<IStartupFilter, TestRoutes>();
        }

        private static RequestDelegate Answer(RequestDelegate next)
        {
            return context => AnswerAsync(context: context, next: next);
        }

        private static Task AnswerAsync(HttpContext context, RequestDelegate next)
        {
            string path = context.Request.Path.Value ?? string.Empty;
            if (string.Equals(a: path, b: ValidationPath, comparisonType: StringComparison.Ordinal))
            {
                return ProblemResults.Validation(errors: FieldErrors()).ExecuteAsync(httpContext: context);
            }

            if (path.StartsWith(value: StatusPathPrefix, comparisonType: StringComparison.Ordinal))
            {
                context.Response.StatusCode = int.Parse(
                        s: path[StatusPathPrefix.Length..],
                        provider: CultureInfo.InvariantCulture);
                return Task.CompletedTask;
            }

            return next(context);
        }

        private static FieldErrorResponseDto[] FieldErrors()
        {
            return
            [
                new FieldErrorResponseDto(field: "password", code: FieldErrorCode.TooShort, limit: PasswordLimit),
                new FieldErrorResponseDto(field: "email", code: FieldErrorCode.Required, limit: null),
            ];
        }
    }
}
