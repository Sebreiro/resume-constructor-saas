using System;
using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A test-only middleware that gives a request a client address. A request of a test host has none, so every
/// call of one host counts as one client. A test that needs more than one client adds this middleware to its
/// host with <see cref="AddTo"/> and makes a client per address with <see cref="CreateClient"/>: the client
/// names its address in the header <see cref="Header"/>, and the middleware, which runs before the host's own
/// pipeline, sets it as the remote address of the connection, where the product reads it. A request without the
/// header keeps no address. The production host reads no such header.
/// </summary>
internal sealed class ClientAddress : IStartupFilter
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return builder =>
        {
            builder.Use(middleware: SetRemoteAddress);
            next(builder);
        };
    }

    /// <summary>The request header in which a client of a test names its address.</summary>
    internal const string Header = "X-Test-Client-Address";

    /// <summary>Adds the middleware to the services of a test host.</summary>
    /// <param name="services">The services of the test host.</param>
    internal static void AddTo(IServiceCollection services)
    {
        services.AddTransient<IStartupFilter, ClientAddress>();
    }

    /// <summary>
    /// Makes a client of a host whose every request comes from the given address. The host has to hold the
    /// middleware.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="address">The client address, an IPv4 or an IPv6 address.</param>
    /// <returns>The client.</returns>
    internal static HttpClient CreateClient(WebApplicationFactory<Program> factory, string address)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(name: Header, value: address);
        return client;
    }

    private static RequestDelegate SetRemoteAddress(RequestDelegate next)
    {
        return context =>
        {
            string named = context.Request.Headers[Header].ToString();
            if (IPAddress.TryParse(ipString: named, address: out IPAddress? address))
            {
                context.Connection.RemoteIpAddress = address;
            }

            return next(context);
        };
    }
}
