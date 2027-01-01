using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// Whether a sign-up with Google is pending in the browser that asks. On the wire each value is its pinned
/// name, which equals the C# member name. Values are only ever added, never renamed or removed. A new value is
/// still a change of the published contract: the web app checks an answer against the values of its copy of the
/// contract and rejects a value it does not know, so the copy and the web app are updated before the service
/// sends a new value.
/// </summary>
public enum GooglePendingSignUpState
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>
    /// The browser came back from a sign-in at Google with a Google account no account is linked to, and the
    /// sign-up that started there can still be finished.
    /// </summary>
    [JsonStringEnumMemberName("Pending")]
    Pending = 1,

    /// <summary>
    /// No sign-up with Google is pending in the browser: none was started, it was finished, or it is too old.
    /// </summary>
    [JsonStringEnumMemberName("None")]
    None = 2,
}
