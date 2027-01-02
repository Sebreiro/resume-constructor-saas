using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>What a library route answered, read whole, so a test can compare two answers sign by sign.</summary>
internal sealed class LibraryAnswer
{
    /// <summary>Gets the status.</summary>
    internal HttpStatusCode StatusCode { get; }

    /// <summary>Gets the headers, each as its name and one value, in the order of the names.</summary>
    internal IReadOnlyList<string> Headers { get; }

    /// <summary>Gets a value indicating whether no cache may keep the answer.</summary>
    internal bool IsNoStore { get; }

    /// <summary>Gets the text of the body.</summary>
    internal string Text { get; }

    /// <summary>Gets the body as an object.</summary>
    internal JsonObject Body
    {
        get { return JsonNode.Parse(json: Text).ShouldNotBeNull().AsObject(); }
    }

    /// <summary>Gets the problem code; nothing for an answer without one.</summary>
    internal string? Code
    {
        get { return Body["code"]?.GetValue<string>(); }
    }

    /// <summary>Gets the field errors in their order, each as its field, its code and its limit.</summary>
    internal string[] FieldErrors
    {
        get
        {
            return
            [
                .. Body["errors"].ShouldNotBeNull().AsArray().Select(selector: error =>
                        $"{error?["field"]} {error?["code"]} {error?["limit"]}".TrimEnd()),
            ];
        }
    }

    /// <summary>Gets a value indicating whether the answer deletes the session cookie.</summary>
    internal bool EndsTheSession
    {
        get
        {
            return Headers.Any(predicate: header => header.StartsWith(
                    value: "Set-Cookie: rc_session=;",
                    comparisonType: StringComparison.Ordinal));
        }
    }

    /// <summary>Reads a response.</summary>
    /// <param name="response">The response, which the caller disposes.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> ReadAsync(HttpResponseMessage response)
    {
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return new LibraryAnswer(
                statusCode: response.StatusCode,
                headers:
                [
                    .. response.Headers.Concat(second: response.Content.Headers)
                            .SelectMany(selector: header => header.Value.Select(
                                    selector: value => $"{header.Key}: {value}"))
                            .Order(comparer: StringComparer.Ordinal),
                ],
                isNoStore: response.Headers.CacheControl is { NoStore: true },
                text: text);
    }

    /// <summary>
    /// Gives everything a caller can see of a problem answer, the status, the headers and the body, with a fixed text
    /// in place of the trace id, which differs for every request.
    /// </summary>
    /// <returns>The text.</returns>
    internal string WithoutTheTraceId()
    {
        string traceId = Body["traceId"].ShouldNotBeNull().GetValue<string>();
        traceId.ShouldNotBeNullOrWhiteSpace();
        string seen = string.Join(separator: '\n', values: [StatusCode.ToString(), .. Headers, Text]);
        return seen.Replace(oldValue: traceId, newValue: "trace", comparisonType: StringComparison.Ordinal);
    }

    /// <summary>Expects a problem answer with a code and without field errors.</summary>
    /// <param name="statusCode">The status.</param>
    /// <param name="code">The problem code.</param>
    internal void ShouldRefuse(HttpStatusCode statusCode, string code)
    {
        StatusCode.ShouldBe(expected: statusCode, customMessage: Text);
        Headers.ShouldContain(
                expected: "Content-Type: application/problem+json",
                comparer: StringComparer.Ordinal);
        Code.ShouldBe(expected: code);
        Body.ContainsKey(propertyName: "errors").ShouldBeFalse();
    }

    /// <summary>Expects the answer to values that break a rule: 400 with exactly the given field errors.</summary>
    /// <param name="expected">The field errors in their order, each as its field, its code and its limit.</param>
    internal void ShouldNameTheFields(string[] expected)
    {
        StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: Text);
        Code.ShouldBe(expected: "ValidationFailed");
        FieldErrors.ShouldBe(expected: expected);
    }

    /// <summary>Expects a body with exactly the given members and values, each list in its order.</summary>
    /// <param name="expected">The body as JSON.</param>
    internal void ShouldHoldJson(string expected)
    {
        string wanted = JsonNode.Parse(json: expected).ShouldNotBeNull().ToJsonString();
        Body.ToJsonString().ShouldBe(expected: wanted);
    }

    private LibraryAnswer(HttpStatusCode statusCode, IReadOnlyList<string> headers, bool isNoStore, string text)
    {
        StatusCode = statusCode;
        Headers = headers;
        IsNoStore = isNoStore;
        Text = text;
    }
}
