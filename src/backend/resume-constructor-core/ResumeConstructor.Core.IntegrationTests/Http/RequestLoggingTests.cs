using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Http;

/// <summary>
/// Proofs of the request log: a request writes one line with the method, the path and the status code that the
/// client gets, and the health endpoint writes none.
/// </summary>
public sealed class RequestLoggingTests
{
    /// <summary>
    /// An unhandled exception in an endpoint writes one request line with the status code 500, the code the client
    /// gets, so a search of the log for failed requests finds it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task UnhandledException_Get_IsLoggedWithStatus500()
    {
        LoggedRequest request = await GetAsync(path: ThrowingRoute.Path);

        request.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError);
        CapturedLogEntry line = request.Lines.ShouldHaveSingleItem();
        line.Value(name: "StatusCode").ShouldBe(expected: "500");
        line.Value(name: "Method").ShouldBe(expected: "GET");
        line.Value(name: "Path").ShouldBe(expected: ThrowingRoute.Path);
    }

    /// <summary>A request for an unknown path writes one request line with the status code 404.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task UnknownPath_Get_IsLoggedWithStatus404()
    {
        LoggedRequest request = await GetAsync(path: "/unknown");

        request.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        CapturedLogEntry line = request.Lines.ShouldHaveSingleItem();
        line.Value(name: "StatusCode").ShouldBe(expected: "404");
        line.Value(name: "Path").ShouldBe(expected: "/unknown");
    }

    /// <summary>The health endpoint answers and writes no request line, so probes do not fill the log.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Health_Get_WritesNoRequestLine()
    {
        LoggedRequest request = await GetAsync(path: ApiRoutes.Health);

        request.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        request.Lines.ShouldBeEmpty();
    }

    /// <summary>
    /// Sends one request to a host of its own and reads the request lines the host wrote for it: the lines
    /// written after the host has started, so what the host asks of itself at its start is not counted.
    /// </summary>
    private static async Task<LoggedRequest> GetAsync(string path)
    {
        using var logs = new CapturedLogs();
        await using var factory = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            ThrowingRoute.AddTo(services: services);
        });
        using HttpClient client = factory.CreateClient();
        logs.ForgetTheStart();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: path,
                cancellationToken: TestContext.Current.CancellationToken);

        return new LoggedRequest(statusCode: response.StatusCode, lines: logs.RequestLines());
    }

    private sealed class LoggedRequest
    {
        internal LoggedRequest(HttpStatusCode statusCode, IReadOnlyList<CapturedLogEntry> lines)
        {
            StatusCode = statusCode;
            Lines = lines;
        }

        internal HttpStatusCode StatusCode { get; }

        internal IReadOnlyList<CapturedLogEntry> Lines { get; }
    }
}
