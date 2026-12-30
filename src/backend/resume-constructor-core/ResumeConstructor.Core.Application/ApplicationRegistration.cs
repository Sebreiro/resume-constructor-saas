using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Application.Abstractions.ServiceStatus;
using ResumeConstructor.Core.Application.ServiceStatus;

namespace ResumeConstructor.Core.Application;

/// <summary>Registers the application layer's services.</summary>
public static class ApplicationRegistration
{
    /// <summary>Adds the services of the application layer: the service that tells the state of the service.</summary>
    /// <param name="services">The service collection to add the application layer's services to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IServiceStatusService, ServiceStatusService>();
        return services;
    }
}
