using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL;

/// <summary>Registers the data access layer's services.</summary>
public static class DalRegistration
{
    /// <summary>
    /// Adds the services of the data access layer: the factory of the EF Core context on the database file that
    /// the setting <c>Database:Path</c> names, the step that makes and migrates that file when the host starts,
    /// the reader that tells whether the database can be used, the health check named <c>database</c>, tagged
    /// <c>critical</c>, which asks that reader, Identity's user manager for an account with its EF Core stores
    /// on that context, where one address has one account, and the account port on that user manager, one per
    /// request. Of Identity nothing else is added: no roles, no sign-in manager, no cookie scheme, no token
    /// provider and no endpoint. The setting is read once, here. A relative path is resolved against the content
    /// root. A value that is empty or only white space is a missing setting, not a path.
    /// </summary>
    /// <param name="services">The service collection to add the data access layer's services to.</param>
    /// <param name="configuration">The configuration of the host, which holds the path of the database file.</param>
    /// <param name="contentRootPath">The full path of the content root, the base of a relative path.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    /// <exception cref="InvalidOperationException">
    /// The configuration holds no path of the database file, or an empty one.
    /// </exception>
    public static IServiceCollection AddDal(
            this IServiceCollection services,
            IConfiguration configuration,
            string contentRootPath)
    {
        string? configuredPath = configuration[key: DatabasePathKey];
        if (string.IsNullOrWhiteSpace(value: configuredPath))
        {
            throw new InvalidOperationException(message: $"The setting {DatabasePathKey} is missing or empty.");
        }

        var file = DatabaseFile.Resolve(configuredPath: configuredPath, contentRootPath: contentRootPath);
        services.AddSingleton(implementationInstance: file);
        services.AddDbContextFactory<ResumeDbContext>(
                optionsAction: builder => DatabaseProvider.Configure(builder: builder, file: file));
        services.AddHostedService<DatabaseMigrator>();
        services.AddSingleton<IDatabaseStatusReader, DatabaseStatusReader>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(
                name: DatabaseHealthCheck.Name,
                tags: [DatabaseHealthCheck.Tag]);
        services.AddIdentityCore<Account>(setupAction: ConfigureIdentity)
                .AddEntityFrameworkStores<ResumeDbContext>();
        services.AddScoped<IAccountStore, AccountStore>();
        return services;
    }

    private const string DatabasePathKey = "Database:Path";

    private static void ConfigureIdentity(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
    }
}
