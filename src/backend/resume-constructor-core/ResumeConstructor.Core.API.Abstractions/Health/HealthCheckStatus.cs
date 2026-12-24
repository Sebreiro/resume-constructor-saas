using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Health;

/// <summary>
/// The status of the service or of one of its health checks, as the health endpoint reports it. On the wire each
/// value is its pinned name, which equals the C# member name. The enum is extensible: values are only ever added,
/// so a client maps a value it does not know to its own fallback.
/// </summary>
public enum HealthCheckStatus
{
    /// <summary>Not a valid status. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The service or the check works.</summary>
    [JsonStringEnumMemberName("Healthy")]
    Healthy = 1,

    /// <summary>The service or the check works, but with reduced capacity.</summary>
    [JsonStringEnumMemberName("Degraded")]
    Degraded = 2,

    /// <summary>The service or the check does not work.</summary>
    [JsonStringEnumMemberName("Unhealthy")]
    Unhealthy = 3,
}
