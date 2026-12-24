using System;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The real host in process. It is the only way the integration tests host the application: RS0030 bans
/// constructing another <c>WebApplicationFactory</c> or a <c>TestServer</c>, so every test host is built the same
/// way. The host runs in the Development environment unless another one is given. A setting reaches the host only
/// through <c>UseSetting</c> on a derived host, never through the environment variables of the test process.
/// </summary>
internal sealed class ResumeApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Initializes a new instance of the <see cref="ResumeApiFactory"/> class.</summary>
    /// <param name="environment">The host environment; Development when not given.</param>
    /// <param name="testServices">Test-only services added after the host's own registrations, or none.</param>
    internal ResumeApiFactory(string? environment = null, Action<IServiceCollection>? testServices = null)
    {
        EnvironmentName = environment ?? Environments.Development;
        _testServices = testServices;
    }

    /// <summary>Gets the host environment.</summary>
    internal string EnvironmentName { get; }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment: EnvironmentName);
        if (_testServices is not null)
        {
            builder.ConfigureTestServices(servicesConfiguration: _testServices);
        }
    }

    private readonly Action<IServiceCollection>? _testServices;
}
