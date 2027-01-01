using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// The one reading of the routes a host has mapped. A test that walks over them covers a route that a later change
/// maps, without a change of the test.
/// </summary>
internal static class MappedRoutes
{
    /// <summary>
    /// Reads the mapped routes of a host, one for each method of a route. A route that names no method takes every
    /// one, and is read as a <c>POST</c>.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <returns>The routes.</returns>
    internal static IReadOnlyList<MappedRoute> ReadAll(WebApplicationFactory<Program> factory)
    {
        return
        [
            .. factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
                    .OfType<RouteEndpoint>()
                    .SelectMany(selector: RoutesOf),
        ];
    }

    /// <summary>Makes the address of a route pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="valueOf">Gives the text that takes the place of a parameter.</param>
    /// <returns>The address, which starts with a slash.</returns>
    internal static string AddressOf(RoutePattern pattern, Func<RoutePatternParameterPart, string> valueOf)
    {
        return "/" + string.Join(
                separator: '/',
                values: pattern.PathSegments.Select(selector: segment => string.Concat(
                        values: segment.Parts.Select(selector: part => TextOf(part: part, valueOf: valueOf)))));
    }

    /// <summary>Maps more routes on a test host, after its own, so a test can prove that a walk finds them.</summary>
    /// <param name="services">The services of the test host.</param>
    /// <param name="map">Maps the routes.</param>
    internal static void AddTo(IServiceCollection services, Action<IEndpointRouteBuilder> map)
    {
        services.AddTransient<IStartupFilter>(implementationFactory: _ => new MoreRoutes(map: map));
    }

    private const string GuidConstraint = "guid";
    private const string GuidValue = "0197a1c4-5b7e-7c3a-9a41-2f6d0e8b1c55";
    private const string OtherValue = "1";

    private static IEnumerable<MappedRoute> RoutesOf(RouteEndpoint endpoint)
    {
        IReadOnlyList<string> mapped = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];
        IReadOnlyList<string> methods = mapped.Count == 0 ? [HttpMethod.Post.Method] : mapped;
        bool needsSession = endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null
                && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null;
        return methods.Select(selector: method => new MappedRoute(
                method: new HttpMethod(method: method.ToUpperInvariant()),
                pattern: endpoint.RoutePattern,
                needsSession: needsSession));
    }

    private static string TextOf(RoutePatternPart part, Func<RoutePatternParameterPart, string> valueOf)
    {
        return part switch
        {
            RoutePatternLiteralPart literal => literal.Content,
            RoutePatternSeparatorPart separator => separator.Content,
            RoutePatternParameterPart parameter => valueOf(parameter),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(part)),
        };
    }

    private static string AnyValueOf(RoutePatternParameterPart parameter)
    {
        bool wantsAGuid = parameter.ParameterPolicies.Any(predicate: policy => string.Equals(
                a: policy.Content,
                b: GuidConstraint,
                comparisonType: StringComparison.OrdinalIgnoreCase));
        return wantsAGuid ? GuidValue : OtherValue;
    }

    /// <summary>
    /// One method of one mapped route. Its text is the method and the pattern, by which a walk names it.
    /// </summary>
    internal sealed class MappedRoute
    {
        /// <inheritdoc />
        public override string ToString()
        {
            return NameOf(method: Method, pattern: _pattern.RawText);
        }

        /// <summary>Initializes a new instance of the <see cref="MappedRoute"/> class.</summary>
        /// <param name="method">The method.</param>
        /// <param name="pattern">The pattern of the route.</param>
        /// <param name="needsSession">Whether the route asks for a session.</param>
        internal MappedRoute(HttpMethod method, RoutePattern pattern, bool needsSession)
        {
            Method = method;
            NeedsSession = needsSession;
            _pattern = pattern;
            Path = AddressOf(pattern: pattern, valueOf: AnyValueOf);
        }

        /// <summary>Gets the method.</summary>
        internal HttpMethod Method { get; }

        /// <summary>
        /// Gets an address the route answers, with a Guid for each parameter that wants one and <c>1</c> for every
        /// other.
        /// </summary>
        internal string Path { get; }

        /// <summary>Gets a value indicating whether the route asks for a session.</summary>
        internal bool NeedsSession { get; }

        /// <summary>Gets a value indicating whether the method changes something.</summary>
        internal bool ChangesSomething
        {
            get { return Method != HttpMethod.Get && Method != HttpMethod.Head && Method != HttpMethod.Options; }
        }

        /// <summary>Gives the name of a route.</summary>
        /// <param name="method">The method.</param>
        /// <param name="pattern">The text of the pattern.</param>
        /// <returns>The method and the pattern.</returns>
        internal static string NameOf(HttpMethod method, string? pattern)
        {
            return $"{method.Method} /{pattern?.TrimStart(trimChar: '/')}";
        }

        /// <summary>Tells whether the route is an address, or is under it.</summary>
        /// <param name="address">The address, without a slash at its end.</param>
        /// <returns>Whether it is.</returns>
        internal bool IsUnder(string address)
        {
            return string.Equals(a: Path, b: address, comparisonType: StringComparison.OrdinalIgnoreCase)
                    || Path.StartsWith(value: $"{address}/", comparisonType: StringComparison.OrdinalIgnoreCase);
        }

        private readonly RoutePattern _pattern;
    }

    private sealed class MoreRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                builder.UseEndpoints(configure: _map);
            };
        }

        internal MoreRoutes(Action<IEndpointRouteBuilder> map)
        {
            _map = map;
        }

        private readonly Action<IEndpointRouteBuilder> _map;
    }
}
