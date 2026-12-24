using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Health;

/// <summary>
/// The body of <c>GET /health</c>: the overall status, the total duration and one entry per health check.
/// It holds only these fields, so no check description, exception, tag or version reaches a client.
/// </summary>
public sealed class HealthResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="HealthResponseDto"/> class.</summary>
    /// <param name="status">The overall status, the worst status of any check.</param>
    /// <param name="totalDurationMs">How long all checks took together, in milliseconds.</param>
    /// <param name="checks">One entry per health check, keyed by the check's name, such as <c>database</c>.</param>
    public HealthResponseDto(
            HealthCheckStatus status,
            double totalDurationMs,
            IReadOnlyDictionary<string, HealthCheckEntryResponseDto> checks)
    {
        Status = status;
        TotalDurationMs = totalDurationMs;
        Checks = checks;
    }

    /// <summary>Gets the overall status, the worst status of any check.</summary>
    public HealthCheckStatus Status { get; private set; }

    /// <summary>Gets how long all checks took together, in milliseconds.</summary>
    public double TotalDurationMs { get; private set; }

    /// <summary>Gets one entry per health check, keyed by the check's name, such as <c>database</c>.</summary>
    public IReadOnlyDictionary<string, HealthCheckEntryResponseDto> Checks { get; private set; }
}
