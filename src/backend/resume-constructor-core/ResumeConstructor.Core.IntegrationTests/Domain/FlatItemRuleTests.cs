using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the kinds that stand directly in the library and have nothing under them, called directly: what each of
/// them holds, what it refuses, and that a library adds, edits, moves and deletes it as every other kind.
/// </summary>
public sealed class FlatItemRuleTests
{
    /// <summary>The number of a level is stored, so it never changes.</summary>
    /// <param name="number">The stored number.</param>
    /// <param name="level">The name of the level.</param>
    [Theory]
    [InlineData(1, "A1")]
    [InlineData(2, "A2")]
    [InlineData(3, "B1")]
    [InlineData(4, "B2")]
    [InlineData(5, "C1")]
    [InlineData(6, "C2")]
    [InlineData(7, "Native")]
    public void LanguageLevel_StoredNumber_NamesTheSame(int number, string level)
    {
        ((LanguageLevel)number).ToString().ShouldBe(expected: level);
    }

    /// <summary>There are seven levels and no one that stands for a missing level.</summary>
    [Fact]
    public void LanguageLevel_All_AreTheSevenPinnedOnes()
    {
        Enum.GetValues<LanguageLevel>()
                .Select(selector: level => (int)level)
                .ShouldBe(expected: Enumerable.Range(start: 1, count: 7));
    }

    /// <summary>A spoken language with a name takes each of the seven levels.</summary>
    /// <param name="level">The level.</param>
    [Theory]
    [InlineData(LanguageLevel.A1)]
    [InlineData(LanguageLevel.A2)]
    [InlineData(LanguageLevel.B1)]
    [InlineData(LanguageLevel.B2)]
    [InlineData(LanguageLevel.C1)]
    [InlineData(LanguageLevel.C2)]
    [InlineData(LanguageLevel.Native)]
    public void CheckSpokenLanguage_KnownLevel_IsAccepted(LanguageLevel level)
    {
        SpokenLanguageValues values = Accepted(check: SpokenLanguageValues.Check(name: " Spanish ", level: level));

        values.Name.ShouldBe(expected: "Spanish");
        values.Level.ShouldBe(expected: level);
    }

    /// <summary>
    /// A level that is missing, and a number that is no level, is refused on the level; a missing name is told beside
    /// it.
    /// </summary>
    /// <param name="level">The number of the level, or nothing.</param>
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(-1)]
    public void CheckSpokenLanguage_NoKnownLevel_IsInvalid(int? level)
    {
        ShouldBreak(
                check: SpokenLanguageValues.Check(name: "Spanish", level: (LanguageLevel?)level),
                violations: Broken(field: LibraryField.Level, kind: RuleKind.Invalid));
        ShouldBreak(
                check: SpokenLanguageValues.Check(name: " ", level: (LanguageLevel?)level),
                violations:
                [
                    Broken(field: LibraryField.Name, kind: RuleKind.Required),
                    Broken(field: LibraryField.Level, kind: RuleKind.Invalid),
                ]);
    }

    /// <summary>A spoken language needs a name of at most 200 signs.</summary>
    [Fact]
    public void CheckSpokenLanguage_Name_IsRequiredAndHas200Signs()
    {
        Accepted(check: SpokenLanguageValues.Check(name: Signs(count: 200), level: LanguageLevel.C1))
                .Name.Length.ShouldBe(expected: 200);
        ShouldBreak(
                check: SpokenLanguageValues.Check(name: Signs(count: 201), level: LanguageLevel.C1),
                violations: Broken(field: LibraryField.Name, kind: RuleKind.TooLong, limit: 200));
        ShouldBreak(
                check: SpokenLanguageValues.Check(name: " \t", level: LanguageLevel.C1),
                violations: Broken(field: LibraryField.Name, kind: RuleKind.Required));
    }

    /// <summary>
    /// A library adds, edits, moves and deletes a spoken language with the methods it has for every kind.
    /// </summary>
    [Fact]
    public void SpokenLanguage_InALibrary_IsAddedEditedMovedAndDeleted()
    {
        UserLibrary library = NewLibrary();
        ItemSeed seed = NewSeed();

        SpokenLanguage first = library.Add(seed: seed, values: LanguageOf(level: LanguageLevel.B2))
                .Item.ShouldBeOfType<SpokenLanguage>();
        SpokenLanguage second = library.Add(seed: NewSeed(), values: LanguageOf(level: LanguageLevel.B2))
                .Item.ShouldBeOfType<SpokenLanguage>();

        first.Kind.ShouldBe(expected: LibraryItemKind.SpokenLanguage);
        first.Id.ShouldBe(expected: seed.Id);
        first.AccountId.ShouldBe(expected: _accountId);
        first.ParentId.ShouldBeNull();
        first.Version.ShouldBe(expected: 1);
        second.Id.ShouldNotBe(expected: first.Id);
        library.ListOf<SpokenLanguage>(parentId: null).ShouldBe(expected: [first, second]);

        library.Edit(id: first.Id, version: 1, values: LanguageOf(level: LanguageLevel.B2))
                .HasChanged.ShouldBeFalse();
        first.Version.ShouldBe(expected: 1);
        library.Edit(id: first.Id, version: 1, values: LanguageOf(level: LanguageLevel.C1))
                .HasChanged.ShouldBeTrue();
        first.Version.ShouldBe(expected: 2);
        first.Level.ShouldBe(expected: LanguageLevel.C1);
        second.Level.ShouldBe(expected: LanguageLevel.B2);

        library.Order<SpokenLanguage>(parentId: null, ids: [second.Id, first.Id]).HasChanged.ShouldBeTrue();
        library.ListOf<SpokenLanguage>(parentId: null).ShouldBe(expected: [second, first]);
        first.Version.ShouldBe(expected: 2);

        library.Delete<SpokenLanguage>(id: second.Id, version: 1, deletedAt: _deletedAt).HasChanged.ShouldBeTrue();
        second.DeletedAt.ShouldBe(expected: _deletedAt);
        library.ListOf<SpokenLanguage>(parentId: null).ShouldBe(expected: [first]);
    }

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _deletedAt = _createdAt.AddDays(days: 1);
    private static readonly Guid _accountId = Guid.CreateVersion7(timestamp: _createdAt);

    private static UserLibrary NewLibrary()
    {
        return new UserLibrary(accountId: _accountId, profile: null, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static SpokenLanguageValues LanguageOf(LanguageLevel level)
    {
        return Accepted(check: SpokenLanguageValues.Check(name: "Spanish", level: level));
    }

    private static string Signs(int count)
    {
        return new string(c: 'a', count: count);
    }

    private static RuleViolation Broken(LibraryField field, RuleKind kind, int? limit = null)
    {
        return new RuleViolation(field: field, kind: kind, limit: limit);
    }

    private static T Accepted<T>(Checked<T> check)
            where T : class
    {
        check.Violations.ShouldBeEmpty();
        return check.Values.ShouldNotBeNull();
    }

    private static void ShouldBreak<T>(Checked<T> check, params IReadOnlyList<RuleViolation> violations)
            where T : class
    {
        check.Violations.ShouldBe(expected: violations);
        check.Values.ShouldBeNull();
    }
}
