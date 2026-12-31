using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Problems;

/// <summary>
/// Which rule a field of a request breaks, as the member <c>code</c> of a field error. A client shows its own
/// text for the code. On the wire each value is its pinned name, which equals the C# member name. Values are only
/// ever added, never renamed or removed. A new value is still a change of the published contract: the web app
/// checks an answer against the values of its copy of the contract, so the copy and the web app are updated
/// before the service sends a new value.
/// </summary>
public enum FieldErrorCode
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The field is empty, or a box that has to be ticked is not ticked.</summary>
    [JsonStringEnumMemberName("Required")]
    Required = 1,

    /// <summary>The field is not an e-mail address.</summary>
    [JsonStringEnumMemberName("InvalidEmail")]
    InvalidEmail = 2,

    /// <summary>The field is shorter than the least length, which the field error carries as its limit.</summary>
    [JsonStringEnumMemberName("TooShort")]
    TooShort = 3,

    /// <summary>The field is longer than the greatest length, which the field error carries as its limit.</summary>
    [JsonStringEnumMemberName("TooLong")]
    TooLong = 4,

    /// <summary>The field holds a value that is not allowed, for a reason no other code names.</summary>
    [JsonStringEnumMemberName("Invalid")]
    Invalid = 5,
}
