using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.ServiceStatus;

/// <summary>
/// Whether the service can do its work, as the service status endpoint reports it. On the wire each value is its
/// pinned name, which equals the C# member name. Values are only ever added, never renamed or removed. A new
/// value is still a change of the published contract: the web app checks an answer against the values of its
/// copy of the contract and rejects a value it does not know, so the copy and the web app are updated before the
/// service sends a new value.
/// </summary>
public enum ServiceReadiness
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The service can read its database, and every migration is applied in it.</summary>
    [JsonStringEnumMemberName("Ready")]
    Ready = 1,

    /// <summary>
    /// The service cannot use its database: it does not open, a migration is not applied, or a later build changed it.
    /// </summary>
    [JsonStringEnumMemberName("NotReady")]
    NotReady = 2,
}
