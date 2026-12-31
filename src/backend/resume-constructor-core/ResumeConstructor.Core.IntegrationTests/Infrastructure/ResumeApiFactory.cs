using System;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The real host in process. It is the only way the integration tests host the application: RS0030 bans
/// constructing a plain <c>WebApplicationFactory</c> and using a <c>TestServer</c> directly, and an architecture
/// test allows no other factory class, so every test host is built the same way. The host runs in the Development
/// environment unless another one is given. A test passes a setting to the host through <c>UseSetting</c> on a
/// derived host and does not change the environment variables of the test process. Every factory has a temp
/// folder of its own, and every host it builds gets a new database file in that folder, which the host makes and
/// migrates at its start. The folder is deleted when the factory is disposed, once, however the factory is
/// disposed. A test that proves where the file is made, or that it cannot be made, gives the database path itself
/// and owns that place.
/// </summary>
internal sealed class ResumeApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Initializes a new instance of the <see cref="ResumeApiFactory"/> class.</summary>
    /// <param name="environment">The host environment; Development when not given.</param>
    /// <param name="testServices">Test-only services added after the host's own registrations, or none.</param>
    /// <param name="databasePath">
    /// The value of the setting <c>Database:Path</c> for every host of the factory; when not given, each host
    /// gets a new file in the temp folder of the factory.
    /// </param>
    internal ResumeApiFactory(
            string? environment = null,
            Action<IServiceCollection>? testServices = null,
            string? databasePath = null)
    {
        _environment = environment ?? Environments.Development;
        _testServices = testServices;
        _databasePath = databasePath;
        _databaseFolder = Directory.CreateTempSubdirectory(prefix: DatabaseFolderPrefix).FullName;
        MailFolder = Path.Combine(path1: _databaseFolder, path2: MailFolderName);
    }

    /// <summary>
    /// Gets the folder into which the mail catcher of every host of the factory writes its e-mails: the folder
    /// <c>mail</c> inside the temp folder of the factory. The factory does not make the folder; the catcher does.
    /// </summary>
    internal string MailFolder { get; }

    /// <summary>
    /// Closes every pooled connection of the database driver, so that no open connection locks a database file.
    /// A test calls it before it removes or replaces the file of its host. This method is the one place in the
    /// test project that names the connection type of the driver.
    /// </summary>
    internal static void ClearConnectionPools()
    {
        SqliteConnection.ClearAllPools();
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment: _environment);
        builder.UseSetting(
                key: DatabasePathKey,
                value: _databasePath ?? Path.Combine(path1: _databaseFolder, path2: $"{Guid.NewGuid():N}.db"));
        if (_testServices is not null)
        {
            builder.ConfigureTestServices(servicesConfiguration: _testServices);
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing: disposing);
        if (disposing && Directory.Exists(path: _databaseFolder))
        {
            ClearConnectionPools();
            Directory.Delete(path: _databaseFolder, recursive: true);
        }
    }

    private const string DatabasePathKey = "Database:Path";
    private const string DatabaseFolderPrefix = "resume-constructor-tests-";
    private const string MailFolderName = "mail";

    private readonly string _environment;
    private readonly Action<IServiceCollection>? _testServices;
    private readonly string? _databasePath;
    private readonly string _databaseFolder;
}
