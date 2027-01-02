using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the rules of the values of a library, called directly: the form in which each value is stored, its
/// limit, and the field and the rule that a refusal names.
/// </summary>
public sealed class ItemRuleTests
{
    /// <summary>A name that is left out or holds white space only is missing.</summary>
    /// <param name="fullName">The name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n\u00A0")]
    public void CheckProfile_NoName_IsRequired(string? fullName)
    {
        ShouldBreak(
                check: ProfileValues.Check(fullName: fullName, location: "Madrid"),
                violations: Broken(field: LibraryField.FullName, kind: RuleKind.Required));
    }

    /// <summary>A name of several words is stored on one line with single blanks.</summary>
    [Fact]
    public void CheckProfile_NameOfSeveralWords_KeepsSingleBlanks()
    {
        ProfileValues values = Accepted(
                check: ProfileValues.Check(fullName: "  Ada  Maria\n Example ", location: " Madrid,\tSpain"));

        values.FullName.ShouldBe(expected: "Ada Maria Example");
        values.Location.ShouldBe(expected: "Madrid, Spain");
    }

    /// <summary>A location that is left out or empty is stored as none.</summary>
    /// <param name="location">The location.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CheckProfile_NoLocation_IsNothing(string? location)
    {
        Accepted(check: ProfileValues.Check(fullName: "Ada Example", location: location)).Location.ShouldBeNull();
    }

    /// <summary>A name and a location have at most 200 signs, counted on the stored form.</summary>
    [Fact]
    public void CheckProfile_201Signs_AreTooLong()
    {
        Accepted(check: ProfileValues.Check(fullName: $" {Signs(count: 200)} ", location: Signs(count: 200)))
                .FullName.Length.ShouldBe(expected: 200);
        ShouldBreak(
                check: ProfileValues.Check(fullName: Signs(count: 201), location: Signs(count: 201)),
                violations:
                [
                    Broken(field: LibraryField.FullName, kind: RuleKind.TooLong, limit: 200),
                    Broken(field: LibraryField.Location, kind: RuleKind.TooLong, limit: 200),
                ]);
    }

