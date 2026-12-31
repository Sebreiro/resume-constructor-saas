using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>Registers the use cases of the account.</summary>
internal static class AccountRegistration
{
    /// <summary>
    /// Adds the use cases of the account, one per request, because the account port they ask is one per request:
    /// the sign-up.
    /// </summary>
    /// <param name="services">The service collection to add the use cases to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    internal static IServiceCollection AddAccount(this IServiceCollection services)
    {
        services.AddScoped<ISignUpService, SignUpService>();
        return services;
    }
}
