using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Integration.Abstractions.Mail;

namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>Registers the local mail catcher's services.</summary>
public static class MailCatcherRegistration
{
    /// <summary>
    /// The name of the local mail catcher as a mail adapter. A host uses the catcher only when its setting
    /// <c>Mail:Adapter</c> holds this name.
    /// </summary>
    public const string AdapterName = "LocalCatcher";

    /// <summary>
    /// Adds the local mail catcher as the mail port of the product, one for the whole host: it writes each e-mail
    /// as one file into the folder of the setting <c>MailCatcher:Folder</c> and sends nothing over a network. The
    /// settings are checked when the host starts: a host whose setting <c>Mail:Adapter</c> does not name the
    /// catcher, or whose folder is missing or blank, does not start, and the error names the setting. The catcher
    /// comes with its health check, registered under the name <c>mail</c> and tagged <c>non-critical</c>: a
    /// folder that cannot be made degrades the health endpoint and does not fail it.
    /// </summary>
    /// <param name="services">The service collection to add the catcher's services to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddMailCatcher(this IServiceCollection services)
    {
        services.AddOptions<MailCatcherOptions>()
                .BindConfiguration(
                        configSectionPath: MailCatcherOptions.MailSection,
                        configureBinder: BindPrivateSetters)
                .BindConfiguration(
                        configSectionPath: MailCatcherOptions.CatcherSection,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MailCatcherOptions>, MailCatcherOptionsValidator>();
        services.AddSingleton<IMailSender, LocalMailCatcher>();
        services.AddHealthChecks().AddCheck<MailCatcherHealthCheck>(
                name: MailCatcherHealthCheck.Name,
                tags: [MailCatcherHealthCheck.Tag]);
        return services;
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