    /// <summary>A control character and half of a surrogate pair are refused.</summary>
    /// <param name="sign">The UTF-16 value of the sign.</param>
    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0007)]
    [InlineData(0xD83D)]
    public void CheckProfile_RefusedCharacter_IsInvalid(int sign)
    {
        ShouldBreak(
                check: ProfileValues.Check(fullName: $"Ada{(char)sign}", location: $"{(char)sign}"),
                violations:
                [
                    Broken(field: LibraryField.FullName, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.Location, kind: RuleKind.Invalid),
                ]);
    }

    /// <summary>Each type takes its own kind of value, and only blanks around an address go away.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">The value, as it was typed.</param>
    /// <param name="label">The label.</param>
    /// <param name="stored">The value, as it is stored.</param>
    [Theory]
    [InlineData(ContactType.Email, " Ada@Example.test ", null, "Ada@Example.test")]
    [InlineData(ContactType.Phone, " +34  (600) 000 000 ext. 1 ", null, "+34 (600) 000 000 ext. 1")]
    [InlineData(ContactType.Phone, "by text only", " ", "by text only")]
    [InlineData(ContactType.LinkedIn, "https://example.test/in/ada", null, "https://example.test/in/ada")]
    [InlineData(ContactType.GitHub, "https://example.test/ada", null, "https://example.test/ada")]
    [InlineData(ContactType.Website, " http://example.test ", null, "http://example.test")]
    [InlineData(ContactType.Other, "https://example.test/blog", "  My  blog ", "https://example.test/blog")]
    public void CheckContact_ValueOfItsType_IsStored(ContactType type, string value, string? label, string stored)
    {
        ContactValues values = Accepted(check: ContactValues.Check(type: type, value: value, label: label));

        values.Type.ShouldBe(expected: type);
        values.Value.ShouldBe(expected: stored);
        values.Label.ShouldBe(expected: type is ContactType.Other ? "My blog" : null);
    }

    /// <summary>Every type needs a value.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData(ContactType.Email, null)]
    [InlineData(ContactType.Email, " ")]
    [InlineData(ContactType.Phone, null)]
    [InlineData(ContactType.Phone, " ")]
    [InlineData(ContactType.LinkedIn, null)]
    [InlineData(ContactType.GitHub, "")]
    [InlineData(ContactType.Website, " ")]
    public void CheckContact_NoValue_IsRequired(ContactType type, string? value)
    {
        ShouldBreak(
                check: ContactValues.Check(type: type, value: value, label: null),
                violations: Broken(field: LibraryField.ContactValue, kind: RuleKind.Required));
    }

    /// <summary>A value that its type does not take is refused.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">The value.</param>
    /// <param name="kind">The rule that is broken.</param>
    [Theory]
    [InlineData(ContactType.Email, "ada", RuleKind.InvalidEmail)]
    [InlineData(ContactType.Email, "ada@example", RuleKind.InvalidEmail)]
    [InlineData(ContactType.Email, "ada @example.test", RuleKind.InvalidEmail)]
    [InlineData(ContactType.Email, "ada\u0000@example.test", RuleKind.InvalidEmail)]
    [InlineData(ContactType.Phone, "600\u0007", RuleKind.Invalid)]
    [InlineData(ContactType.Website, "mailto:ada@example.test", RuleKind.Invalid)]
    [InlineData(ContactType.Website, "example.test", RuleKind.Invalid)]
    [InlineData(ContactType.LinkedIn, "javascript:alert(1)", RuleKind.Invalid)]
    [InlineData(ContactType.GitHub, "https://ada@example.test", RuleKind.Invalid)]
    public void CheckContact_ValueOfAnotherType_IsRefused(ContactType type, string value, RuleKind kind)
    {
        ShouldBreak(
                check: ContactValues.Check(type: type, value: value, label: null),
                violations: Broken(field: LibraryField.ContactValue, kind: kind));
    }

    /// <summary>An e-mail address of more than 254 signs is none, by the rule of a sign-up.</summary>
    [Fact]
    public void CheckContact_EmailOf255Signs_IsNoAddress()
    {
        string longest = $"{Signs(count: 241)}@example.test";

        longest.Length.ShouldBe(expected: 254);
        Accepted(check: ContactValues.Check(type: ContactType.Email, value: longest, label: null));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Email, value: $"a{longest}", label: null),
                violations: Broken(field: LibraryField.ContactValue, kind: RuleKind.InvalidEmail));
    }

    /// <summary>A phone number has at most 50 signs.</summary>
    [Fact]
    public void CheckContact_PhoneOf51Signs_IsTooLong()
    {
        Accepted(check: ContactValues.Check(type: ContactType.Phone, value: Signs(count: 50), label: null));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Phone, value: Signs(count: 51), label: null),
                violations: Broken(field: LibraryField.ContactValue, kind: RuleKind.TooLong, limit: 50));
    }

    /// <summary>A link has at most 1000 signs, and a longer one is too long and not wrong.</summary>
    [Fact]
    public void CheckContact_LinkOf1001Signs_IsTooLong()
    {
        string longest = "https://example.test/".PadRight(totalWidth: 1000, paddingChar: 'a');

        Accepted(check: ContactValues.Check(type: ContactType.Website, value: longest, label: null));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Website, value: $"{longest}a", label: null),
                violations: Broken(field: LibraryField.ContactValue, kind: RuleKind.TooLong, limit: 1000));
    }

    /// <summary>A contact of the type Other needs a label of at most 200 signs.</summary>
    [Fact]
    public void CheckContact_LabelOfOther_IsRequiredAndHas200Signs()
    {
        const string Link = "https://example.test";

        Accepted(check: ContactValues.Check(type: ContactType.Other, value: Link, label: Signs(count: 200)));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Other, value: Link, label: Signs(count: 201)),
                violations: Broken(field: LibraryField.Label, kind: RuleKind.TooLong, limit: 200));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Other, value: Link, label: " "),
                violations: Broken(field: LibraryField.Label, kind: RuleKind.Required));
        ShouldBreak(
                check: ContactValues.Check(type: ContactType.Other, value: null, label: null),
                violations:
                [
                    Broken(field: LibraryField.ContactValue, kind: RuleKind.Required),
                    Broken(field: LibraryField.Label, kind: RuleKind.Required),
                ]);
    }

    /// <summary>No type but Other takes a label.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">A value of the type.</param>
    [Theory]
    [InlineData(ContactType.Email, "ada@example.test")]
    [InlineData(ContactType.Phone, "600")]
    [InlineData(ContactType.LinkedIn, "https://example.test")]
    [InlineData(ContactType.GitHub, "https://example.test")]
    [InlineData(ContactType.Website, "https://example.test")]
    public void CheckContact_LabelOfAnotherType_IsInvalid(ContactType type, string value)
    {
        ShouldBreak(
                check: ContactValues.Check(type: type, value: value, label: "Work"),
                violations: Broken(field: LibraryField.Label, kind: RuleKind.Invalid));
    }

    /// <summary>
    /// A type that is unknown, or a number that is no type, is refused; a missing value is told beside it.
    /// </summary>
    /// <param name="type">The number of the type.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void CheckContact_UnknownType_IsInvalid(int type)
    {
        ShouldBreak(
                check: ContactValues.Check(type: (ContactType)type, value: "600", label: null),
                violations: Broken(field: LibraryField.ContactType, kind: RuleKind.Invalid));
        ShouldBreak(
                check: ContactValues.Check(type: (ContactType)type, value: null, label: null),
                violations:
                [
                    Broken(field: LibraryField.ContactType, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.ContactValue, kind: RuleKind.Required),
                ]);
    }

    /// <summary>A job needs a company of at most 200 signs; its description is optional and has at most 300.</summary>
    [Fact]
    public void CheckJob_CompanyAndDescription_HaveTheirLimits()
    {
        JobValues values = Accepted(
                check: JobValues.Check(company: Signs(count: 200), description: Signs(count: 300)));

        values.Company.Length.ShouldBe(expected: 200);
        values.Description.ShouldNotBeNull().Length.ShouldBe(expected: 300);
        Accepted(check: JobValues.Check(company: "Example Ltd", description: " ")).Description.ShouldBeNull();
        ShouldBreak(
                check: JobValues.Check(company: Signs(count: 201), description: Signs(count: 301)),
                violations:
                [
                    Broken(field: LibraryField.Company, kind: RuleKind.TooLong, limit: 200),
                    Broken(field: LibraryField.JobDescription, kind: RuleKind.TooLong, limit: 300),
                ]);
        ShouldBreak(
                check: JobValues.Check(company: " ", description: null),
                violations: Broken(field: LibraryField.Company, kind: RuleKind.Required));
    }

    /// <summary>A role needs a title and a start; no end means that the person still holds it.</summary>
    [Fact]
    public void CheckRole_NoEndAndNoLocation_IsAccepted()
    {
        RoleValues values = Accepted(
                check: RoleValues.Check(title: " Team  Lead ", start: "2021-03", end: null, location: ""));

        values.Title.ShouldBe(expected: "Team Lead");
        values.Start.ToString().ShouldBe(expected: "2021-03");
        values.End.ShouldBeNull();
        values.Location.ShouldBeNull();
    }

    /// <summary>A missing title and a missing start are told.</summary>
    /// <param name="missing">The missing text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CheckRole_NoTitleAndNoStart_AreRequired(string? missing)
    {
        ShouldBreak(
                check: RoleValues.Check(title: missing, start: missing, end: missing, location: missing),
                violations:
                [
                    Broken(field: LibraryField.Title, kind: RuleKind.Required),
                    Broken(field: LibraryField.Start, kind: RuleKind.Required),
                ]);
    }

    /// <summary>A date in another form than the written one is refused.</summary>
    /// <param name="date">The date.</param>
    [Theory]
    [InlineData("2021-13")]
    [InlineData("2021-3")]
    [InlineData("March 2021")]
    [InlineData("1899")]
    public void CheckRole_NoDate_IsInvalid(string date)
    {
        ShouldBreak(
                check: RoleValues.Check(title: "Lead", start: date, end: null, location: null),
                violations: Broken(field: LibraryField.Start, kind: RuleKind.Invalid));
        ShouldBreak(
                check: RoleValues.Check(title: "Lead", start: "2021", end: date, location: null),
                violations: Broken(field: LibraryField.End, kind: RuleKind.Invalid));
    }

    /// <summary>An end before its start is refused, and the error names the end.</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData("2021-03", "2021-02")]
    [InlineData("2021-03", "2020")]
    [InlineData("2021", "2020-12")]
    public void CheckRole_EndBeforeItsStart_IsInvalid(string start, string end)
    {
        ShouldBreak(
                check: RoleValues.Check(title: "Lead", start: start, end: end, location: null),
                violations: Broken(field: LibraryField.End, kind: RuleKind.Invalid));
    }

    /// <summary>An end in the year of the start is accepted when one has no month, and so is the same month.</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData("2021-03", "2021")]
    [InlineData("2021", "2021-01")]
    [InlineData("2021-03", "2021-03")]
    [InlineData("2099", "2100")]
    public void CheckRole_EndInTheYearOfTheStart_IsAccepted(string start, string end)
    {
        Accepted(check: RoleValues.Check(title: "Lead", start: start, end: end, location: null))
                .End.ShouldNotBeNull().ToString().ShouldBe(expected: end);
    }

    /// <summary>
    /// The rule of two dates names the fields it was told: an end before its start is refused on the end, whatever the
    /// two fields are.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData("2021-03", "2020")]
    [InlineData("2021-03", "2021-02")]
    [InlineData("2021", "2020-12")]
    public void ReadDates_EndBeforeItsStart_IsInvalidOnTheEnd(string start, string end)
    {
        foreach ((LibraryField startField, LibraryField endField) in _datePairs)
        {
            ShouldBreak(
                    check: DatesOf(startField: startField, start: start, endField: endField, end: end),
                    violations: Broken(field: endField, kind: RuleKind.Invalid));
        }
    }

    /// <summary>
    /// Two dates in order are accepted as they were given, and so is every pair of which one date or both are missing:
    /// nothing is refused, and no date is made up for the missing one.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    [Theory]
    [InlineData("2020", "2020-01")]
    [InlineData("2020-12", "2020")]
    [InlineData("2020-05", "2020-05")]
    [InlineData("2020-05", "2021-01")]
    [InlineData("2020-05", null)]
    [InlineData("2020-05", " ")]
    [InlineData(null, "1900")]
    [InlineData("", "2020-01")]
    [InlineData(null, null)]
    [InlineData("", " ")]
    public void ReadDates_InOrderOrMissing_AreKeptAsGiven(string? start, string? end)
    {
        foreach ((LibraryField startField, LibraryField endField) in _datePairs)
        {
            PartialDate?[] dates = Accepted(
                    check: DatesOf(startField: startField, start: start, endField: endField, end: end));

            dates.Select(selector: date => date?.ToString()).ShouldBe(expected: [Given(date: start), Given(date: end)]);
        }
    }

    /// <summary>A date in another form is refused on its own field and is not compared.</summary>
    [Fact]
    public void ReadDates_NoDate_IsInvalidOnItsField()
    {
        (LibraryField startField, LibraryField endField) = _datePairs[0];

        ShouldBreak(
                check: DatesOf(startField: startField, start: "2021-13", endField: endField, end: "1900"),
                violations: Broken(field: startField, kind: RuleKind.Invalid));
        ShouldBreak(
                check: DatesOf(startField: startField, start: "2100", endField: endField, end: "1899"),
                violations: Broken(field: endField, kind: RuleKind.Invalid));
    }

    /// <summary>
    /// Every field has a path in the body of a request, and no two fields have the same one: a path is the name of the
    /// field in camel case, but for the few that are named here.
    /// </summary>
    [Fact]
    public void PathOf_EveryField_IsItsOwn()
    {
        LibraryField[] fields = Enum.GetValues<LibraryField>();

        string[] paths = PathsOf(fields: fields);

        paths.ShouldBeUnique(comparer: StringComparer.Ordinal);
        paths.ShouldBe(expected: fields.Select(selector: NameOf));
    }

    /// <summary>A title and a location have at most 200 signs.</summary>
    [Fact]
    public void CheckRole_201Signs_AreTooLong()
    {
        Accepted(check: RoleValues.Check(
                title: Signs(count: 200),
                start: "2021",
                end: null,
                location: Signs(count: 200)));
        ShouldBreak(
                check: RoleValues.Check(
                        title: Signs(count: 201),
                        start: "2021",
                        end: null,
                        location: Signs(count: 201)),
                violations:
                [
                    Broken(field: LibraryField.Title, kind: RuleKind.TooLong, limit: 200),
                    Broken(field: LibraryField.Location, kind: RuleKind.TooLong, limit: 200),
                ]);
    }

    /// <summary>Every broken field is told, not only the first one.</summary>
    [Fact]
    public void CheckRole_SeveralBrokenFields_ListsAllOfThem()
    {
        ShouldBreak(
                check: RoleValues.Check(title: null, start: "soon", end: "later", location: "a\u0000"),
                violations:
                [
                    Broken(field: LibraryField.Title, kind: RuleKind.Required),
                    Broken(field: LibraryField.Start, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.End, kind: RuleKind.Invalid),
                    Broken(field: LibraryField.Location, kind: RuleKind.Invalid),
                ]);
    }

    /// <summary>A bullet is stored as its formatted text.</summary>
    [Fact]
    public void CheckBullet_Text_IsStoredInItsOneForm()
    {
        Accepted(check: BulletValues.Check(runs: [Run(text: " Led  a team ")]))
                .Text.Runs.ShouldBe(expected: [Run(text: "Led a team")]);
    }

    /// <summary>A bullet without a sign is missing, and one with a control character is refused.</summary>
    [Fact]
    public void CheckBullet_EmptyOrRefusedCharacter_NamesTheText()
    {
        ShouldBreakBullet(kind: RuleKind.Required, limit: null, runs: []);
        ShouldBreakBullet(kind: RuleKind.Required, limit: null, runs: [Run(text: " \n")]);
        ShouldBreakBullet(kind: RuleKind.Invalid, limit: null, runs: [Run(text: "a\u0000")]);
    }

    /// <summary>A list that holds a missing run is refused, never read without it; no list is a missing text.</summary>
    [Fact]
    public void CheckBullet_MissingRunOrNoList_NamesTheText()
    {
        ShouldBreak(
                check: BulletValues.Check(runs: [Run(text: "Led"), null]),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.Invalid));
        ShouldBreak(
                check: BulletValues.Check(runs: null),
                violations: Broken(field: LibraryField.Text, kind: RuleKind.Required));
    }

    /// <summary>A bullet has at most 2000 signs, 80 runs, and 4000 signs with its addresses.</summary>
    [Fact]
    public void CheckBullet_OverALimit_NamesTheTextAndTheLimit()
    {
        TextRun[] runs =
        [
            .. Enumerable.Range(start: 0, count: 81)
                    .Select(selector: index => new TextRun(text: "a", isBold: index % 2 == 0, link: null)),
        ];
        TextRun[] links =
        [
            .. "abcd".Select(selector: sign => Run(text: $"{sign}", link: LinkOf(sign: sign, count: 999))),
        ];

        Accepted(check: BulletValues.Check(runs: [Run(text: Signs(count: 2000))]));
        ShouldBreakBullet(kind: RuleKind.TooLong, limit: 2000, runs: [Run(text: Signs(count: 2001))]);
        Accepted(check: BulletValues.Check(runs: runs[..80]));
        ShouldBreakBullet(kind: RuleKind.TooLong, limit: 80, runs: runs);
        Accepted(check: BulletValues.Check(runs: links));
        ShouldBreakBullet(kind: RuleKind.TooLong, limit: 4000, runs: [.. links, Run(text: "x")]);
    }

    /// <summary>A wrong address of a link names the link and not the text.</summary>
    [Fact]
    public void CheckBullet_Link_NamesTheLink()
    {
        Accepted(check: BulletValues.Check(runs: [Run(text: "site", link: LinkOf(sign: 'a', count: 1000))]));
        ShouldBreak(
                check: BulletValues.Check(runs: [Run(text: "site", link: LinkOf(sign: 'a', count: 1001))]),
                violations: Broken(field: LibraryField.TextLink, kind: RuleKind.TooLong, limit: 1000));
        ShouldBreak(
                check: BulletValues.Check(runs: [Run(text: "site", link: "javascript:alert(1)")]),
                violations: Broken(field: LibraryField.TextLink, kind: RuleKind.Invalid));
    }

    private const string ApplicationAssembly = "ResumeConstructor.Core.Application";
    private const string PathsTypeName = $"{ApplicationAssembly}.Library.LibraryFieldPaths";
    private const string ErrorsMethodName = "ErrorsOf";
    private const string PathPropertyName = "Path";

    private static readonly (LibraryField Start, LibraryField End)[] _datePairs =
    [
        (LibraryField.Start, LibraryField.End),
        (LibraryField.Issued, LibraryField.Expires),
    ];

    private static string? Given(string? date)
    {
        return string.IsNullOrWhiteSpace(value: date) ? null : date;
    }

    private static Checked<PartialDate?[]> DatesOf(
            LibraryField startField,
            string? start,
            LibraryField endField,
            string? end)
    {
        var reader = new ValueReader();
        (PartialDate? startDate, PartialDate? endDate) = reader.ReadDates(
                startField: startField,
                start: start,
                endField: endField,
                end: end);
        return reader.Answer<PartialDate?[]>(values: [startDate, endDate]);
    }

    /// <summary>
    /// Asks the application layer for the path of each field. The tests do not reference that layer, so its type is
    /// found by its name.
    /// </summary>
    private static string[] PathsOf(IReadOnlyList<LibraryField> fields)
    {
        RuleViolation[] violations =
        [
            .. fields.Select(selector: field => Broken(field: field, kind: RuleKind.Required)),
        ];
        object? errors = Assembly.Load(assemblyString: ApplicationAssembly)
                .GetType(name: PathsTypeName, throwOnError: false)
                .ShouldNotBeNull(customMessage: $"There is no type {PathsTypeName}.")
                .GetMethod(name: ErrorsMethodName, bindingAttr: BindingFlags.Static | BindingFlags.NonPublic)
                .ShouldNotBeNull(customMessage: $"There is no method {ErrorsMethodName}.")
                .Invoke(obj: null, parameters: [violations, string.Empty]);
        return
        [
            .. errors.ShouldBeAssignableTo<IEnumerable<object>>().ShouldNotBeNull()
                    .Select(selector: error => error.GetType().GetProperty(name: PathPropertyName)
                            .ShouldNotBeNull()
                            .GetValue(obj: error)
                            .ShouldBeOfType<string>()),
        ];
    }

    private static string NameOf(LibraryField field)
    {
        return field switch
        {
            LibraryField.ContactType => "type",
            LibraryField.ContactValue => "value",
            LibraryField.JobDescription => "description",
            LibraryField.Text => "runs",
            LibraryField.TextLink => "runs.link",
            _ => JsonNamingPolicy.CamelCase.ConvertName(name: field.ToString()),
        };
    }

    private static string Signs(int count)
    {
        return new string(c: 'a', count: count);
    }

    private static string LinkOf(char sign, int count)
    {
        return "https://example.test/".PadRight(totalWidth: count, paddingChar: sign);
    }

    private static TextRun Run(string text, string? link = null)
    {
        return new TextRun(text: text, isBold: false, link: link);
    }

    private static RuleViolation Broken(LibraryField field, RuleKind kind, int? limit = null)
    {
        return new RuleViolation(field: field, kind: kind, limit: limit);
    }

    private static T Accepted<T>(Checked<T> check)
            where T : class
    {
        check.Violations.ShouldBeEmpty();
        check.IsAccepted.ShouldBeTrue();
        return check.Values.ShouldNotBeNull();
    }

    private static void ShouldBreak<T>(Checked<T> check, params IReadOnlyList<RuleViolation> violations)
            where T : class
    {
        check.Violations.ShouldBe(expected: violations);
        check.IsAccepted.ShouldBeFalse();
        check.Values.ShouldBeNull();
    }

    private static void ShouldBreakBullet(RuleKind kind, int? limit, TextRun[] runs)
    {
        ShouldBreak(
                check: BulletValues.Check(runs: runs),
                violations: Broken(field: LibraryField.Text, kind: kind, limit: limit));
    }
}
