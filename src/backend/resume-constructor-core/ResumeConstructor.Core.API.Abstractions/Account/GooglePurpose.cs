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

    /// <summary>
    /// The signed-in user connects the Google account to the account of the session, as a second way to sign
    /// in. It needs a session, and it keeps no return path: a connect ends on the account page.
    /// </summary>
    [JsonStringEnumMemberName("Connect")]
    Connect = 2,
}
