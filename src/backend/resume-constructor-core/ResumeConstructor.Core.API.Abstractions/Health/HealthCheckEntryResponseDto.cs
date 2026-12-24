namespace ResumeConstructor.Core.API.Abstractions.Health;

/// <summary>
/// The result of one health check in the <c>GET /health</c> body: its status and its duration, nothing else.
/// </summary>
public sealed class HealthCheckEntryResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="HealthCheckEntryResponseDto"/> class.</summary>
    /// <param name="status">The status of the check.</param>
    /// <param name="durationMs">How long the check took, in milliseconds.</param>
    public HealthCheckEntryResponseDto(HealthCheckStatus status, double durationMs)
    {
        Status = status;
        DurationMs = durationMs;
    }

    /// <summary>Gets the status of the check.</summary>
    public HealthCheckStatus Status { get; private set; }

    /// <summary>Gets how long the check took, in milliseconds.</summary>
    public double DurationMs { get; private set; }
}
