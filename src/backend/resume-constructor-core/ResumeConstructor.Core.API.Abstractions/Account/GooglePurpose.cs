using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// What a sign-in at Google is started for. On the wire each value is its pinned name, which equals the C#
/// member name. Values are only ever added, never renamed or removed. A new value is still a change of the
/// published contract: the copy of the contract and the web app are updated before a client sends a new value.
/// </summary>
public enum GooglePurpose
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The visitor signs in, or signs up, with the Google account.</summary>
    [JsonStringEnumMemberName("SignIn")]
    SignIn = 1,
}
