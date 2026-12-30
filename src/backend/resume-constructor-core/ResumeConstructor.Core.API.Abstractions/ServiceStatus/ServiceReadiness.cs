using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.ServiceStatus;

/// <summary>
/// Whether the service can do its work, as the service status endpoint reports it. On the wire each value is its
/// pinned name, which equals the C# member name. The enum is extensible: values are only ever added, so a client
/// maps a value it does not know to its own fallback.
/// </summary>
public enum ServiceReadiness
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The service can read its database, and every migration is applied in it.</summary>
    [JsonStringEnumMemberName("Ready")]
    Ready = 1,

    /// <summary>The service cannot read its database: it does not open, or a migration is not applied.</summary>
    [JsonStringEnumMemberName("NotReady")]
    NotReady = 2,
}
