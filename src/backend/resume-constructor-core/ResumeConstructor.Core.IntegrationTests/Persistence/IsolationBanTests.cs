using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the two bans that keep the data of one account from another: a query may not lift a query filter,
/// and no write may go past the save of the context. The ban is a list of documentation ids that the compiler
/// reads, and an id that names no member bans nothing and breaks no build. These tests read the real list of
/// the isolation, which the build copies beside the test assembly.
/// </summary>
public sealed class IsolationBanTests
{
    /// <summary>
    /// The list of the isolation holds six EF Core entries, and each is the documentation id of a method that
    /// exists, with its type, its name and its whole parameter list.
    /// </summary>
    [Fact]
    public void IsolationList_EveryEntityFrameworkEntry_NamesAMethodThatExists()
    {
        string[] bannedIds = BannedEntries.ReadEfCoreIds(listFileName: ListFileName);
        HashSet<string> existingIds =
        [
            .. BannedEntries.ReadEfCoreMethods().Select(selector: BannedEntries.DocumentationId),
        ];

        bannedIds.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 6);
        bannedIds.Where(predicate: id => !existingIds.Contains(item: id)).ShouldBeEmpty();
    }

    /// <summary>
    /// Every public EF Core method that lifts a query filter or writes in bulk is in the list, so a new
    /// overload of a later EF Core version fails this test until it is banned too.
    /// </summary>
    [Fact]
    public void IsolationList_EveryOverloadThatLiftsAFilterOrWritesInBulk_IsListed()
    {
        string[] bannedIds = BannedEntries.ReadEfCoreIds(listFileName: ListFileName);

        string[] waysAround =
        [
            .. BannedEntries.ReadEfCoreMethods()
                    .Where(predicate: method => _namesOfWaysAround.Contains(item: method.Name))
                    .Select(selector: BannedEntries.DocumentationId),
        ];

        waysAround.ShouldNotBeEmpty();
        waysAround.Where(predicate: id => !bannedIds.Contains(value: id, comparer: StringComparer.Ordinal))
                .ShouldBeEmpty();
    }

    private const string ListFileName = "BannedSymbols.Isolation.txt";

    private static readonly HashSet<string> _namesOfWaysAround = new(comparer: StringComparer.Ordinal)
    {
        "IgnoreQueryFilters",
        "ExecuteUpdate",
        "ExecuteUpdateAsync",
        "ExecuteDelete",
        "ExecuteDeleteAsync",
    };
}
