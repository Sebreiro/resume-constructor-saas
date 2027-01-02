using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// What the tests share that prove that a flow over the changing routes of one address leaves no content in a log: the
/// host that writes every level, the steps of the flow with their calls, and the check that no route was forgotten.
/// What is looked for in the log is the matter of each test.
/// </summary>
internal static class SecretLogFlow
{
    /// <summary>Derives a host that holds no entry back before it reaches a logger.</summary>
    /// <param name="shared">The factory, whose services have the capture of the test.</param>
    /// <returns>The derived host, which the caller disposes.</returns>
    internal static WebApplicationFactory<Program> WritingEveryLevel(ResumeApiFactory shared)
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
    /// Runs the steps one after another: the refused calls of each, which have to be refused for what they say and not
    /// for a missing session, and then the stored one, which has to be done.
    /// </summary>
    /// <param name="client">A client of the host, which is signed in.</param>
    /// <param name="steps">The steps.</param>
    /// <returns>A task whose result is the answer to the stored call of each step.</returns>
    internal static async Task<IReadOnlyList<LibraryAnswer>> RunAsync(HttpClient client, Step[] steps)
    {
        List<LibraryAnswer> stored = [];
        foreach (Step step in steps)
        {
            foreach (Call refused in step.Refused)
            {
                LibraryAnswer no = await SendAsync(client: client, step: step, call: refused);
                ((int)no.StatusCode).ShouldBeInRange(from: 400, to: 499, customMessage: step.Route);
                no.StatusCode.ShouldNotBe(expected: HttpStatusCode.Unauthorized, customMessage: step.Route);
            }

            LibraryAnswer yes = await SendAsync(client: client, step: step, call: step.Stored);
            ((int)yes.StatusCode).ShouldBeInRange(from: 200, to: 204, customMessage: step.Route + yes.Text);
            stored.Add(item: yes);
        }

        return stored;
    }

    /// <summary>Sends one call of a step.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="step">The step, which gives the method.</param>
    /// <param name="call">The call, one of the step.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> SendAsync(HttpClient client, Step step, Call call)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: step.Method,
                address: call.Address,
                body: call.Body?.DeepClone().AsObject());
    }

    /// <summary>
    /// Expects that the steps are exactly the changing routes that the host has mapped under an address, each with a
    /// refused call. A route that a later change maps fails here until it has its step.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="address">The address, such as the one of the library.</param>
    internal static void ShouldCoverEveryChangingRoute(
            WebApplicationFactory<Program> factory,
            Step[] steps,
            string address)
    {
        IEnumerable<string> changing = MappedRoutes.ReadAll(factory: factory)
                .Where(predicate: route => route.ChangesSomething && route.IsUnder(address: address))
                .Select(selector: route => route.ToString());
        steps.Select(selector: step => step.Route).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: changing.Order(comparer: StringComparer.Ordinal),
                customMessage: $"Every changing route under {address} has its steps in this flow.");
        steps.ShouldAllBe(elementPredicate: step => step.Refused.Count > 0);
    }

    /// <summary>
    /// Expects that the capture saw the flow and every level: it holds the line of every request with its address, and
    /// an entry below <c>Information</c>.
    /// </summary>
    /// <param name="entries">The entries of the host.</param>
    /// <param name="steps">The steps that ran.</param>
    internal static void ShouldHoldTheFlow(IReadOnlyList<LoggedEntry> entries, Step[] steps)
    {
        foreach (Step step in steps)
        {
            string path = step.Stored.Address.Split(separator: '?')[0];
            entries.Any(predicate: entry => string.Equals(
                    a: entry.Category,
                    b: RequestLogCategory,
                    comparisonType: StringComparison.Ordinal)
                    && entry.Text.Contains(value: path, comparisonType: StringComparison.Ordinal))
                    .ShouldBeTrue(customMessage: step.Route);
        }

        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
    }

    /// <summary>Names the entries at <c>Error</c> and above, without their text.</summary>
    /// <param name="entries">The entries of the host.</param>
    /// <returns>What <see cref="LoggedEntry.Describe"/> says about each.</returns>
    internal static string[] ErrorsIn(IReadOnlyList<LoggedEntry> entries)
    {
        return
        [
            .. entries.Where(predicate: entry => entry.Level >= LogLevel.Error)
                    .Select(selector: entry => entry.Describe()),
        ];
    }

    private const string EveryLevel = "Trace";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";

    private static readonly string[] _levelSettings =
    [
        "Logging:LogLevel:Default",
        "Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics",
        "Logging:LogLevel:Microsoft.AspNetCore.Routing",
    ];

    /// <summary>One request of a step.</summary>
    internal sealed class Call
    {
        /// <summary>Initializes a new instance of the <see cref="Call"/> class.</summary>
        /// <param name="address">The address, with its query.</param>
        /// <param name="body">The body; nothing for a call without one.</param>
        internal Call(string address, JsonObject? body)
        {
            Address = address;
            Body = body;
        }

        /// <summary>Gets the address, with its query.</summary>
        internal string Address { get; }

        /// <summary>Gets the body; nothing for a call without one.</summary>
        internal JsonObject? Body { get; }
    }

    /// <summary>What the flow does with one route: the refused calls, and then the one that is stored.</summary>
    internal sealed class Step
    {
        /// <summary>Initializes a new instance of the <see cref="Step"/> class.</summary>
        /// <param name="method">The method of the route.</param>
        /// <param name="pattern">The pattern of the route.</param>
        /// <param name="stored">The call that is stored.</param>
        /// <param name="refused">The calls that are refused, which run first.</param>
        internal Step(HttpMethod method, string pattern, Call stored, IReadOnlyList<Call> refused)
        {
            Method = method;
            Route = MappedRoutes.MappedRoute.NameOf(method: method, pattern: pattern);
            Stored = stored;
            Refused = refused;
        }

        /// <summary>Gets the method of the route.</summary>
        internal HttpMethod Method { get; }

        /// <summary>Gets the name of the route, as <see cref="MappedRoutes"/> names it.</summary>
        internal string Route { get; }

        /// <summary>Gets the call that is stored.</summary>
        internal Call Stored { get; }

        /// <summary>Gets the calls that are refused.</summary>
        internal IReadOnlyList<Call> Refused { get; }

        /// <summary>Gets every body of the step; a call without one has none here.</summary>
        internal IEnumerable<JsonObject> Bodies
        {
            get { return Refused.Append(element: Stored).Select(selector: call => call.Body).OfType<JsonObject>(); }
        }

        /// <summary>Makes a step whose calls all have one address.</summary>
        /// <param name="method">The method of the route.</param>
        /// <param name="pattern">The pattern of the route.</param>
        /// <param name="address">The address of every call.</param>
        /// <param name="stored">The body that is stored.</param>
        /// <param name="refused">The bodies that are refused.</param>
        /// <returns>The step.</returns>
        internal static Step At(
                HttpMethod method,
                string pattern,
                string address,
                JsonObject stored,
                JsonObject[] refused)
        {
            return new Step(
                    method: method,
                    pattern: pattern,
                    stored: new Call(address: address, body: stored),
                    refused: [.. refused.Select(selector: body => new Call(address: address, body: body))]);
        }
    }
}
