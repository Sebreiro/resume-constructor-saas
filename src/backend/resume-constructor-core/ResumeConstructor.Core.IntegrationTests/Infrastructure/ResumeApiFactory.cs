using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net.Http;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Integration.Google;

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
/// and owns that place. Every host also gets the test values of the settings, in every environment: a public
/// address, the local mail catcher with a sender and the mail folder of the factory, a low hash iteration count,
/// no wait between e-mails, a mail poll time of one hour and rate limits that no test reaches. Every host also
/// gets all four Google settings from the factory, the provider, the authority, the client id and the client
/// secret: in Development the stand-in with its fixed client values at the address of the in-process server, in
/// every other environment Google itself with test client values. A Development host reads the user secrets of
/// the machine too, and every host its environment variables; a setting of the factory wins over both, so the
/// real values of a developer never reach a test. A derived host changes one of them with
/// <c>UseSetting</c>. Every client of the factory sends the request header of <see cref="ApiHeaders"/>; a test
/// that proves the header check removes it from its own request. In every environment the HTTP client of the
/// identity adapter gets the handler of the in-process server, so a call of the adapter to its provider reaches
/// the host itself and never leaves the process: in Development it finds the stand-in, and elsewhere an unknown
/// path. One method hands that handler over, and it is the one exemption of the ban on the test server. A host
/// starts only when the factory listens for the outcome (<see cref="HeldHost"/>), so a test of a refused start
/// gets the error of the host at every speed of the machine. A host builds its routes once, and a disposed host leaves
/// the memory: a test run makes more than a thousand hosts, so each of the two decides how long it takes.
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
        UseTestSettings(builder: builder);
        builder.ConfigureTestServices(servicesConfiguration: KeepTheIdentityAdapterInProcess);
        builder.ConfigureTestServices(servicesConfiguration: BuildTheRoutesOnce);
        LeaveNothingBehind(builder: builder);
        if (_testServices is not null)
        {
            builder.ConfigureTestServices(servicesConfiguration: _testServices);
        }
    }

    /// <inheritdoc />
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var hold = new StartHold();
        builder.ConfigureServices(configureDelegate: services => services.AddSingleton<IHostLifetime>(
                implementationInstance: hold));
        IHost host = new HeldHost(host: builder.Build(), hold: hold);
        host.Start();
        return host;
    }

    /// <inheritdoc />
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client: client);
        client.DefaultRequestHeaders.Add(name: ApiHeaders.Request, value: ApiHeaders.RequestValue);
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

    private const string PublicAddress = "https://app.test";
    private const string MailAdapter = "LocalCatcher";
    private const string SenderName = "Resume Constructor";
    private const string SenderAddress = "no-reply@app.test";

    /// <summary>
    /// The mail poll time of a test host, one hour: the mail worker of a test host runs no pass by time. A test
    /// class that needs delivery by time sets 100 ms on its own host with <c>UseSetting</c>.
    /// </summary>
    private const string MailPollInterval = "01:00:00";

    private const string PasswordHashIterations = "1000";
    private const string NoMailInterval = "00:00:00";
    private const string PermitLimit = "100000";

    /// <summary>
    /// The Google values of a test host in Development: the stand-in, at the base address of the in-process
    /// server, where the host reaches itself, with the fixed client values of the stand-in, which the
    /// Development file holds too and which are no secrets.
    /// </summary>
    private const string StandInProvider = "StandIn";
    private const string StandInAuthority = "http://localhost/dev/google-stand-in";
    private const string StandInClientId = "resume-constructor-local";
    private const string StandInClientSecret = "local-stand-in-not-a-secret";

    /// <summary>
    /// The Google values of a test host outside Development: the provider and the authority of the base
    /// settings file, and client values, of which the settings files hold none. They are no values of a real
    /// client and open nothing.
    /// </summary>
    private const string GoogleProvider = "Google";
    private const string GoogleAuthority = "https://accounts.google.com";
    private const string GoogleClientId = "test-client-id";
    private const string GoogleClientSecret = "test-client-secret";

    private static readonly string[] _rateLimits =
    [
        "SignUp",
        "SignIn",
        "ResendVerification",
        "ForgotPassword",
        "GoogleStart",
        "GoogleCallback",
        "GoogleSignUp",
        "ContentChange",
    ];

    private readonly string _environment;
    private readonly Action<IServiceCollection>? _testServices;
    private readonly string? _databasePath;
    private readonly string _databaseFolder;

    /// <summary>
    /// Gives the identity adapter the handler of the in-process server, for the whole life of the host. By default a
    /// handler is changed every two minutes, so that a client sees a new network address of its server. An in-process
    /// server has none, and the timer of that change keeps a disposed host in memory for the two minutes.
    /// </summary>
    private static void KeepTheIdentityAdapterInProcess(IServiceCollection services)
    {
        services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(configureHandler: InProcessHandler)
                .SetHandlerLifetime(handlerLifetime: Timeout.InfiniteTimeSpan);
    }

    private static void BuildTheRoutesOnce(IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationPolicyProvider, PoliciesWithoutCache>();
    }

    /// <summary>
    /// Makes a disposed host leave the memory. A host that watches its settings files for a change does not close the
    /// watch of the user secrets, so a test host does not watch them: no test changes a settings file under a running
    /// host. <see cref="PipelineLimiters"/> stops the limiter that the framework leaves running.
    /// </summary>
    private static void LeaveNothingBehind(IWebHostBuilder builder)
    {
        builder.UseSetting(key: "hostBuilder:reloadConfigOnChange", value: bool.FalseString);
        builder.ConfigureTestServices(
                servicesConfiguration: services => services.AddSingleton<IStartupFilter, PipelineLimiters>());
    }

    /// <summary>
    /// Makes a handler that sends a request to the in-process server of the host. The server is read from the
    /// services of the host, because the adapter may call its provider while the factory is still starting the
    /// host.
    /// </summary>
    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "The one place that hands the in-process handler to the identity adapter (record 0007).")]
    private static HttpMessageHandler InProcessHandler(IServiceProvider services)
    {
        return ((TestServer)services.GetRequiredService<IServer>()).CreateHandler();
    }

    private void UseTestSettings(IWebHostBuilder builder)
    {
        builder.UseSetting(key: "App:PublicAddress", value: PublicAddress);
        builder.UseSetting(key: "Mail:Adapter", value: MailAdapter);
        builder.UseSetting(key: "Mail:SenderName", value: SenderName);
        builder.UseSetting(key: "Mail:SenderAddress", value: SenderAddress);
        builder.UseSetting(key: "MailCatcher:Folder", value: MailFolder);
        builder.UseSetting(key: "Mail:PollInterval", value: MailPollInterval);
        builder.UseSetting(key: "Account:PasswordHashIterations", value: PasswordHashIterations);
        builder.UseSetting(key: "Account:MailInterval", value: NoMailInterval);
        foreach (string limit in _rateLimits)
        {
            builder.UseSetting(key: $"RateLimits:{limit}:PermitLimit", value: PermitLimit);
        }

        UseGoogleSettings(builder: builder);
    }

    /// <summary>
    /// Gives the host all four Google values, in every environment, so that none of them is left to a settings
    /// file, to the user secrets or to an environment variable of the machine the tests run on.
    /// </summary>
    private void UseGoogleSettings(IWebHostBuilder builder)
    {
        bool isDevelopment = string.Equals(
                a: _environment,
                b: Environments.Development,
                comparisonType: StringComparison.Ordinal);
        builder.UseSetting(key: "Google:Provider", value: isDevelopment ? StandInProvider : GoogleProvider);
        builder.UseSetting(key: "Google:Authority", value: isDevelopment ? StandInAuthority : GoogleAuthority);
        builder.UseSetting(key: "Google:ClientId", value: isDevelopment ? StandInClientId : GoogleClientId);
        builder.UseSetting(
                key: "Google:ClientSecret",
                value: isDevelopment ? StandInClientSecret : GoogleClientSecret);
    }
}
