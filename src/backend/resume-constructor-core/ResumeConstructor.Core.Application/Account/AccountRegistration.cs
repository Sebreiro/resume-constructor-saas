using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>Registers the use cases of the account.</summary>
internal static class AccountRegistration
{
    /// <summary>
    /// Adds the use cases of the account, one per request, because the account ports they ask are one per request:
    /// the sign-up, the sign-in, the session, the verification of an address, the password reset, the sign-in
    /// with Google, which asks the identity port, the sign-up with Google, the connect of a Google account to
    /// a signed-in account, which asks the identity port too, and the ways to sign in, with
    /// <see cref="AccountMailRequest"/>, through which a use case queues an e-mail a user asks for. It also binds
    /// the settings they read:
    /// <see cref="AccountOptions"/> from the section <c>Account</c> and <see cref="DocumentOptions"/> from the
    /// section <c>Documents</c>. Both are checked when the host starts, so a host with a password length or a mail
    /// interval out of range, or with a blank version name of a document, does not start.
    /// </summary>
    /// <param name="services">The service collection to add the use cases to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    internal static IServiceCollection AddAccount(this IServiceCollection services)
    {
        services.AddOptions<AccountOptions>()
                .BindConfiguration(configSectionPath: AccountOptions.SectionName, configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AccountOptions>, AccountOptionsValidator>();
        services.AddOptions<DocumentOptions>()
                .BindConfiguration(configSectionPath: DocumentOptions.SectionName, configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DocumentOptions>, DocumentOptionsValidator>();
        services.AddScoped<ISignUpService, SignUpService>();
        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IEmailVerificationService, EmailVerificationService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IGoogleSignInService, GoogleSignInService>();
        services.AddScoped<IGoogleSignUpService, GoogleSignUpService>();
        services.AddScoped<IGoogleConnectService, GoogleConnectService>();
        services.AddScoped<ISignInMethodsService, SignInMethodsService>();
        services.AddScoped<AccountMailRequest>();
        return services;
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
