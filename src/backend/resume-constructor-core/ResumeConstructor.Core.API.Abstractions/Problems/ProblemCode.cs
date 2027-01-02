using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Problems;

/// <summary>
/// Why a request was refused, as the member <c>code</c> of an error answer. A client decides what to show by
/// this code, and never by the title or the detail of the answer. On the wire each value is its pinned name,
/// which equals the C# member name. Values are only ever added, never renamed or removed. A new value is still a
/// change of the published contract: the web app checks an answer against the values of its copy of the contract,
/// so the copy and the web app are updated before the service sends a new value.
/// </summary>
public enum ProblemCode
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>A value of the request breaks a rule; the member <c>errors</c> names each field and its rule.</summary>
    [JsonStringEnumMemberName("ValidationFailed")]
    ValidationFailed = 1,

    /// <summary>The e-mail address or the password of a sign-in is wrong; the answer does not say which.</summary>
    [JsonStringEnumMemberName("InvalidCredentials")]
    InvalidCredentials = 2,

    /// <summary>The call needs a session and the caller has none, or the session has ended.</summary>
    [JsonStringEnumMemberName("NotSignedIn")]
    NotSignedIn = 3,

    /// <summary>The password of a sign-in is right and the e-mail address of the account is not verified yet.</summary>
    [JsonStringEnumMemberName("EmailNotVerified")]
    EmailNotVerified = 4,

    /// <summary>
    /// The request names a version of the terms of service or of the privacy policy that is not the current one.
    /// </summary>
    [JsonStringEnumMemberName("DocumentsChanged")]
    DocumentsChanged = 5,

    /// <summary>The link of an e-mail is used up, too old or broken; the answer does not say which.</summary>
    [JsonStringEnumMemberName("LinkInvalid")]
    LinkInvalid = 6,

    /// <summary>The caller sent too many requests, or tried too often, and has to wait.</summary>
    [JsonStringEnumMemberName("RateLimited")]
    RateLimited = 7,

    /// <summary>
    /// A request that changes something came without the request header that every call of the app carries.
    /// </summary>
    [JsonStringEnumMemberName("RequestHeaderMissing")]
    RequestHeaderMissing = 8,

    /// <summary>
    /// The password or the Google link cannot be removed, because it is the last way to sign in to the account.
    /// </summary>
    [JsonStringEnumMemberName("LastSignInMethod")]
    LastSignInMethod = 9,

    /// <summary>A password cannot be added, because the account already has one.</summary>
    [JsonStringEnumMemberName("PasswordAlreadySet")]
    PasswordAlreadySet = 10,

    /// <summary>A Google account cannot be connected, because the account already has a Google link.</summary>
    [JsonStringEnumMemberName("GoogleAlreadyConnected")]
    GoogleAlreadyConnected = 11,

    /// <summary>The Google sign-up cannot be finished, because the pending sign-up is missing or too old.</summary>
    [JsonStringEnumMemberName("GoogleSignUpExpired")]
    GoogleSignUpExpired = 12,

    /// <summary>The item does not exist, is deleted or is not the caller's; the answer does not say which.</summary>
    [JsonStringEnumMemberName("NotFound")]
    NotFound = 13,

    /// <summary>The item was changed after the caller read it, so nothing was saved.</summary>
    [JsonStringEnumMemberName("ItemChanged")]
    ItemChanged = 14,

    /// <summary>The new order of a list leaves out an item the list has, so nothing was saved.</summary>
    [JsonStringEnumMemberName("OrderChanged")]
    OrderChanged = 15,

    /// <summary>A role cannot be deleted, because it is the last role of its job.</summary>
    [JsonStringEnumMemberName("LastRole")]
    LastRole = 16,

    /// <summary>An item cannot be added, because its list holds as many items as a list may have.</summary>
    [JsonStringEnumMemberName("ListFull")]
    ListFull = 17,

    /// <summary>An item cannot be added, because the library holds as many items as a library may have.</summary>
    [JsonStringEnumMemberName("LibraryFull")]
    LibraryFull = 18,
}
