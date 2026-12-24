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
/// Proofs of the type rules of the HTTP contract project: it holds only request and response DTOs that are set
/// through their constructors, enums that are extensible and have pinned wire names, and constants.
/// </summary>
public sealed class ContractTypeTests
{
    /// <summary>
    /// Every public type of the contract project is a class named <c>*RequestDto</c> or <c>*ResponseDto</c>, an
    /// enum, or a static class whose public members are all constants. A struct, an interface, a delegate or a
    /// class with behaviour is not part of the contract.
    /// </summary>
    [Fact]
    public void Types_InTheContractProject_AreDtosEnumsOrConstantHolders()
    {
        ContractTypes()
                .Where(predicate: type => !type.IsEnum && !IsDto(type: type) && !IsConstantHolder(type: type))
                .Select(selector: type => type.FullName)
                .ShouldBeEmpty();
    }

    /// <summary>No DTO of the contract project has a public field or a property with a public setter.</summary>
    [Fact]
    public void Members_OfContractDtos_AreNotPubliclySettable()
    {
        List<string> wrong = [];
        foreach (Type type in ContractTypes().Where(predicate: IsDto))
        {
            wrong.AddRange(collection: type.GetProperties()
                    .Where(predicate: property => property.SetMethod is { IsPublic: true })
                    .Select(selector: property => $"{type.FullName}.{property.Name}: a public setter"));
            wrong.AddRange(collection: type.GetFields()
                    .Select(selector: field => $"{type.FullName}.{field.Name}: a public field"));
        }

        wrong.ShouldBeEmpty();
    }

    /// <summary>
    /// Every DTO of the contract project has exactly one public constructor, and that constructor has a parameter
    /// for every public property, so a DTO cannot be created half set.
    /// </summary>
    [Fact]
    public void Constructors_OfContractDtos_TakeEveryProperty()
    {
        List<string> wrong = [];
        foreach (Type type in ContractTypes().Where(predicate: IsDto))
        {
            ConstructorInfo[] constructors = type.GetConstructors();
            if (constructors.Length != 1)
            {
                wrong.Add(item: $"{type.FullName}: {constructors.Length} public constructors");
                continue;
            }

            wrong.AddRange(collection: type.GetProperties()
                    .Where(predicate: property => !HasParameter(constructor: constructors[0], name: property.Name))
                    .Select(selector: property => $"{type.FullName}.{property.Name}: no constructor parameter"));
        }

        wrong.ShouldBeEmpty();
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

    private const BindingFlags DeclaredPublic =
            BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static readonly string[] _dtoSuffixes = ["RequestDto", "ResponseDto"];

    private static Type[] ContractTypes()
    {
        Type[] types = typeof(ApiRoutes).Assembly.GetExportedTypes();
        types.ShouldNotBeEmpty();
        return types;
    }

    private static bool IsDto(Type type)
    {
        return type.IsClass
                && !type.IsAbstract
                && _dtoSuffixes.Any(predicate: suffix => type.Name.EndsWith(
                        value: suffix,
                        comparisonType: StringComparison.Ordinal));
    }

    private static bool IsConstantHolder(Type type)
    {
        return type.IsClass
                && type.IsAbstract
                && type.IsSealed
                && type.GetMembers(bindingAttr: DeclaredPublic).All(predicate: member => member is FieldInfo
                {
                    IsLiteral: true,
                });
    }

    private static bool HasParameter(ConstructorInfo constructor, string name)
    {
        return constructor.GetParameters().Any(predicate: parameter => string.Equals(
                a: parameter.Name,
                b: name,
                comparisonType: StringComparison.OrdinalIgnoreCase));
    }
}
