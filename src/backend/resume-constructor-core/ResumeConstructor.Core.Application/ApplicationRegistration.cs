using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ResumeConstructor.Core.Application.Abstractions.ServiceStatus;
using ResumeConstructor.Core.Application.Account;
using ResumeConstructor.Core.Application.Library;
using ResumeConstructor.Core.Application.Mail;
using ResumeConstructor.Core.Application.Resumes;
using ResumeConstructor.Core.Application.ServiceStatus;

namespace ResumeConstructor.Core.Application;

/// <summary>Registers the application layer's services.</summary>
public static class ApplicationRegistration
{
    /// <summary>
    /// Adds the services of the application layer: the system clock as the <see cref="TimeProvider"/> of the
    /// product, unless one is registered already, the service that tells the state of the service, the use
    /// cases of the account, of the library and of the resumes, and the services that turn the queued e-mails into
    /// sent e-mails, with their settings, which are checked when the host starts. This is the one place of the
    /// product that names the system clock; every other class gets the clock through its constructor.
    /// </summary>
    /// <param name="services">The service collection to add the application layer's services to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(instance: TimeProvider.System);
        services.AddSingleton<IServiceStatusService, ServiceStatusService>();
        services.AddAccount();
        services.AddLibrary();
        services.AddResumes();
        services.AddMail();
        return services;
    }
}
