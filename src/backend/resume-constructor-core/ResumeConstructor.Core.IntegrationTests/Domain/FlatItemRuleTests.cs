using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;
using Form = System.Collections.Generic.OrderedDictionary<
        ResumeConstructor.Core.Domain.Library.LibraryField,
        string?>;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the kinds that stand directly in the library and have nothing under them, called directly: what each of
/// them holds, what it refuses, and that a library adds, edits, moves and deletes it as every other kind. Most tests
/// run once for each kind, on a form: the fields of the kind in their order, each with a text. The text of a level is
/// its name, and a formatted text is one run, which is bold when it starts with a star.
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
        Checked<SpokenLanguageValues> check = SpokenLanguageValues.Check(name: "Spanish", level: level);

        check.Violations.ShouldBeEmpty();
        check.Values.ShouldNotBeNull().Level.ShouldBe(expected: level);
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
        Checked<SpokenLanguageValues> check = SpokenLanguageValues.Check(
                name: "Spanish",
                level: (LanguageLevel?)level);

        check.Violations.ShouldBe(expected: [Broken(field: LibraryField.Level, kind: RuleKind.Invalid)]);
        check.Values.ShouldBeNull();
        SpokenLanguageValues.Check(name: " ", level: (LanguageLevel?)level)
                .Violations.ShouldBe(expected:
                [
                    Broken(field: LibraryField.Name, kind: RuleKind.Required),
                    Broken(field: LibraryField.Level, kind: RuleKind.Invalid),
                ]);
    }

    /// <summary>A field that a kind needs is missing when it is left out, empty or blank.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="field">The field.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary, LibraryField.Text)]
    [InlineData(LibraryItemKind.Education, LibraryField.Qualification)]
    [InlineData(LibraryItemKind.Education, LibraryField.Institution)]
    [InlineData(LibraryItemKind.SpokenLanguage, LibraryField.Name)]
    [InlineData(LibraryItemKind.Project, LibraryField.Name)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Name)]
    public void CheckItem_NeededFieldMissing_IsRequired(LibraryItemKind kind, LibraryField field)
    {
        foreach (string? missing in _missing)
        {
            ShouldBreak(
                    kind: kind,
                    form: FormOf(kind: kind, field: field, value: missing),
                    violations: Broken(field: field, kind: RuleKind.Required));
        }
    }

    /// <summary>An empty form names every field the kind needs and no other one.</summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void CheckItem_EmptyForm_NamesOnlyTheNeededFields(LibraryItemKind kind)
    {
        Form form = FormOf(kind: kind);
        foreach (LibraryField field in form.Keys.ToArray())
        {
            form[key: field] = null;
        }

        ShouldBreak(
                kind: kind,
                form: form,
                violations:
                [
                    .. NeededFieldsOf(kind: kind).Select(selector: field => Broken(
                            field: field,
                            kind: field is LibraryField.Level ? RuleKind.Invalid : RuleKind.Required)),
                ]);
    }

    /// <summary>A form in which every field is wrong names all of them, in the order of the fields.</summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void CheckItem_EveryFieldWrong_NamesAllInTheirOrder(LibraryItemKind kind)
    {
        Form form = FormOf(kind: kind);
        LibraryField[] fields = [.. form.Keys];
        foreach (LibraryField field in fields)
        {
            form[key: field] = field is LibraryField.Level ? null : "\u0000";
        }

        ShouldBreak(
                kind: kind,
                form: form,
                violations:
                [
                    .. fields.Select(selector: field => Broken(field: field, kind: RuleKind.Invalid)),
                ]);
    }

    /// <summary>
    /// A text on one line is stored with single blanks and has at most 200 signs. A longer one and one with a control
    /// character is refused.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="field">The field.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary, LibraryField.Label)]
    [InlineData(LibraryItemKind.Education, LibraryField.Qualification)]
    [InlineData(LibraryItemKind.Education, LibraryField.Institution)]
    [InlineData(LibraryItemKind.Education, LibraryField.Location)]
    [InlineData(LibraryItemKind.SpokenLanguage, LibraryField.Name)]
    [InlineData(LibraryItemKind.Project, LibraryField.Name)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Name)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issuer)]
    public void CheckItem_TextOnOneLine_Has200SignsAtMost(LibraryItemKind kind, LibraryField field)
    {
        ShouldStore(kind: kind, field: field, value: Signs(count: 200), stored: Signs(count: 200));
        ShouldStore(kind: kind, field: field, value: "  Two \n words ", stored: "Two words");
        ShouldBreak(
                kind: kind,
                form: FormOf(kind: kind, field: field, value: Signs(count: 201)),
                violations: Broken(field: field, kind: RuleKind.TooLong, limit: 200));
        ShouldBreak(
                kind: kind,
                form: FormOf(kind: kind, field: field, value: "a\u0007"),
                violations: Broken(field: field, kind: RuleKind.Invalid));
    }

    /// <summary>
    /// A field that may be left out is stored as none when it is left out, empty or blank, and nothing is put in its
    /// place.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="field">The field.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary, LibraryField.Label)]
    [InlineData(LibraryItemKind.Education, LibraryField.Location)]
    [InlineData(LibraryItemKind.Education, LibraryField.Start)]
    [InlineData(LibraryItemKind.Education, LibraryField.End)]
    [InlineData(LibraryItemKind.Education, LibraryField.Text)]
    [InlineData(LibraryItemKind.Project, LibraryField.Link)]
    [InlineData(LibraryItemKind.Project, LibraryField.Start)]
    [InlineData(LibraryItemKind.Project, LibraryField.End)]
    [InlineData(LibraryItemKind.Project, LibraryField.Text)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issuer)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issued)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Expires)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Link)]
    public void CheckItem_OptionalFieldMissing_IsStoredAsNone(LibraryItemKind kind, LibraryField field)
    {
        foreach (string? missing in _missing)
        {
            ShouldStore(kind: kind, field: field, value: missing, stored: null);
        }
    }

    /// <summary>
    /// Two dates in order are stored as they were given, and so is a pair of which one date or both are missing. A date
    /// of the last year a date can have is accepted, because a date in the future is.
    /// </summary>
    /// <param name="start">The first date.</param>
    /// <param name="end">The second date.</param>
    [Theory]
    [InlineData(null, null)]
    [InlineData("2021", null)]
    [InlineData(null, "2016-06")]
    [InlineData("2021-03", "2021-03")]
    [InlineData("2021-03", "2021")]
    [InlineData("2021", "2021-01")]
    [InlineData("1900", "2100-12")]
    [InlineData("2100", null)]
    public void CheckDates_InOrderOrMissing_AreStoredAsGiven(string? start, string? end)
    {
        foreach ((LibraryItemKind kind, LibraryField startField, LibraryField endField) in _datedKinds)
        {
            Form form = FormOf(kind: kind, field: startField, value: start);
            form[key: endField] = end;

            StoredForm(item: Added(kind: kind, form: form)).ShouldBe(expected: form);
        }
    }

    /// <summary>A second date before the first one is refused, and the second one is named.</summary>
    /// <param name="start">The first date.</param>
    /// <param name="end">The second date.</param>
    [Theory]
    [InlineData("2020", "2019")]
    [InlineData("2024-05", "2024-04")]
    [InlineData("2021", "2020-12")]
    [InlineData("2021-03", "2020")]
    public void CheckDates_SecondBeforeTheFirst_IsInvalidOnTheSecond(string start, string end)
    {
        foreach ((LibraryItemKind kind, LibraryField startField, LibraryField endField) in _datedKinds)
        {
            Form form = FormOf(kind: kind, field: startField, value: start);
            form[key: endField] = end;

            ShouldBreak(
                    kind: kind,
                    form: form,
                    violations: Broken(field: endField, kind: RuleKind.Invalid));
        }
    }

    /// <summary>A date out of the years a date can have, or in another form, is refused on its own field.</summary>
    /// <param name="date">The date.</param>
    [Theory]
    [InlineData("1899")]
    [InlineData("2101")]
    [InlineData("2021-13")]
    [InlineData("May 2021")]
    public void CheckDates_NoDate_IsInvalidOnItsField(string date)
    {
        foreach ((LibraryItemKind kind, LibraryField startField, LibraryField endField) in _datedKinds)
        {
            ShouldBreak(
                    kind: kind,
                    form: FormOf(kind: kind, field: startField, value: date),
                    violations: Broken(field: startField, kind: RuleKind.Invalid));
            ShouldBreak(
                    kind: kind,
                    form: FormOf(kind: kind, field: endField, value: date),
                    violations: Broken(field: endField, kind: RuleKind.Invalid));
        }
    }

    /// <summary>
    /// A link is the address of a web page with at most 1000 characters. Another scheme is refused, and only the blanks
    /// around an address go away.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void CheckLink_Address_IsAWebAddressOf1000SignsAtMost(LibraryItemKind kind)
    {
        string longest = "https://example.test/".PadRight(totalWidth: 1000, paddingChar: 'a');

        ShouldStore(kind: kind, field: LibraryField.Link, value: longest, stored: longest);
        ShouldStore(
                kind: kind,
                field: LibraryField.Link,
                value: " http://example.test ",
                stored: "http://example.test");
        ShouldBreak(
                kind: kind,
                form: FormOf(kind: kind, field: LibraryField.Link, value: $"{longest}a"),
                violations: Broken(field: LibraryField.Link, kind: RuleKind.TooLong, limit: 1000));
        foreach (string refused in _refusedLinks)
        {
            ShouldBreak(
                    kind: kind,
                    form: FormOf(kind: kind, field: LibraryField.Link, value: refused),
                    violations: Broken(field: LibraryField.Link, kind: RuleKind.Invalid));
        }
    }

    /// <summary>
    /// A formatted text has at most 2000 signs, 80 runs, and 4000 signs with its addresses. A text of exactly the limit
    /// is stored, and one more is refused with the limit.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.Project)]
    public void CheckText_OverALimit_IsTooLong(LibraryItemKind kind)
    {
        TextRun[] runs =
        [
            .. Enumerable.Range(start: 0, count: 81)
                    .Select(selector: index => new TextRun(text: "a", isBold: index % 2 == 0, link: null)),
        ];
        TextRun[] links = [.. "abcd".Select(selector: sign => LinkRun(sign: sign, length: 999))];

        ShouldStoreText(kind: kind, runs: [Run(text: Signs(count: 2000))]);
        ShouldStoreText(kind: kind, runs: runs[..80]);
        ShouldStoreText(kind: kind, runs: links);
        ShouldBreakText(
                kind: kind,
                runs: [Run(text: Signs(count: 2001))],
                violation: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 2000));
        ShouldBreakText(
                kind: kind,
                runs: runs,
                violation: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 80));
        ShouldBreakText(
                kind: kind,
                runs: [.. links, Run(text: "x")],
                violation: Broken(field: LibraryField.Text, kind: RuleKind.TooLong, limit: 4000));
    }

    /// <summary>
    /// A link in a text has an address of at most 1000 characters that a text may link to, and a text with a missing
    /// run is refused.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.Project)]
    public void CheckText_WrongLinkOrMissingRun_IsRefused(LibraryItemKind kind)
    {
        ShouldStoreText(kind: kind, runs: [LinkRun(sign: 'a', length: 1000)]);
        ShouldBreakText(
                kind: kind,
                runs: [LinkRun(sign: 'a', length: 1001)],
                violation: Broken(field: LibraryField.TextLink, kind: RuleKind.TooLong, limit: 1000));
        ShouldBreakText(
                kind: kind,
                runs: [new TextRun(text: "site", isBold: false, link: "ftp://example.test")],
                violation: Broken(field: LibraryField.TextLink, kind: RuleKind.Invalid));
        ShouldBreakText(
                kind: kind,
                runs: [Run(text: "Led"), null],
                violation: Broken(field: LibraryField.Text, kind: RuleKind.Invalid));
    }

    /// <summary>No run at all is no text: an optional text is stored as none then, and never as an empty one.</summary>
    [Fact]
    public void CheckText_EmptyList_IsNoText()
    {
        CheckOfText(kind: LibraryItemKind.Education, runs: []).Text.ShouldBeNull();
        CheckOfText(kind: LibraryItemKind.Education, runs: []).Violations.ShouldBeEmpty();
        CheckOfText(kind: LibraryItemKind.Project, runs: []).Text.ShouldBeNull();
        CheckOfText(kind: LibraryItemKind.Project, runs: []).Violations.ShouldBeEmpty();
        ShouldBreakText(
                kind: LibraryItemKind.Summary,
                runs: [],
                violation: Broken(field: LibraryField.Text, kind: RuleKind.Required));
    }

    /// <summary>
    /// Two items with the same values are two items with two ids, in the order in which they were added, and each holds
    /// every value it was given.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void AddItem_TheSameTwice_MakesTwoItems(LibraryItemKind kind)
    {
        Case kindCase = CaseOf(kind: kind);
        UserLibrary library = NewLibrary();
        ItemSeed seed = NewSeed();

        LibraryItem first = kindCase.Add(library: library, seed: seed, form: FormOf(kind: kind));
        LibraryItem second = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));

        first.Kind.ShouldBe(expected: kind);
        first.Id.ShouldBe(expected: seed.Id);
        first.CreatedAt.ShouldBe(expected: seed.CreatedAt);
        first.AccountId.ShouldBe(expected: _accountId);
        first.ParentId.ShouldBeNull();
        first.Version.ShouldBe(expected: 1);
        second.Id.ShouldNotBe(expected: first.Id);
        kindCase.ListOf(library: library).ShouldBe(expected: [first, second]);
        StoredForm(item: first).ShouldBe(expected: FormOf(kind: kind));
        StoredForm(item: second).ShouldBe(expected: FormOf(kind: kind));
    }

    /// <summary>
    /// Each field counts as a change, also when an optional one is taken away or given again: the version is raised
    /// once, the other fields stay, and the same values again change nothing.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="field">The field that changes.</param>
    /// <param name="value">Its other value.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary, LibraryField.Text, "Leads teams")]
    [InlineData(LibraryItemKind.Summary, LibraryField.Text, "*Builds products")]
    [InlineData(LibraryItemKind.Summary, LibraryField.Label, "For a bank")]
    [InlineData(LibraryItemKind.Summary, LibraryField.Label, null)]
    [InlineData(LibraryItemKind.Education, LibraryField.Qualification, "Chemistry")]
    [InlineData(LibraryItemKind.Education, LibraryField.Institution, "Example College")]
    [InlineData(LibraryItemKind.Education, LibraryField.Location, "Porto")]
    [InlineData(LibraryItemKind.Education, LibraryField.Location, null)]
    [InlineData(LibraryItemKind.Education, LibraryField.Start, "2016")]
    [InlineData(LibraryItemKind.Education, LibraryField.Start, null)]
    [InlineData(LibraryItemKind.Education, LibraryField.End, "2021")]
    [InlineData(LibraryItemKind.Education, LibraryField.End, null)]
    [InlineData(LibraryItemKind.Education, LibraryField.Text, "*Grade 9")]
    [InlineData(LibraryItemKind.Education, LibraryField.Text, null)]
    [InlineData(LibraryItemKind.SpokenLanguage, LibraryField.Name, "spanish")]
    [InlineData(LibraryItemKind.SpokenLanguage, LibraryField.Level, "C2")]
    [InlineData(LibraryItemKind.Project, LibraryField.Name, "Other app")]
    [InlineData(LibraryItemKind.Project, LibraryField.Link, "https://example.test/other")]
    [InlineData(LibraryItemKind.Project, LibraryField.Link, null)]
    [InlineData(LibraryItemKind.Project, LibraryField.Start, "2018")]
    [InlineData(LibraryItemKind.Project, LibraryField.Start, null)]
    [InlineData(LibraryItemKind.Project, LibraryField.End, "2022")]
    [InlineData(LibraryItemKind.Project, LibraryField.End, null)]
    [InlineData(LibraryItemKind.Project, LibraryField.Text, "*Open source")]
    [InlineData(LibraryItemKind.Project, LibraryField.Text, null)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Name, "Network")]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issuer, "Other Institute")]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issuer, null)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issued, "2024")]
    [InlineData(LibraryItemKind.Certification, LibraryField.Issued, null)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Expires, "2028")]
    [InlineData(LibraryItemKind.Certification, LibraryField.Expires, null)]
    [InlineData(LibraryItemKind.Certification, LibraryField.Link, "https://example.test/other")]
    [InlineData(LibraryItemKind.Certification, LibraryField.Link, null)]
    public void EditItem_OneField_RaisesTheVersionOnce(LibraryItemKind kind, LibraryField field, string? value)
    {
        Case kindCase = CaseOf(kind: kind);
        UserLibrary library = NewLibrary();
        LibraryItem item = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));
        Form changed = FormOf(kind: kind, field: field, value: value);

        kindCase.Edit(library: library, item: item, form: changed).ShouldBeTrue();

        item.Version.ShouldBe(expected: 2);
        StoredForm(item: item).ShouldBe(expected: changed);
        kindCase.Edit(library: library, item: item, form: changed).ShouldBeFalse();
        item.Version.ShouldBe(expected: 2);
        kindCase.Edit(library: library, item: item, form: FormOf(kind: kind)).ShouldBeTrue();
        item.Version.ShouldBe(expected: 3);
        StoredForm(item: item).ShouldBe(expected: FormOf(kind: kind));
    }

    /// <summary>
    /// The values an item already has change nothing, also when every optional one is missing on both sides, in
    /// whatever form it is missing.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void EditItem_TheSameValues_ChangesNothing(LibraryItemKind kind)
    {
        Case kindCase = CaseOf(kind: kind);
        UserLibrary library = NewLibrary();
        LibraryItem full = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));
        LibraryItem small = kindCase.Add(library: library, seed: NewSeed(), form: SmallForm(kind: kind, missing: null));

        kindCase.Edit(library: library, item: full, form: FormOf(kind: kind)).ShouldBeFalse();
        foreach (string? missing in _missing)
        {
            kindCase.Edit(library: library, item: small, form: SmallForm(kind: kind, missing: missing)).ShouldBeFalse();
        }

        full.Version.ShouldBe(expected: 1);
        small.Version.ShouldBe(expected: 1);
        StoredForm(item: small).ShouldBe(expected: SmallForm(kind: kind, missing: null));
    }

    /// <summary>
    /// A list takes the order its user gives it and keeps it: a new item stands at the end, no version is raised, and
    /// an order that leaves an item out changes nothing.
    /// </summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void OrderItems_NewOrder_IsKeptAndANewItemIsLast(LibraryItemKind kind)
    {
        Case kindCase = CaseOf(kind: kind);
        UserLibrary library = NewLibrary();
        LibraryItem[] items =
        [
            .. Enumerable.Range(start: 0, count: 3)
                    .Select(selector: _ => kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind))),
        ];

        kindCase.Order(library: library, items: [items[2], items[0], items[1]])
                .ShouldBe(expected: LibraryChangeOutcome.Done);
        LibraryItem added = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));

        LibraryItem[] expected = [items[2], items[0], items[1], added];
        kindCase.ListOf(library: library).ShouldBe(expected: expected);
        kindCase.Order(library: library, items: [items[0], items[1], items[2]])
                .ShouldBe(expected: LibraryChangeOutcome.OrderChanged);
        kindCase.ListOf(library: library).ShouldBe(expected: expected);
        expected.ShouldAllBe(elementPredicate: item => item.Version == 1);
    }

    /// <summary>Each kind is a list of its own: an order of one takes no item of another.</summary>
    [Fact]
    public void OrderItems_ItemOfAnotherKind_IsNotFound()
    {
        UserLibrary library = NewLibrary();
        LibraryItem[] items =
        [
            .. _kinds.Select(selector: kind => CaseOf(kind: kind)
                    .Add(library: library, seed: NewSeed(), form: FormOf(kind: kind))),
        ];

        for (int index = 0; index < items.Length; index++)
        {
            Case kindCase = CaseOf(kind: _kinds[index]);
            LibraryItem other = items[(index + 1) % items.Length];

            kindCase.ListOf(library: library).ShouldBe(expected: [items[index]]);
            kindCase.Order(library: library, items: [items[index], other])
                    .ShouldBe(expected: LibraryChangeOutcome.NotFound);
        }
    }

    /// <summary>A deletion marks one item, and an item with the same values stays. The last one can go too.</summary>
    /// <param name="kind">The kind.</param>
    [Theory]
    [InlineData(LibraryItemKind.Summary)]
    [InlineData(LibraryItemKind.Education)]
    [InlineData(LibraryItemKind.SpokenLanguage)]
    [InlineData(LibraryItemKind.Project)]
    [InlineData(LibraryItemKind.Certification)]
    public void DeleteItem_OneOfTwo_LeavesTheOther(LibraryItemKind kind)
    {
        Case kindCase = CaseOf(kind: kind);
        UserLibrary library = NewLibrary();
        LibraryItem first = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));
        LibraryItem second = kindCase.Add(library: library, seed: NewSeed(), form: FormOf(kind: kind));

        kindCase.Delete(library: library, item: first).ShouldBe(expected: LibraryChangeOutcome.Done);

        first.DeletedAt.ShouldBe(expected: _deletedAt);
        second.DeletedAt.ShouldBeNull();
        kindCase.ListOf(library: library).ShouldBe(expected: [second]);
        kindCase.Delete(library: library, item: second).ShouldBe(expected: LibraryChangeOutcome.Done);
        kindCase.ListOf(library: library).ShouldBeEmpty();
    }

    private const char BoldMark = '*';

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
    private static readonly string?[] _missing = [null, string.Empty, " \t\n"];

    private static readonly string[] _refusedLinks =
    [
        "ftp://example.test",
        "javascript:alert(1)",
        "mailto:ada@example.test",
        "https://ada@example.test",
        "example.test",
    ];

    private static readonly LibraryItemKind[] _kinds =
    [
        LibraryItemKind.Summary,
        LibraryItemKind.Education,
        LibraryItemKind.SpokenLanguage,
        LibraryItemKind.Project,
        LibraryItemKind.Certification,
    ];

    private static readonly (LibraryItemKind Kind, LibraryField Start, LibraryField End)[] _datedKinds =
    [
        (LibraryItemKind.Education, LibraryField.Start, LibraryField.End),
        (LibraryItemKind.Project, LibraryField.Start, LibraryField.End),
        (LibraryItemKind.Certification, LibraryField.Issued, LibraryField.Expires),
    ];

    private static UserLibrary NewLibrary()
    {
        return new UserLibrary(accountId: _accountId, profile: null, items: []);
    }

    private static ItemSeed NewSeed()
    {
        return new ItemSeed(id: Guid.CreateVersion7(timestamp: _createdAt), createdAt: _createdAt);
    }

    private static Form FormOf(LibraryItemKind kind)
    {
        return kind switch
        {
            LibraryItemKind.Summary => new Form
            {
                { LibraryField.Text, "Builds products" },
                { LibraryField.Label, "For a start-up" },
            },
            LibraryItemKind.Education => new Form
            {
                { LibraryField.Qualification, "Physics" },
                { LibraryField.Institution, "Example University" },
                { LibraryField.Location, "Madrid" },
                { LibraryField.Start, "2016-09" },
                { LibraryField.End, "2020" },
                { LibraryField.Text, "Grade 9" },
            },
            LibraryItemKind.SpokenLanguage => new Form
            {
                { LibraryField.Name, "Spanish" },
                { LibraryField.Level, "C1" },
            },
            LibraryItemKind.Project => new Form
            {
                { LibraryField.Name, "Example app" },
                { LibraryField.Link, "https://example.test/app" },
                { LibraryField.Start, "2019" },
                { LibraryField.End, "2021-05" },
                { LibraryField.Text, "Open source" },
            },
            LibraryItemKind.Certification => new Form
            {
                { LibraryField.Name, "Cloud" },
                { LibraryField.Issuer, "Example Institute" },
                { LibraryField.Issued, "2024-05" },
                { LibraryField.Expires, "2027-05" },
                { LibraryField.Link, "https://example.test/proof" },
            },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    private static Form FormOf(LibraryItemKind kind, LibraryField field, string? value)
    {
        Form form = FormOf(kind: kind);
        form[key: field] = value;
        return form;
    }

    private static LibraryField[] NeededFieldsOf(LibraryItemKind kind)
    {
        return kind switch
        {
            LibraryItemKind.Summary => [LibraryField.Text],
            LibraryItemKind.Education => [LibraryField.Qualification, LibraryField.Institution],
            LibraryItemKind.SpokenLanguage => [LibraryField.Name, LibraryField.Level],
            LibraryItemKind.Project => [LibraryField.Name],
            LibraryItemKind.Certification => [LibraryField.Name],
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    /// <summary>Gives the form of a kind in which every field that may be left out is missing.</summary>
    private static Form SmallForm(LibraryItemKind kind, string? missing)
    {
        Form form = FormOf(kind: kind);
        foreach (LibraryField field in form.Keys.Except(second: NeededFieldsOf(kind: kind)).ToArray())
        {
            form[key: field] = missing;
        }

        return form;
    }

    private static Case CaseOf(LibraryItemKind kind)
    {
        return kind switch
        {
            LibraryItemKind.Summary => new Case<Summary, SummaryValues>(
                    check: form => SummaryValues.Check(
                            runs: RunsOf(text: form[key: LibraryField.Text]),
                            label: form[key: LibraryField.Label])),
            LibraryItemKind.Education => new Case<Education, EducationValues>(
                    check: form => EducationValues.Check(
                            qualification: form[key: LibraryField.Qualification],
                            institution: form[key: LibraryField.Institution],
                            location: form[key: LibraryField.Location],
                            start: form[key: LibraryField.Start],
                            end: form[key: LibraryField.End],
                            runs: RunsOf(text: form[key: LibraryField.Text]))),
            LibraryItemKind.SpokenLanguage => new Case<SpokenLanguage, SpokenLanguageValues>(
                    check: form => SpokenLanguageValues.Check(
                            name: form[key: LibraryField.Name],
                            level: LevelOf(name: form[key: LibraryField.Level]))),
            LibraryItemKind.Project => new Case<Project, ProjectValues>(
                    check: form => ProjectValues.Check(
                            name: form[key: LibraryField.Name],
                            link: form[key: LibraryField.Link],
                            start: form[key: LibraryField.Start],
                            end: form[key: LibraryField.End],
                            runs: RunsOf(text: form[key: LibraryField.Text]))),
            LibraryItemKind.Certification => new Case<Certification, CertificationValues>(
                    check: form => CertificationValues.Check(
                            name: form[key: LibraryField.Name],
                            issuer: form[key: LibraryField.Issuer],
                            issued: form[key: LibraryField.Issued],
                            expires: form[key: LibraryField.Expires],
                            link: form[key: LibraryField.Link])),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    /// <summary>Reads every field of an item back into a form.</summary>
    private static Form StoredForm(LibraryItem item)
    {
        return item switch
        {
            Summary summary => new Form
            {
                { LibraryField.Text, WordsOf(text: summary.Text) },
                { LibraryField.Label, summary.Label },
            },
            Education education => new Form
            {
                { LibraryField.Qualification, education.Qualification },
                { LibraryField.Institution, education.Institution },
                { LibraryField.Location, education.Location },
                { LibraryField.Start, education.Start?.ToString() },
                { LibraryField.End, education.End?.ToString() },
                { LibraryField.Text, WordsOf(text: education.Text) },
            },
            SpokenLanguage language => new Form
            {
                { LibraryField.Name, language.Name },
                { LibraryField.Level, language.Level.ToString() },
            },
            Project project => new Form
            {
                { LibraryField.Name, project.Name },
                { LibraryField.Link, project.Link },
                { LibraryField.Start, project.Start?.ToString() },
                { LibraryField.End, project.End?.ToString() },
                { LibraryField.Text, WordsOf(text: project.Text) },
            },
            Certification certification => new Form
            {
                { LibraryField.Name, certification.Name },
                { LibraryField.Issuer, certification.Issuer },
                { LibraryField.Issued, certification.Issued?.ToString() },
                { LibraryField.Expires, certification.Expires?.ToString() },
                { LibraryField.Link, certification.Link },
            },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(item)),
        };
    }

    private static LanguageLevel? LevelOf(string? name)
    {
        return name is null ? null : Enum.Parse<LanguageLevel>(value: name);
    }

    private static TextRun[]? RunsOf(string? text)
    {
        if (text is null)
        {
            return null;
        }

        bool isBold = text.StartsWith(value: BoldMark);
        return [new TextRun(text: isBold ? text[1..] : text, isBold: isBold, link: null)];
    }

    private static string? WordsOf(FormattedText? text)
    {
        return text is null
                ? null
                : string.Concat(values: text.Runs.Select(
                        selector: run => run.IsBold ? $"{BoldMark}{run.Text}" : run.Text));
    }

    private static (IReadOnlyList<RuleViolation> Violations, FormattedText? Text) CheckOfText(
            LibraryItemKind kind,
            IReadOnlyList<TextRun?> runs)
    {
        switch (kind)
        {
            case LibraryItemKind.Summary:
                Checked<SummaryValues> summary = SummaryValues.Check(runs: runs, label: null);
                return (summary.Violations, summary.Values?.Text);
            case LibraryItemKind.Education:
                Checked<EducationValues> education = EducationValues.Check(
                        qualification: "Physics",
                        institution: "Example University",
                        location: null,
                        start: null,
                        end: null,
                        runs: runs);
                return (education.Violations, education.Values?.Text);
            case LibraryItemKind.Project:
                Checked<ProjectValues> project = ProjectValues.Check(
                        name: "Example app",
                        link: null,
                        start: null,
                        end: null,
                        runs: runs);
                return (project.Violations, project.Values?.Text);
            default:
                throw new ArgumentOutOfRangeException(paramName: nameof(kind));
        }
    }

    private static string Signs(int count)
    {
        return new string(c: 'a', count: count);
    }

    private static TextRun Run(string text)
    {
        return new TextRun(text: text, isBold: false, link: null);
    }

    private static TextRun LinkRun(char sign, int length)
    {
        return new TextRun(
                text: $"{sign}",
                isBold: false,
                link: "https://example.test/".PadRight(totalWidth: length, paddingChar: sign));
    }

    private static RuleViolation Broken(LibraryField field, RuleKind kind, int? limit = null)
    {
        return new RuleViolation(field: field, kind: kind, limit: limit);
    }

    private static LibraryItem Added(LibraryItemKind kind, Form form)
    {
        return CaseOf(kind: kind).Add(library: NewLibrary(), seed: NewSeed(), form: form);
    }

    private static void ShouldStore(LibraryItemKind kind, LibraryField field, string? value, string? stored)
    {
        StoredForm(item: Added(kind: kind, form: FormOf(kind: kind, field: field, value: value)))
                .ShouldBe(expected: FormOf(kind: kind, field: field, value: stored));
    }

    private static void ShouldStoreText(LibraryItemKind kind, TextRun[] runs)
    {
        (IReadOnlyList<RuleViolation> violations, FormattedText? text) = CheckOfText(kind: kind, runs: runs);

        violations.ShouldBeEmpty();
        text.ShouldNotBeNull().Runs.ShouldBe(expected: runs);
    }

    private static void ShouldBreakText(LibraryItemKind kind, IReadOnlyList<TextRun?> runs, RuleViolation violation)
    {
        (IReadOnlyList<RuleViolation> violations, FormattedText? text) = CheckOfText(kind: kind, runs: runs);

        violations.ShouldBe(expected: [violation]);
        text.ShouldBeNull();
    }

    private static void ShouldBreak(
            LibraryItemKind kind,
            Form form,
            params IReadOnlyList<RuleViolation> violations)
    {
        CaseOf(kind: kind).Refusals(form: form).ShouldBe(expected: violations);
    }

    /// <summary>What a test does with a kind, without naming its types.</summary>
    private abstract class Case
    {
        public abstract IReadOnlyList<RuleViolation> Refusals(Form form);

        public abstract LibraryItem Add(UserLibrary library, ItemSeed seed, Form form);

        public abstract bool Edit(UserLibrary library, LibraryItem item, Form form);

        public abstract IReadOnlyList<LibraryItem> ListOf(UserLibrary library);

        public abstract LibraryChangeOutcome Order(UserLibrary library, LibraryItem[] items);

        public abstract LibraryChangeOutcome Delete(UserLibrary library, LibraryItem item);
    }

    private sealed class Case<TItem, TValues> : Case
            where TItem : LibraryItem
            where TValues : RootValues<TItem>
    {
        public Case(Func<Form, Checked<TValues>> check)
        {
            _check = check;
        }

        public override IReadOnlyList<RuleViolation> Refusals(Form form)
        {
            Checked<TValues> check = _check(form);
            check.IsAccepted.ShouldBe(expected: check.Violations.Count == 0);
            return check.Violations;
        }

        public override LibraryItem Add(UserLibrary library, ItemSeed seed, Form form)
        {
            return library.Add(seed: seed, values: ValuesOf(form: form)).Item.ShouldBeOfType<TItem>();
        }

        public override bool Edit(UserLibrary library, LibraryItem item, Form form)
        {
            LibraryChangeResult result = library.Edit(
                    id: item.Id,
                    version: item.Version,
                    values: ValuesOf(form: form));
            result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
            result.Item.ShouldBeSameAs(expected: item);
            return result.HasChanged;
        }

        public override IReadOnlyList<LibraryItem> ListOf(UserLibrary library)
        {
            return library.ListOf<TItem>(parentId: null);
        }

        public override LibraryChangeOutcome Order(UserLibrary library, LibraryItem[] items)
        {
            return library.Order<TItem>(parentId: null, ids: [.. items.Select(selector: item => item.Id)]).Outcome;
        }

        public override LibraryChangeOutcome Delete(UserLibrary library, LibraryItem item)
        {
            return library.Delete<TItem>(id: item.Id, version: item.Version, deletedAt: _deletedAt).Outcome;
        }

        private readonly Func<Form, Checked<TValues>> _check;

        private RootValues<TItem> ValuesOf(Form form)
        {
            Checked<TValues> check = _check(form);
            check.Violations.ShouldBeEmpty();
            return check.Values.ShouldNotBeNull();
        }
    }
}
