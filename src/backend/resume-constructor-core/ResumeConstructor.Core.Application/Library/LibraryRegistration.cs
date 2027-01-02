using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>Registers the use cases of the library.</summary>
internal static class LibraryRegistration
{
    /// <summary>
    /// Adds the use cases of the library, one per request, with <see cref="LibraryChangeRunner"/>, through which
    /// each of them changes a library. They need the port <c>ILibraryStore</c> of the data access layer and the
    /// clock of the host.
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
        services.AddScoped<ISummaryService, SummaryService>();
        services.AddScoped<IEducationService, EducationService>();
        services.AddScoped<ISpokenLanguageService, SpokenLanguageService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ICertificationService, CertificationService>();
        services.AddScoped<ISkillGroupService, SkillGroupService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<ICustomSectionService, CustomSectionService>();
        services.AddScoped<ICustomItemService, CustomItemService>();
        return services;
    }
}
