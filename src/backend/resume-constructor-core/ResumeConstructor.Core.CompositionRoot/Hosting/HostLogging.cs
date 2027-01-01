using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.CompositionRoot.Hosting;

/// <summary>
/// The rule of the host's logging that is set in code and not in a settings file: the floor under the request
/// lines of the web host.
/// </summary>
internal static class HostLogging
{
    /// <summary>
    /// The category of the web host's own lines for a request, "Request starting" and "Request finished". Both
    /// hold the path and the query of the request.
    /// </summary>
    internal const string RequestLineCategory = "Microsoft.AspNetCore.Hosting.Diagnostics";

    /// <summary>
    /// Keeps the request lines of the web host out of the log: nothing of their category is written below
    /// <see cref="LogLevel.Warning"/>. The callback of a sign-in with Google carries the code and the state
    /// value in its query, so a line with the query of a request would put them in the log. The rules are added
    /// after every rule of the configuration and of the code is read, also when a settings file is read again.
    /// Of two rules that fit a category the one with the longer category wins, and of two equally long ones the
    /// later one, so these rules win over every level rule that a settings file, an environment variable or a
    /// command-line argument sets for the category, by its name or by a pattern with a star. A rule under the
    /// name of a log provider is preferred to every rule without one, so each provider that a rule names gets
    /// the rule of the floor under that name too. The floor silences no other category, and the request log of
    /// the product, which holds the path without the query, stays.
    /// </summary>
    /// <param name="logging">The logging builder of the host.</param>
    /// <returns>The same logging builder.</returns>
    internal static ILoggingBuilder AddRequestLineFloor(this ILoggingBuilder logging)
    {
        logging.Services.PostConfigure<LoggerFilterOptions>(configureOptions: AddTheFloor);
        return logging;
    }

    /// <summary>
    /// The category of the rule: a pattern that fits a category that starts and ends with the name of the
    /// request line category, which is that category alone. It is the longest pattern that fits the category,
    /// so no rule of the configuration is longer.
    /// </summary>
    private const string OnlyTheRequestLineCategory = RequestLineCategory + "*" + RequestLineCategory;

    /// <summary>
    /// Adds the rule of the floor once without a provider and once for every provider name that a rule holds. A
    /// provider that no rule names takes the rule without a provider.
    /// </summary>
    private static void AddTheFloor(LoggerFilterOptions options)
    {
        string?[] providers =
        [
            null,
            .. options.Rules
                    .Select(selector: rule => rule.ProviderName)
                    .OfType<string>()
                    .Distinct(comparer: StringComparer.Ordinal),
        ];
        foreach (string? provider in providers)
        {
            options.Rules.Add(item: new LoggerFilterRule(
                    providerName: provider,
                    categoryName: OnlyTheRequestLineCategory,
                    logLevel: LogLevel.Warning,
                    filter: null));
        }
    }
}
