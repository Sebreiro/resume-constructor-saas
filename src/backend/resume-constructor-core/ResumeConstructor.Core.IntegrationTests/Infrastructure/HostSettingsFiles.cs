using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the settings files of the host as its builder reads them for one environment, without building a host.
/// The environment variables of the process are left out: a developer may have set a real client value of Google
/// there, as the documents say, and a test that read it would fail on that machine and print the value.
/// </summary>
internal static class HostSettingsFiles
{
    /// <summary>The folder of the host project, relative to the repository root. It holds the settings files.</summary>
    internal const string HostProjectPath =
            "src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot";

    /// <summary>Reads the settings files of the host for an environment, and nothing else of the machine.</summary>
    /// <param name="environment">The name of the environment whose files are read.</param>
    /// <returns>The settings, which the caller disposes.</returns>
    internal static ConfigurationManager Read(string environment)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(options: new WebApplicationOptions
        {
            EnvironmentName = environment,
            ContentRootPath = RepositoryRoot.PathOf(relativePath: HostProjectPath),
        });
        ConfigurationManager settings = builder.Configuration;
        IConfigurationSource[] ofTheMachine =
        [
            .. settings.Sources.Where(predicate: source => source is EnvironmentVariablesConfigurationSource),
        ];
        foreach (IConfigurationSource source in ofTheMachine)
        {
            _ = settings.Sources.Remove(item: source);
        }

        return settings;
    }
}
