using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// A section that every resume can have. A section the user made is no value here: it is an item of the library and is
/// named by its id. On the wire each value is its pinned name, which equals the C# member name. Values are only ever
/// added, never renamed or removed. A new value is still a change of the published contract: the copy of the contract
/// and the web app are updated before the service sends it.
/// </summary>
public enum FixedSection
{
    /// <summary>No section. It is never sent and never accepted.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The summaries.</summary>
    [JsonStringEnumMemberName("Summaries")]
    Summaries = 1,

    /// <summary>The jobs with their roles and bullets.</summary>
    [JsonStringEnumMemberName("WorkExperience")]
    WorkExperience = 2,

    /// <summary>The education entries.</summary>
    [JsonStringEnumMemberName("Education")]
    Education = 3,

    /// <summary>The skill groups with their skills.</summary>
    [JsonStringEnumMemberName("Skills")]
    Skills = 4,

    /// <summary>The spoken languages.</summary>
    [JsonStringEnumMemberName("Languages")]
    Languages = 5,

    /// <summary>The projects.</summary>
    [JsonStringEnumMemberName("Projects")]
    Projects = 6,

    /// <summary>The certifications.</summary>
    [JsonStringEnumMemberName("Certifications")]
    Certifications = 7,
}
