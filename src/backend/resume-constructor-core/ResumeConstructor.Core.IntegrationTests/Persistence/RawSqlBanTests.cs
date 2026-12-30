using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ResumeConstructor.Core.DAL.Persistence;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the ban on raw SQL and on schema creation without migrations. The ban is a list of documentation
/// ids that the compiler reads, and an id that names no member bans nothing and breaks no build. These tests
/// read the real list, which the build copies beside the test assembly, and compare its EF Core entries with
/// the members of the EF Core assemblies that the data access layer uses.
/// </summary>
public sealed class RawSqlBanTests
{
    /// <summary>
    /// Every EF Core entry of the banned list is the documentation id of a method that exists, with its type, its
    /// name and its whole parameter list, in the EF Core assemblies that the data access layer references.
    /// </summary>
    [Fact]
    public void BannedSymbols_ForEfCore_NameMembersThatExist()
    {
        string[] bannedIds = ReadBannedEfCoreIds();
        HashSet<string> existingIds = [.. ReadEfCoreMethods().Select(selector: DocumentationId)];

        bannedIds.ShouldNotBeEmpty();
        bannedIds.Where(predicate: id => !existingIds.Contains(item: id)).ShouldBeEmpty();
    }

    /// <summary>
    /// The banned list covers raw SQL and schema creation without migrations: it holds at least seventeen EF Core
    /// entries, among them the raw SQL method of the migration builder, the commands, the queries and the query
    /// sources that take SQL text, and the members that create the schema from the model. On each EF Core type
    /// that the list names, every public method that takes SQL text or creates the schema is in the list, so a
    /// new overload of a later EF Core version fails this test until it is banned too.
    /// </summary>
    [Fact]
    public void BannedSymbols_ForEfCore_CoverRawSqlAndSchemaCreation()
    {
        string[] bannedIds = ReadBannedEfCoreIds();
        string[] bannedNames = [.. bannedIds.Select(selector: MethodName)];
        HashSet<string> bannedTypes = [.. bannedIds.Select(selector: TypeName)];

        string[] unbannedIds = [.. ReadEfCoreMethods()
                .Where(predicate: method => bannedTypes.Contains(item: method.DeclaringType?.FullName ?? string.Empty))
                .Where(predicate: method => TakesSqlOrCreatesSchema(name: method.Name))
                .Select(selector: DocumentationId)
                .Where(predicate: id => !bannedIds.Contains(value: id, comparer: StringComparer.Ordinal))];

        bannedIds.Length.ShouldBeGreaterThanOrEqualTo(expected: 17);
        bannedNames.ShouldContain(expected: "Sql", comparer: StringComparer.Ordinal);
        foreach (string prefix in (string[])["ExecuteSql", "SqlQuery", "FromSql", "EnsureCreated"])
        {
            bannedNames.ShouldContain(
                    elementPredicate: name => name.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal),
                    customMessage: prefix);
        }

        unbannedIds.ShouldBeEmpty();
    }

    private const string ListFileName = "BannedSymbols.txt";
    private const string EfCoreNamespace = "Microsoft.EntityFrameworkCore";
    private const string EfCoreMethodPrefix = "M:" + EfCoreNamespace;

    private const BindingFlags DeclaredPublicMethods =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static string[] ReadBannedEfCoreIds()
    {
        string path = Path.Combine(path1: AppContext.BaseDirectory, path2: ListFileName);
        return [.. File.ReadAllLines(path: path)
                .Where(predicate: line => line.StartsWith(
                        value: EfCoreMethodPrefix,
                        comparisonType: StringComparison.Ordinal))
                .Select(selector: line => line.Split(separator: ';', count: 2)[0])];
    }

    private static MethodInfo[] ReadEfCoreMethods()
    {
        return [.. typeof(ResumeDbContext).Assembly.GetReferencedAssemblies()
                .Where(predicate: name => name.Name is not null && name.Name.StartsWith(
                        value: EfCoreNamespace,
                        comparisonType: StringComparison.Ordinal))
                .Select(selector: name => Assembly.Load(assemblyRef: name))
                .SelectMany(selector: assembly => assembly.GetExportedTypes())
                .SelectMany(selector: type => type.GetMethods(bindingAttr: DeclaredPublicMethods))];
    }

    private static bool TakesSqlOrCreatesSchema(string name)
    {
        return name.Contains(value: "Sql", comparisonType: StringComparison.Ordinal)
                || name.StartsWith(value: "EnsureCreated", comparisonType: StringComparison.Ordinal);
    }

    private static string MemberPart(string id)
    {
        return id.Split(separator: '(', count: 2)[0];
    }

    private static string MethodName(string id)
    {
        string member = MemberPart(id: id);
        return member[(member.LastIndexOf(value: '.') + 1)..].Split(separator: '`', count: 2)[0];
    }

    private static string TypeName(string id)
    {
        string member = MemberPart(id: id);
        return member["M:".Length..member.LastIndexOf(value: '.')];
    }

    private static string DocumentationId(MethodInfo method)
    {
        string arity = method.IsGenericMethodDefinition
                ? $"``{method.GetGenericArguments().Length}"
                : string.Empty;
        ParameterInfo[] parameters = method.GetParameters();
        string parameterList = parameters.Length == 0
                ? string.Empty
                : $"({string.Join(separator: ',', values: parameters.Select(selector: TypeIdOfParameter))})";
        return $"M:{method.DeclaringType?.FullName}.{method.Name}{arity}{parameterList}";
    }

    private static string TypeIdOfParameter(ParameterInfo parameter)
    {
        return TypeId(type: parameter.ParameterType);
    }

    private static string TypeId(Type type)
    {
        if (type.IsGenericMethodParameter)
        {
            return $"``{type.GenericParameterPosition}";
        }

        if (type.IsGenericTypeParameter)
        {
            return $"`{type.GenericParameterPosition}";
        }

        if (type.GetElementType() is Type elementType)
        {
            return TypeId(type: elementType) + (type.IsArray ? "[]" : "@");
        }

        if (!type.IsGenericType)
        {
            return type.FullName ?? type.Name;
        }

        string definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
        IEnumerable<string> arguments = type.GetGenericArguments().Select(selector: TypeId);
        return $"{definition.Split(separator: '`', count: 2)[0]}{{{string.Join(separator: ',', values: arguments)}}}";
    }
}
