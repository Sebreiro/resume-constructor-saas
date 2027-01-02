using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Application.Abstractions.Resumes;

namespace ResumeConstructor.Core.Application.Resumes;

/// <summary>Registers the use cases of the resumes.</summary>
internal static class ResumeRegistration
{
    /// <summary>
    /// Adds the use cases of the resumes, one per request. They need the port <c>IResumeStore</c> of the data access
    /// layer and the clock of the host.
    /// </summary>
    /// <param name="services">The service collection to add the use cases to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    internal static IServiceCollection AddResumes(this IServiceCollection services)
    {
        services.AddScoped<IResumeService, ResumeService>();
        return services;
    }
}
