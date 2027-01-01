using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// What a contact is. On the wire each value is its pinned name, which equals the C# member name. Values are only
/// ever added, never renamed or removed. A new value is still a change of the published contract: the copy of the
/// contract and the web app are updated before the service sends it.
/// </summary>
public enum ContactType
{
    /// <summary>Not a valid value. It is never sent, and no contact is stored with it.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>An e-mail address.</summary>
    [JsonStringEnumMemberName("Email")]
    Email = 1,

    /// <summary>A phone number.</summary>
    [JsonStringEnumMemberName("Phone")]
    Phone = 2,

    /// <summary>The address of a page on LinkedIn.</summary>
    [JsonStringEnumMemberName("LinkedIn")]
    LinkedIn = 3,

    /// <summary>The address of a page on GitHub.</summary>
    [JsonStringEnumMemberName("GitHub")]
    GitHub = 4,

    /// <summary>The address of a website.</summary>
    [JsonStringEnumMemberName("Website")]
    Website = 5,

    /// <summary>The address of any other page, which a label names.</summary>
    [JsonStringEnumMemberName("Other")]
    Other = 6,
}
