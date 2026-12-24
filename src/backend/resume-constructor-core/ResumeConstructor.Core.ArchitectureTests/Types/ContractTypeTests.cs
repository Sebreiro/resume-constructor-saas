using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using ResumeConstructor.Core.API.Abstractions;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Types;

/// <summary>
/// Proofs of the type rules of the HTTP contract project: its classes are request and response DTOs that are set
/// only through their constructors, and its enums are extensible and have pinned wire names.
/// </summary>
public sealed class ContractTypeTests
{
    /// <summary>
    /// Every public class of the contract project that is not static is named <c>*RequestDto</c> or
    /// <c>*ResponseDto</c>.
    /// </summary>
    [Fact]
    public void Classes_InTheContractProject_AreRequestOrResponseDtos()
    {
        DataClasses()
                .Where(predicate: type => !_dtoSuffixes.Any(predicate: suffix => type.Name.EndsWith(
                        value: suffix,
                        comparisonType: StringComparison.Ordinal)))
                .Select(selector: type => type.FullName)
                .ShouldBeEmpty();
    }

    /// <summary>No DTO of the contract project has a public setter; its constructor sets every property.</summary>
    [Fact]
    public void Properties_OfContractDtos_HaveNoPublicSetter()
    {
        DataClasses()
                .SelectMany(
                        collectionSelector: type => type.GetProperties().Where(predicate: HasPublicSetter),
                        resultSelector: (type, property) => $"{type.FullName}.{property.Name}")
                .ShouldBeEmpty();
    }

    /// <summary>
    /// Every enum of the contract project starts with <c>Unknown = 0</c>, which is never a valid value, and pins
    /// the wire name of every member with <see cref="JsonStringEnumMemberNameAttribute"/>.
    /// </summary>
    [Fact]
    public void Enums_InTheContractProject_StartWithUnknownAndPinEveryName()
    {
        List<string> wrong = [];
        foreach (Type type in ContractTypes().Where(predicate: type => type.IsEnum))
        {
            string? zero = Enum.GetName(enumType: type, value: 0);
            if (!string.Equals(a: zero, b: "Unknown", comparisonType: StringComparison.Ordinal))
            {
                wrong.Add(item: $"{type.FullName}: no Unknown = 0");
            }

            wrong.AddRange(collection: type.GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static)
                    .Where(predicate: field => field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>() is null)
                    .Select(selector: field => $"{type.FullName}.{field.Name}: no pinned name"));
        }

        wrong.ShouldBeEmpty();
    }

    private static readonly string[] _dtoSuffixes = ["RequestDto", "ResponseDto"];

    private static Type[] ContractTypes()
    {
        return typeof(ApiRoutes).Assembly.GetExportedTypes();
    }

    private static IEnumerable<Type> DataClasses()
    {
        return ContractTypes().Where(predicate: type => type.IsClass && !(type.IsAbstract && type.IsSealed));
    }

    private static bool HasPublicSetter(PropertyInfo property)
    {
        return property.SetMethod is { IsPublic: true };
    }
}
