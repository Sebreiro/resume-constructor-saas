using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Http;

/// <summary>
/// Proofs that every error is an RFC 9457 ProblemDetails body with a <c>traceId</c>, and no body holds exception
/// text, in Development and in Production. The throwing middleware exists only in these tests, so the production
/// host still has exactly one route.
/// </summary>
public sealed class ProblemDetailsTests
{
    /// <summary>
    /// Every path other than <c>/health</c> returns 404 as <c>application/problem+json</c> with a <c>traceId</c>.
    /// </summary>
    /// <param name="path">The unknown path to request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("/")]
    [InlineData("/api")]
    [InlineData("/swagger")]
    public async Task UnknownPath_Get_Returns404ProblemDetails(string path)
    {
        ErrorResult result = await GetAsync(path: path, environment: Environments.Development);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        result.MediaType.ShouldBe(expected: ProblemMediaType);
        TraceId(body: result.Body).ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// An unhandled exception in Development returns a 500 ProblemDetails with a <c>traceId</c> and no exception
    /// text, stack frame or exception type name; there is no developer exception page.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task UnhandledException_InDevelopment_Returns500WithoutExceptionText()
    {
        ErrorResult result = await GetAsync(path: ThrowPath, environment: Environments.Development);

        ShouldBeProblemWithoutExceptionText(result: result);
    }

    /// <summary>
    /// An unhandled exception in Production returns a 500 ProblemDetails with a <c>traceId</c> and no exception text,
    /// stack frame or exception type name.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task UnhandledException_InProduction_Returns500WithoutExceptionText()
    {
        ErrorResult result = await GetAsync(path: ThrowPath, environment: Environments.Production);

        ShouldBeProblemWithoutExceptionText(result: result);
    }

    /// <summary>
    /// An exception thrown inside the routing middleware, here by a test-only matcher policy while it selects the
    /// endpoint, returns a 500 ProblemDetails with a <c>traceId</c> and no exception text, in Development and in
    /// Production: the exception handler wraps routing, and no developer exception page answers first.
    /// </summary>
    /// <param name="environment">The host environment.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task RoutingException_AnyEnvironment_Returns500WithoutExceptionText(string environment)
    {
        ErrorResult result = await GetAsync(path: "/health", environment: environment, throwInRouting: true);

        ShouldBeProblemWithoutExceptionText(result: result);
    }

    private const string ProblemMediaType = "application/problem+json";
    private const string ThrowPath = "/test/throw";
    private const string SecretExceptionText = "SECRET-EXCEPTION-TEXT";
    private const string ThrowInRoutingHeader = "X-Test-Throw-In-Routing";

    private static async Task<ErrorResult> GetAsync(string path, string environment, bool throwInRouting = false)
    {
        await using var sharedFactory = new ResumeApiFactory(environment: environment);
        await using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.ConfigureTestServices(servicesConfiguration: AddThrowingMiddleware));
        using HttpClient client = factory.CreateClient();

        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: path);
        if (throwInRouting)
        {
            request.Headers.Add(name: ThrowInRoutingHeader, value: "1");
        }

        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return new ErrorResult(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                body: body);
    }

    private static void ShouldBeProblemWithoutExceptionText(ErrorResult result)
    {
        result.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError);
        result.MediaType.ShouldBe(expected: ProblemMediaType);
        TraceId(body: result.Body).ShouldNotBeNullOrWhiteSpace();
        result.Body.ShouldNotContain(expected: SecretExceptionText, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: nameof(InvalidOperationException), caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: "Exception", caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: nameof(ThrowingMiddleware), caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: "   at ", caseSensitivity: Case.Sensitive);
    }

    private static string? TraceId(string body)
    {
        using var document = JsonDocument.Parse(json: body);
        return document.RootElement.TryGetProperty(propertyName: "traceId", value: out JsonElement traceId)
                ? traceId.GetString()
                : null;
    }

    private static void AddThrowingMiddleware(IServiceCollection services)
    {
        services.AddTransient<IStartupFilter, ThrowingStartupFilter>();
        services.AddSingleton<MatcherPolicy, ThrowingMatcherPolicy>();
    }

    private sealed class ErrorResult
    {
        internal ErrorResult(HttpStatusCode statusCode, string? mediaType, string body)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Body = body;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Body { get; }
    }

    private sealed class ThrowingStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                builder.Use(middleware: CreateThrowingMiddleware);
            };
        }

        private static RequestDelegate CreateThrowingMiddleware(RequestDelegate next)
        {
            return new ThrowingMiddleware(next: next).InvokeAsync;
        }
    }

    private sealed class ThrowingMatcherPolicy : MatcherPolicy, IEndpointSelectorPolicy
    {
        public override int Order => 0;

        public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints)
        {
            return true;
        }

        public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
        {
            if (httpContext.Request.Headers.ContainsKey(key: ThrowInRoutingHeader))
            {
                throw new InvalidOperationException(message: SecretExceptionText);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingMiddleware
    {
        internal ThrowingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        internal Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.Equals(other: ThrowPath, comparisonType: StringComparison.Ordinal))
            {
                throw new InvalidOperationException(message: SecretExceptionText);
            }

            return _next(context);
        }

        private readonly RequestDelegate _next;
    }
}
