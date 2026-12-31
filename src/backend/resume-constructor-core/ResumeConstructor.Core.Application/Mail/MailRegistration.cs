using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>Registers the services that turn the queued e-mails into sent e-mails.</summary>
internal static class MailRegistration
{
    /// <summary>
    /// Adds the services of the e-mails: the settings of the sender and of the mail worker from the section
    /// <c>Mail</c> and the public address of the app from the setting <c>App:PublicAddress</c>, both checked when
    /// the host starts, so a host without a sender or without a usable public address does not start; the texts
    /// of the e-mails and the builder of their links, one of each for the whole host; the composer of an e-mail
    /// and the sender that runs one pass over the queue, one of each per unit of work, because the account port
    /// they ask is one per unit of work; the signal by which a use case tells the worker that it queued an
    /// e-mail, one for the whole host; and the hosted worker that runs a pass after each wait on the signal. The
    /// worker starts in the order the hosted services were added, so the layer is added after the data access
    /// layer, whose step migrates the database first.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    internal static IServiceCollection AddMail(this IServiceCollection services)
    {
        services.AddOptions<MailOptions>()
                .BindConfiguration(configSectionPath: MailOptions.SectionName, configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MailOptions>, MailOptionsValidator>();
        services.AddOptions<PublicAddressOptions>()
                .BindConfiguration(
                        configSectionPath: PublicAddressOptions.SectionName,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<PublicAddressOptions>, PublicAddressOptionsValidator>();
        services.AddSingleton<MailTexts>();
        services.AddSingleton<MailLinkBuilder>();
        services.AddScoped<MailComposer>();
        services.AddScoped<OutboxSender>();
        services.AddSingleton<OutboxSignal>();
        services.AddHostedService<OutboxWorker>();
        return services;
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
