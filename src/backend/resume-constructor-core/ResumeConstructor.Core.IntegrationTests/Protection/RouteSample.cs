using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Routing.Patterns;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// One row of <see cref="RouteSamples"/>: a route that needs a session, and how a user calls it. The same row serves
/// the walk of the wrong user, the one of the change log and the one of the limit.
/// </summary>
internal sealed class RouteSample
{
    /// <inheritdoc />
    public override string ToString()
    {
        return MappedRoutes.MappedRoute.NameOf(method: _method, pattern: _pattern);
    }

    /// <summary>Initializes a new instance of the <see cref="RouteSample"/> class.</summary>
    /// <param name="method">The method.</param>
    /// <param name="pattern">
    /// The pattern of the route as it is mapped. A parameter has the name of the id that takes its place, such as
    /// <see cref="RouteSamples.ContactId"/>.
    /// </param>
    internal RouteSample(HttpMethod method, string pattern)
    {
        _method = method;
        _pattern = pattern;
    }

    /// <summary>
    /// Gets the names of every id the call carries, in the address and in the body. Each id of a list has its own name,
    /// so the walk puts one item of another user among those of the caller, at each place of the list.
    /// </summary>
    internal IReadOnlyList<string> Ids { get; init; } = [];

    /// <summary>Gets the reason why the route takes no id; nothing for a route that takes one.</summary>
    internal string? ReasonWithoutIds { get; init; }

    /// <summary>
    /// Gets the action of the change set that the call writes; nothing for a route that changes neither the library nor
    /// a resume.
    /// </summary>
    internal ChangeAction? Action { get; init; }

    /// <summary>
    /// Gets what the change set of the <see cref="Action"/> belongs to. It is the library unless the row names another
    /// one.
    /// </summary>
    internal ChangeScope Scope { get; init; } = ChangeScope.Library;

    /// <summary>Gets the query of the address without its question mark; nothing for a route without one.</summary>
    internal string? Query { get; init; }

    /// <summary>
    /// Gets what makes the body from the ids; nothing for a route without one. A full library of the caller makes the
    /// call succeed and change something.
    /// </summary>
    internal Func<IReadOnlyDictionary<string, Guid>, JsonObject>? Body { get; init; }

    /// <summary>Makes the call.</summary>
    /// <param name="ids">The ids by their names, such as those of <see cref="RouteSamples.IdsOf"/>.</param>
    /// <returns>The request, which the caller disposes.</returns>
    internal HttpRequestMessage CreateRequest(IReadOnlyDictionary<string, Guid> ids)
    {
        string address = MappedRoutes.AddressOf(
                pattern: RoutePatternFactory.Parse(pattern: _pattern),
                valueOf: parameter => ids[parameter.Name].ToString());
        return new HttpRequestMessage(
                method: _method,
                requestUri: Query is null ? address : $"{address}?{Query}")
        {
            Content = Body is null ? null : JsonContent.Create(inputValue: Body(ids)),
        };
    }

    /// <summary>Finds the route in the published document, which has to hold it.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The operation of the route.</returns>
    internal JsonObject FindIn(JsonObject document)
    {
        string path = MappedRoutes.AddressOf(
                pattern: RoutePatternFactory.Parse(pattern: _pattern),
                valueOf: parameter => $"{{{parameter.Name}}}");
        return (document["paths"]?[path]?[_method.Method.ToLowerInvariant()])
                .ShouldNotBeNull(customMessage: $"The published document does not hold {this}.")
                .AsObject();
    }

    /// <summary>Makes the call and sends it.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="ids">The ids by their names.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal async Task<LibraryAnswer> SendAsync(HttpClient client, IReadOnlyDictionary<string, Guid> ids)
    {
        using HttpRequestMessage request = CreateRequest(ids: ids);
        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        return await LibraryAnswer.ReadAsync(response: response);
    }

    private readonly HttpMethod _method;
    private readonly string _pattern;
}
