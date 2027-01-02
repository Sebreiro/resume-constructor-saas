using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.API.Json;
using ResumeConstructor.Core.API.Library;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the contract of the library that need no route: the numbers and the names of the levels of a spoken
/// language, how a level passes to and from the use cases, how a request with a level is read, that nothing rates a
/// skill, which types name the moment an item was made, and the names of the ids in the addresses. The levels, the
/// types of a skill and the addresses are read by reflection, so one that no test names is seen too.
/// </summary>
public sealed class LibraryContractTests
{
    /// <summary>
    /// The levels are exactly the seven steps with their numbers, beside the value for no level, and each is written
    /// as its own name.
    /// </summary>
    [Fact]
    public void LanguageLevel_AllValues_AreThePinnedNumbersAndNames()
    {
        (int Number, string Member, string? Name)[] levels =
        [
            .. typeof(LanguageLevel)
                    .GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static)
                    .Select(selector: field => (
                            (int)field.GetValue(obj: null).ShouldBeOfType<LanguageLevel>(),
                            field.Name,
                            field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name)),
        ];

        levels.ShouldBe(expected:
        [
            (0, "Unknown", "Unknown"),
            (1, "A1", "A1"),
            (2, "A2", "A2"),
            (3, "B1", "B1"),
            (4, "B2", "B2"),
            (5, "C1", "C1"),
            (6, "C2", "C2"),
            (7, "Native", "Native"),
        ]);
    }

    /// <summary>A level has the same name in an answer, in a request and in the use cases.</summary>
    /// <param name="number">The number of the level.</param>
    /// <param name="name">Its name.</param>
    [Theory]
    [InlineData(1, "A1")]
    [InlineData(2, "A2")]
    [InlineData(3, "B1")]
    [InlineData(4, "B2")]
    [InlineData(5, "C1")]
    [InlineData(6, "C2")]
    [InlineData(7, "Native")]
    public void LevelNames_EachLevel_KeepsItsNameBothWays(int number, string name)
    {
        MapLevel(method: ToAnAnswer, number: number).ShouldBeOfType<LanguageLevel>().ToString()
                .ShouldBe(expected: name);
        MapLevel(method: FromARequest, number: number).ShouldNotBeNull().ToString().ShouldBe(expected: name);
    }

    /// <summary>
    /// A number that is no level stops an answer. In a request it stays nothing, as a missing level does, so the rule
    /// of a spoken language refuses it. No other level is put in its place.
    /// </summary>
    /// <param name="number">The number.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void LevelNames_NumberThatIsNoLevel_BecomesNoOtherOne(int number)
    {
        Should.Throw<ArgumentOutOfRangeException>(actual: () => MapLevel(method: ToAnAnswer, number: number));
        MapLevel(method: FromARequest, number: number).ShouldBeNull();
        MapLevel(method: FromARequest, number: null).ShouldBeNull();
    }

    /// <summary>
    /// A body without a level, or with none, is read and holds no level, so the rule of the domain can refuse it at
    /// its field.
    /// </summary>
    /// <param name="members">The members of the body beside the version.</param>
    [Theory]
    [InlineData("\"name\":\"Spanish\"")]
    [InlineData("\"name\":\"Spanish\",\"level\":null")]
    public void SpokenLanguageBody_WithoutALevel_HoldsNone(string members)
    {
        EditSpokenLanguageRequestDto edit = Read<EditSpokenLanguageRequestDto>(json: $"{{\"version\":1,{members}}}");
        AddSpokenLanguageRequestDto add = Read<AddSpokenLanguageRequestDto>(
                json: $"{{\"libraryId\":\"{Guid.Empty}\",{members}}}");

        edit.Level.ShouldBeNull();
        add.Level.ShouldBeNull();
    }

    /// <summary>
    /// A level is one of the seven names: a free word, another casing, a number and <c>Unknown</c> are refused.
    /// </summary>
    /// <param name="level">The level as JSON.</param>
    [Theory]
    [InlineData("\"fluent\"")]
    [InlineData("\"a1\"")]
    [InlineData("\"Unknown\"")]
    [InlineData("1")]
    public void SpokenLanguageBody_LevelThatIsNoStep_IsRefused(string level)
    {
        Should.Throw<JsonException>(actual: () => Read<EditSpokenLanguageRequestDto>(
                json: $"{{\"version\":1,\"name\":\"Spanish\",\"level\":{level}}}"));
    }

    /// <summary>
    /// A skill and its group have a name and nothing that rates them: no type of theirs has a level, a rating or a
    /// number of years.
    /// </summary>
    [Fact]
    public void SkillTypes_AllMembers_HoldNoRating()
    {
        string[] types =
        [
            .. LibraryTypes()
                    .Where(predicate: type => type.Name.Contains(
                            value: "Skill",
                            comparisonType: StringComparison.Ordinal))
                    .Select(selector: type => $"{type.Name}: {MembersOf(type: type)}"),
        ];

        types.ShouldBe(
                expected:
                [
                    "SkillResponseDto: Id, Version, CreatedAt, Name",
                    "AddSkillRequestDto: Name",
                    "EditSkillRequestDto: Version, Name",
                    "SkillGroupResponseDto: Id, Version, CreatedAt, Name, Skills",
                    "AddSkillGroupRequestDto: LibraryId, Name",
                    "EditSkillGroupRequestDto: Version, Name",
                ],
                ignoreOrder: true);
    }

    /// <summary>
    /// The answer of each of the 13 kinds of items names the moment the item was made, after its id and its version,
    /// and it is never missing. No request names it, so nobody but the service sets it.
    /// </summary>
    [Fact]
    public void LibraryTypes_MomentOfCreation_IsInEveryItemAndInNoRequest()
    {
        Type[] items =
        [
            .. LibraryTypes().Where(predicate: type => type.Name.EndsWith(
                    value: "ResponseDto",
                    comparisonType: StringComparison.Ordinal) && type.GetProperty(name: "Id") is not null),
        ];
        IEnumerable<Type> others = LibraryTypes().Except(second: items);

        items.Length.ShouldBe(expected: 13);
        items.Select(selector: type => MembersOf(type: type)).ShouldAllBe(elementPredicate: members =>
                members.StartsWith(value: "Id, Version, CreatedAt, ", comparisonType: StringComparison.Ordinal));
        items.Select(selector: type => type.GetProperty(name: "CreatedAt")?.PropertyType)
                .ShouldAllBe(elementPredicate: type => type == typeof(DateTimeOffset));
        others.Where(predicate: type => type.GetProperty(name: "CreatedAt") is not null).ShouldBeEmpty();
    }

    /// <summary>
    /// The schema of every request of the library can be made, which the published document needs as soon as a route
    /// takes the request. A default value that the contract never writes, such as <c>Unknown</c>, would stop it.
    /// </summary>
    [Fact]
    public void LibraryRequests_EachType_HasASchema()
    {
        Type[] requests =
        [
            .. LibraryTypes().Where(predicate: type => type.Name.EndsWith(
                    value: "RequestDto",
                    comparisonType: StringComparison.Ordinal)),
        ];

        requests.ShouldContain(expected: typeof(AddSpokenLanguageRequestDto));
        foreach (Type request in requests)
        {
            Should.NotThrow(
                    action: () => _options.GetJsonSchemaAsNode(type: request),
                    customMessage: request.Name);
        }
    }

    /// <summary>
    /// An id in an address of the library has the name of its kind, which follows from the list it stands behind, and
    /// takes an id only. The walks over the routes find the ids by these names.
    /// </summary>
    [Fact]
    public void LibraryAddresses_EachId_HasTheNameOfItsKind()
    {
        string[] ids =
        [
            .. LibraryAddresses().SelectMany(selector: IdsOf).Distinct(comparer: StringComparer.Ordinal),
        ];

        ids.ShouldBe(expected: _ids, ignoreOrder: true);
    }

    private const string ToAnAnswer = "LevelOf";
    private const string FromARequest = "UseCaseLevelOf";

    private static readonly JsonSerializerOptions _options = CreateOptions();

    /// <summary>Each id of the addresses, after the list it stands behind.</summary>
    private static readonly string[] _ids =
    [
        "contacts/{contactId:guid}",
        "jobs/{jobId:guid}",
        "roles/{roleId:guid}",
        "bullets/{bulletId:guid}",
        "summaries/{summaryId:guid}",
        "education/{educationId:guid}",
        "spoken-languages/{spokenLanguageId:guid}",
        "projects/{projectId:guid}",
        "certifications/{certificationId:guid}",
        "skill-groups/{skillGroupId:guid}",
        "skills/{skillId:guid}",
        "custom-sections/{customSectionId:guid}",
        "custom-items/{customItemId:guid}",
    ];

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(defaults: JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        JsonContract.Configure(options: options);
        return options;
    }

    /// <summary>
    /// Passes a level through the mapping of the service. It is called by its name, because the tests do not reference
    /// the project with the levels of the use cases.
    /// </summary>
    private static object? MapLevel(string method, int? number)
    {
        MethodInfo mapping = typeof(LanguageLevelNames)
                .GetMethod(name: method, bindingAttr: BindingFlags.Static | BindingFlags.NonPublic)
                .ShouldNotBeNull();
        Type parameter = mapping.GetParameters().ShouldHaveSingleItem().ParameterType;
        Type level = Nullable.GetUnderlyingType(nullableType: parameter) ?? parameter;
        object? argument = number is int value ? Enum.ToObject(enumType: level, value: value) : null;
        return mapping.Invoke(
                obj: null,
                invokeAttr: BindingFlags.DoNotWrapExceptions,
                binder: null,
                parameters: [argument],
                culture: null);
    }

    private static T Read<T>(string json)
            where T : class
    {
        return JsonSerializer.Deserialize<T>(json: json, options: _options).ShouldNotBeNull();
    }

    private static IEnumerable<Type> LibraryTypes()
    {
        return typeof(ApiRoutes).Assembly.GetExportedTypes().Where(predicate: type => string.Equals(
                a: type.Namespace,
                b: typeof(LanguageLevel).Namespace,
                comparisonType: StringComparison.Ordinal));
    }

    private static string MembersOf(Type type)
    {
        return string.Join(
                separator: ", ",
                values: type.GetConstructors()
                        .ShouldHaveSingleItem()
                        .GetParameters()
                        .Select(selector: parameter => type.GetProperties().Single(predicate: property => string.Equals(
                                a: property.Name,
                                b: parameter.Name,
                                comparisonType: StringComparison.OrdinalIgnoreCase)).Name));
    }

    private static IEnumerable<string> LibraryAddresses()
    {
        return typeof(ApiRoutes)
                .GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static)
                .Select(selector: field => field.GetRawConstantValue())
                .OfType<string>()
                .Where(predicate: address => address.StartsWith(
                        value: ApiRoutes.Library,
                        comparisonType: StringComparison.Ordinal));
    }

    private static IEnumerable<string> IdsOf(string address)
    {
        string[] parts = address.Split(separator: '/');
        return parts
                .Zip(second: parts.Skip(count: 1))
                .Where(predicate: pair => pair.Second.StartsWith(value: '{'))
                .Select(selector: pair => $"{pair.First}/{pair.Second}");
    }
}
