using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the ban on raw SQL, on the raw objects of the database driver that run it, and on schema creation without
/// migrations. The ban is a list of documentation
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
        string[] bannedIds = BannedEntries.ReadEfCoreIds(listFileName: ListFileName);
        HashSet<string> existingIds =
        [
            .. BannedEntries.ReadEfCoreMethods().Select(selector: BannedEntries.DocumentationId),
        ];

        bannedIds.ShouldNotBeEmpty();
        bannedIds.Where(predicate: id => !existingIds.Contains(item: id)).ShouldBeEmpty();
    }

    /// <summary>
    /// The banned list covers raw SQL and schema creation without migrations: it holds at least twenty-one EF Core
    /// entries, among them the raw SQL method of the migration builder, the commands, the queries and the query
    /// sources that take SQL text, the methods that hand out or take a connection, a command or a transaction of the
    /// database driver, and the members that create the schema from the model. On each EF Core type that the list
    /// names, every public method of these kinds is in the list, so a new overload of a later EF Core version fails
    /// this test until it is banned too.
    /// </summary>
    [Fact]
    public void BannedSymbols_ForEfCore_CoverRawSqlAndSchemaCreation()
    {
        string[] bannedIds = BannedEntries.ReadEfCoreIds(listFileName: ListFileName);
        string[] bannedNames = [.. bannedIds.Select(selector: MethodName)];
        HashSet<string> bannedTypes = [.. bannedIds.Select(selector: TypeName)];

        string[] unbannedIds = [.. BannedEntries.ReadEfCoreMethods()
                .Where(predicate: method => bannedTypes.Contains(item: method.DeclaringType?.FullName ?? string.Empty))
                .Where(predicate: method => IsWayToRawSqlOrSchema(name: method.Name))
                .Select(selector: BannedEntries.DocumentationId)
                .Where(predicate: id => !bannedIds.Contains(value: id, comparer: StringComparer.Ordinal))];

        bannedIds.Length.ShouldBeGreaterThanOrEqualTo(expected: 21);
        bannedNames.ShouldContain(expected: "Sql", comparer: StringComparer.Ordinal);
        foreach (string prefix in _wayPrefixes)
        {
            bannedNames.ShouldContain(
                    elementPredicate: name => name.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal),
                    customMessage: prefix);
        }

        unbannedIds.ShouldBeEmpty();
    }

    private const string ListFileName = "BannedSymbols.txt";

    /// <summary>The starts of the names of the ways the list closes, beside the one of the migration builder.</summary>
    private static readonly string[] _wayPrefixes =
    [
        "ExecuteSql",
        "SqlQuery",
        "FromSql",
        "EnsureCreated",
        "GetDbConnection",
        "SetDbConnection",
        "CreateDbCommand",
        "GetDbTransaction",
    ];

    private static bool IsWayToRawSqlOrSchema(string name)
    {
        return name.Contains(value: "Sql", comparisonType: StringComparison.Ordinal)
                || _wayPrefixes.Any(predicate: prefix => name.StartsWith(
                        value: prefix,
                        comparisonType: StringComparison.Ordinal));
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
}
