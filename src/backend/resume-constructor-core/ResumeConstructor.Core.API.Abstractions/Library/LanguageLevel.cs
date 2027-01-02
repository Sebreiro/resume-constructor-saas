using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// How well a person knows a spoken language: a level of the Common European Framework of Reference, or a native
/// speaker. On the wire each value is its pinned name, which equals the C# member name. Values are only ever added,
/// never renamed or removed. A new value is still a change of the published contract: the copy of the contract and the
/// web app are updated before the service sends it.
/// </summary>
public enum LanguageLevel
{
    /// <summary>No level. It is never sent, and no spoken language is stored with it.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The level A1, a beginner.</summary>
    [JsonStringEnumMemberName("A1")]
    A1 = 1,

    /// <summary>The level A2, elementary.</summary>
    [JsonStringEnumMemberName("A2")]
    A2 = 2,

    /// <summary>The level B1, intermediate.</summary>
    [JsonStringEnumMemberName("B1")]
    B1 = 3,

    /// <summary>The level B2, upper intermediate.</summary>
    [JsonStringEnumMemberName("B2")]
    B2 = 4,

    /// <summary>The level C1, advanced.</summary>
    [JsonStringEnumMemberName("C1")]
    C1 = 5,

    /// <summary>The level C2, proficient.</summary>
    [JsonStringEnumMemberName("C2")]
    C2 = 6,

    /// <summary>A native speaker.</summary>
    [JsonStringEnumMemberName("Native")]
    Native = 7,
}
