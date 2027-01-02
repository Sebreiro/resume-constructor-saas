using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using ResumeConstructor.Core.API.Abstractions.Resumes;
using ResumeConstructor.Core.API.Json;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the contract of the resumes that need no route: what an answer about a resume holds, how an item that is
/// shown, left out or only placed is written, and the names of the fixed sections. The members are compared with a
/// written list, so one that is added later needs a decision.
/// </summary>
public sealed class ResumeContractTests
{
    /// <summary>
    /// An item that is shown, one that is left out and one that only has a place are told apart, and a value that is
    /// empty is not in the answer.
    /// </summary>
    [Fact]
    public void ResumeAnswer_ItemRowsOfEachForm_AreToldApart()
    {
        JsonObject written = Write(value: CreateResume(
                items:
                [
                    new ResumeItemResponseDto(itemId: _shownItem, isShown: true, position: null),
                    new ResumeItemResponseDto(itemId: _leftOutItem, isShown: false, position: null),
                    new ResumeItemResponseDto(itemId: _placedItem, isShown: null, position: 2),
                ],
                sections: []));

        written["items"].ShouldNotBeNull().ToJsonString().ShouldBe(
                expected: $$"""[{"itemId":"{{_shownItem}}","isShown":true},"""
                        + $$"""{"itemId":"{{_leftOutItem}}","isShown":false},"""
                        + $$"""{"itemId":"{{_placedItem}}","position":2}]""");
        written["sections"].ShouldNotBeNull().ToJsonString().ShouldBe(expected: "[]");
    }

    /// <summary>
    /// A resume is written with its own values and its rows, and with nothing else: no text of an item, no title and
    /// nothing that the app works out.
    /// </summary>
    [Fact]
    public void ResumeAnswer_EveryValueSet_HasExactlyTheMembersOfTheContract()
    {
        JsonObject written = Write(value: CreateResume(
                items: [new ResumeItemResponseDto(itemId: _shownItem, isShown: true, position: 1)],
                sections: [new ResumeSectionResponseDto(section: FixedSection.Education, position: 0)]));

        NamesOf(node: written).ShouldBe(
                expected: ["id", "name", "version", "createdAt", "revision", "items", "sections"],
                ignoreOrder: true);
        NamesOf(node: written["items"]?[index: 0]).ShouldBe(
                expected: ["itemId", "isShown", "position"],
                ignoreOrder: true);
        NamesOf(node: written["sections"]?[index: 0]).ShouldBe(expected: ["section", "position"], ignoreOrder: true);
    }

    /// <summary>
    /// The list of resumes names the library, and of each resume the id, the name, the version and the moment it was
    /// made, and nothing of what the resume says about items.
    /// </summary>
    [Fact]
    public void ResumesAnswer_EveryValueSet_HasExactlyTheMembersOfTheContract()
    {
        JsonObject written = Write(value: new ResumesResponseDto(
                libraryId: _library,
                resumes:
                [
                    new ResumeListItemResponseDto(id: _resume, name: "Backend", version: 1, createdAt: _createdAt),
                ]));

        NamesOf(node: written).ShouldBe(expected: ["libraryId", "resumes"], ignoreOrder: true);
        NamesOf(node: written["resumes"]?[index: 0]).ShouldBe(
                expected: ["id", "name", "version", "createdAt"],
                ignoreOrder: true);
    }

    /// <summary>
    /// The fixed sections are exactly the seven with their numbers, beside the value for no section, and each is
    /// written as its own name.
    /// </summary>
    [Fact]
    public void FixedSection_AllValues_AreThePinnedNumbersAndNames()
    {
        Enum.GetValues<FixedSection>()
                .Select(selector: section => ((int)section, section.ToString()))
                .ShouldBe(expected:
                [
                    (0, "Unknown"),
                    (1, "Summaries"),
                    (2, "WorkExperience"),
                    (3, "Education"),
                    (4, "Skills"),
                    (5, "Languages"),
                    (6, "Projects"),
                    (7, "Certifications"),
                ]);
        Enum.GetValues<FixedSection>()
                .Where(predicate: section => section is not FixedSection.Unknown)
                .ShouldAllBe(elementPredicate: section => WrittenNameOf(section: section) == section.ToString());
    }

    private static readonly Guid _library = Guid.Parse(input: "0197f0a0-0000-7000-8000-000000000001");
    private static readonly Guid _resume = Guid.Parse(input: "0197f0a0-0000-7000-8000-000000000002");
    private static readonly Guid _shownItem = Guid.Parse(input: "0197f0a0-0000-7000-8000-000000000003");
    private static readonly Guid _leftOutItem = Guid.Parse(input: "0197f0a0-0000-7000-8000-000000000004");
    private static readonly Guid _placedItem = Guid.Parse(input: "0197f0a0-0000-7000-8000-000000000005");

    private static readonly DateTimeOffset _createdAt =
            new(year: 2027, month: 1, day: 2, hour: 9, minute: 30, second: 0, offset: TimeSpan.Zero);

    private static readonly JsonSerializerOptions _options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(defaults: JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        JsonContract.Configure(options: options);
        return options;
    }

    private static ResumeResponseDto CreateResume(
            IReadOnlyList<ResumeItemResponseDto> items,
            IReadOnlyList<ResumeSectionResponseDto> sections)
    {
        return new ResumeResponseDto(
                id: _resume,
                name: "Backend",
                version: 1,
                createdAt: _createdAt,
                revision: 3,
                items: items,
                sections: sections);
    }

    private static JsonObject Write<T>(T value)
            where T : class
    {
        return JsonSerializer.SerializeToNode(value: value, options: _options).ShouldBeOfType<JsonObject>();
    }

    private static string? WrittenNameOf(FixedSection section)
    {
        return JsonSerializer.SerializeToNode(value: section, options: _options)?.GetValue<string>();
    }

    private static IEnumerable<string> NamesOf(JsonNode? node)
    {
        return node.ShouldBeOfType<JsonObject>().Select(selector: member => member.Key);
    }
}
