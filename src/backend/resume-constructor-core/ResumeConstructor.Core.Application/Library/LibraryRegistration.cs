using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>Registers the use cases of the library.</summary>
internal static class LibraryRegistration
{
    /// <summary>
    /// Adds the use cases of the library, one per request, with <see cref="LibraryChangeRunner"/>, through which
    /// each of them changes a library. They need the port <c>ILibraryStore</c> of the data access layer and the
    /// clock of the host. <see cref="ApplicationRegistration.AddApplication"/> does not call this method yet,
    /// because a host checks its services when it is built and nothing implements that port so far.
    /// </summary>
    /// <param name="services">The service collection to add the use cases to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    internal static IServiceCollection AddLibrary(this IServiceCollection services)
    {
        services.AddScoped<LibraryChangeRunner>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IBulletService, BulletService>();
        return services;
    }
}
