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
    /// value in its query, so a line with the query of a request would put them in the log. The method adds
    /// one filter rule, after the rules of the configuration. Of two rules that fit a category the one with
    /// the longer category wins, and of two equally long ones the later one, so this rule wins over every
    /// level rule that a settings file, an environment variable or a command-line argument sets for the
    /// category, by its name or by a pattern with a star. It silences no other category, and the request log
    /// of the product, which holds the path without the query, stays. A rule under a named log provider is
    /// more specific than any rule without a provider and still wins over this one.
    /// </summary>
    /// <param name="logging">The logging builder of the host, after its configuration is loaded.</param>
    /// <returns>The same logging builder.</returns>
    internal static ILoggingBuilder AddRequestLineFloor(this ILoggingBuilder logging)
    {
        return logging.AddFilter(category: OnlyTheRequestLineCategory, level: LogLevel.Warning);
    }

    /// <summary>
    /// The category of the rule: a pattern that fits a category that starts and ends with the name of the
    /// request line category, which is that category alone. It is the longest pattern that fits the category,
    /// so no rule of the configuration is longer.
    /// </summary>
    private const string OnlyTheRequestLineCategory = RequestLineCategory + "*" + RequestLineCategory;
}
