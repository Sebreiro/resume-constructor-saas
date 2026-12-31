using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// Whether the caller of the session endpoint is signed in. On the wire each value is its pinned name, which
/// equals the C# member name. Values are only ever added, never renamed or removed. A new value is still a change
/// of the published contract: the web app checks an answer against the values of its copy of the contract and
/// rejects a value it does not know, so the copy and the web app are updated before the service sends a new
/// value.
/// </summary>
public enum SessionState
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The request carries the session of an account that exists.</summary>
    [JsonStringEnumMemberName("SignedIn")]
    SignedIn = 1,

    /// <summary>
    /// The request carries no session, a session that cannot be read, or the session of an account that is gone.
    /// </summary>
    [JsonStringEnumMemberName("SignedOut")]
    SignedOut = 2,
}
