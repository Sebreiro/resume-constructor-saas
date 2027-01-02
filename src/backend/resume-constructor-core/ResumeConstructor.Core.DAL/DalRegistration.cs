using System;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;

namespace ResumeConstructor.Core.DAL;

/// <summary>Registers the data access layer's services.</summary>
public static class DalRegistration
{
    /// <summary>
    /// Adds the services of the data access layer: the factory of the EF Core context on the database file that
    /// the setting <c>Database:Path</c> names, the type that opens such a context for the owner of user data,
    /// the step that makes and migrates that file when the host starts, the reader that tells
    /// whether the database can be used, the e-mail queue, the store of the libraries, the store of the resumes, the
    /// health check named <c>database</c>, tagged <c>critical</c>, which asks that reader, the accounts and the key
    /// ring. The e-mail queue is the queue port on the factory of the context, one for the whole host, and the two
    /// stores are the library port and the resume port on the opener for an owner, also one each. The accounts are
    /// Identity's user manager with its EF Core stores on that context, its default token providers and the
    /// token provider of the reset link, with the numbers of the section <c>Account</c> of the settings, which
    /// are checked when the host starts, and the five account ports on that user manager, each one per request:
    /// the account port, the sign-in port, which checks a password, the link port, which uses the token of a
    /// verification link or of a reset link, the login port, which stores the link of an account to an
    /// identity provider and changes the ways into an account, and the restart port, which starts the sign-up
    /// of an unverified account again and makes an account that is linked to an identity provider. Of Identity
    /// nothing else is added: no roles, no sign-in manager, no cookie scheme and no endpoint. The key ring is
    /// ASP.NET Core Data Protection with the application name <c>resume-constructor</c> and its keys in the
    /// database, so every host on the same database reads what another one protected. The accounts and the key
    /// ring are added after the step that migrates the database, because hosted services start in the order
    /// they were added and the key table has to exist before Data Protection reads it. The setting
    /// <c>Database:Path</c> is read once, here. A relative path is resolved against the content root. A value
    /// that is empty or only white space is a missing setting, not a path.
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
        services.AddSingleton<OwnedContexts>();
        services.AddHostedService<DatabaseMigrator>();
        services.AddSingleton<IDatabaseStatusReader, DatabaseStatusReader>();
        services.AddSingleton<IOutboxStore, OutboxStore>();
        services.AddSingleton<ILibraryStore, LibraryStore>();
        services.AddSingleton<IResumeStore, ResumeStore>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(
                name: DatabaseHealthCheck.Name,
                tags: [DatabaseHealthCheck.Tag]);
        AddAccounts(services: services);
        AddKeyRing(services: services);
        return services;
    }

    private const string DatabasePathKey = "Database:Path";

    /// <summary>
    /// The application name of Data Protection. It is part of every key's purpose, so it is fixed: changing it
    /// makes every issued cookie and every sent link token unreadable.
    /// </summary>
    private const string DataProtectionApplicationName = "resume-constructor";

    private static void AddAccounts(IServiceCollection services)
    {
        services.AddOptions<AccountStoreOptions>()
                .BindConfiguration(
                        configSectionPath: AccountStoreOptions.SectionName,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AccountStoreOptions>, AccountStoreOptionsValidator>();
        services.AddSingleton<IConfigureOptions<IdentityOptions>, AccountIdentitySetup>();
        services.AddSingleton<IConfigureOptions<PasswordHasherOptions>, AccountIdentitySetup>();
        services.AddSingleton<IConfigureOptions<DataProtectionTokenProviderOptions>, AccountIdentitySetup>();
        services.AddSingleton<IConfigureOptions<PasswordResetTokenProviderOptions>, AccountIdentitySetup>();
        services.AddIdentityCore<Account>()
                .AddEntityFrameworkStores<ResumeDbContext>()
                .AddDefaultTokenProviders()
                .AddTokenProvider<PasswordResetTokenProvider>(providerName: PasswordResetTokenProvider.ProviderName);
        services.AddScoped<IAccountStore, AccountStore>();
        services.AddScoped<IAccountSignInStore, AccountSignInStore>();
        services.AddScoped<IAccountLinkStore, AccountLinkStore>();
        services.AddScoped<IAccountLoginStore, AccountLoginStore>();
        services.AddScoped<IAccountRestartStore, AccountRestartStore>();
    }

    private static void AddKeyRing(IServiceCollection services)
    {
        services.AddDataProtection()
                .SetApplicationName(applicationName: DataProtectionApplicationName)
                .PersistKeysToDbContext<ResumeDbContext>();
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
