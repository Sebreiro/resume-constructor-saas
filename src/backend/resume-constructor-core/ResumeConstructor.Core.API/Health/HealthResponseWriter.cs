using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ResumeConstructor.Core.API.Abstractions.Health;

namespace ResumeConstructor.Core.API.Health;

/// <summary>
/// Writes a <see cref="HealthReport"/> as the <c>/health</c> body. It maps only the statuses and the durations
/// into a <see cref="HealthResponseDto"/>, so a check's description, data, exception and tags never reach a client,
/// and it writes no version.
/// </summary>
internal static class HealthResponseWriter
{
    /// <summary>
    /// Writes the report as JSON with the shared HTTP JSON options, as <c>application/json; charset=utf-8</c>.
    /// </summary>
    /// <param name="context">The HTTP context of the health request.</param>
    /// <param name="report">The health report to write.</param>
    /// <returns>A task that completes when the body is written.</returns>
    internal static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var response = new HealthResponseDto(
                status: MapStatus(status: report.Status),
                totalDurationMs: ToMilliseconds(duration: report.TotalDuration),
                checks: MapEntries(entries: report.Entries));
        return context.Response.WriteAsJsonAsync(value: response, cancellationToken: context.RequestAborted);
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
