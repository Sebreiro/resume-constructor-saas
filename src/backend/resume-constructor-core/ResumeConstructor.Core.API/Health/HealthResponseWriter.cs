using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ResumeConstructor.Core.API.Abstractions.Health;

namespace ResumeConstructor.Core.API.Health;

/// <summary>
/// Writes a <see cref="HealthReport"/> as the <c>/health</c> answer, and is the one place that decides the
/// overall status and the status code. Both come from the status and the tags of each check: a check that is
/// <c>Unhealthy</c> and tagged <c>critical</c> makes the answer <c>Unhealthy</c> with 503; a check that is
/// <c>Unhealthy</c> and tagged <c>non-critical</c>, or that is <c>Degraded</c>, makes it <c>Degraded</c> with
/// 200; a check with neither tag, or with both, counts as <c>critical</c>. The body maps only the statuses and
/// the durations into a <see cref="HealthResponseDto"/>, so a check's description, data, exception and tags
/// never reach a client, and it writes no version.
/// </summary>
internal static class HealthResponseWriter
{
    /// <summary>
    /// Sets the status code from the checks and their tags, and writes the report as JSON with the shared HTTP
    /// JSON options, as <c>application/json; charset=utf-8</c>.
    /// </summary>
    /// <param name="context">The HTTP context of the health request.</param>
    /// <param name="report">The health report to write.</param>
    /// <returns>A task that completes when the body is written.</returns>
    internal static Task WriteAsync(HttpContext context, HealthReport report)
    {
        HealthStatus status = OverallStatus(entries: report.Entries.Values);
        context.Response.StatusCode = status == HealthStatus.Unhealthy
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status200OK;
        var response = new HealthResponseDto(
                status: MapStatus(status: status),
                totalDurationMs: ToMilliseconds(duration: report.TotalDuration),
                checks: MapEntries(entries: report.Entries));
        return context.Response.WriteAsJsonAsync(value: response, cancellationToken: context.RequestAborted);
    }

    private const string CriticalTag = "critical";
    private const string NonCriticalTag = "non-critical";

    private static HealthStatus OverallStatus(IEnumerable<HealthReportEntry> entries)
    {
        List<HealthStatus> effects = [.. entries.Select(selector: EffectOf)];
        if (effects.Contains(item: HealthStatus.Unhealthy))
        {
            return HealthStatus.Unhealthy;
        }

        return effects.Contains(item: HealthStatus.Degraded) ? HealthStatus.Degraded : HealthStatus.Healthy;
    }

    private static HealthStatus EffectOf(HealthReportEntry entry)
    {
        if (entry.Status != HealthStatus.Unhealthy)
        {
            return entry.Status;
        }

        return IsNonCritical(tags: entry.Tags) ? HealthStatus.Degraded : HealthStatus.Unhealthy;
    }

    private static bool IsNonCritical(IEnumerable<string> tags)
    {
        var known = new HashSet<string>(collection: tags, comparer: StringComparer.Ordinal);
        return known.Contains(item: NonCriticalTag) && !known.Contains(item: CriticalTag);
    }

    private static Dictionary<string, HealthCheckEntryResponseDto> MapEntries(
            IReadOnlyDictionary<string, HealthReportEntry> entries)
    {
        return entries.ToDictionary(
                keySelector: entry => entry.Key,
                elementSelector: entry => new HealthCheckEntryResponseDto(
                        status: MapStatus(status: entry.Value.Status),
                        durationMs: ToMilliseconds(duration: entry.Value.Duration)),
                comparer: StringComparer.Ordinal);
    }

    private static HealthCheckStatus MapStatus(HealthStatus status)
    {
        return status switch
        {
            HealthStatus.Healthy => HealthCheckStatus.Healthy,
            HealthStatus.Degraded => HealthCheckStatus.Degraded,
            HealthStatus.Unhealthy => HealthCheckStatus.Unhealthy,
            _ => throw new InvalidOperationException(message: $"The health status {status} has no contract value."),
        };
    }

    private static double ToMilliseconds(TimeSpan duration)
    {
        return Math.Round(value: duration.TotalMilliseconds, digits: 1);
    }
}
