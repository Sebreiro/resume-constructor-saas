using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the route that saves the profile: what it stores and answers, which values it refuses, and that it never
/// writes over a profile the user did not see or into the library of another account.
/// </summary>
public sealed class ProfileTests
{
    /// <summary>Gets the values that break a rule, with the field errors of each.</summary>
    public static TheoryData<string?, string?, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { null, "Madrid", ["fullName Required"] },
                { "", null, ["fullName Required"] },
                { "  \u00a0 ", null, ["fullName Required"] },
                { new string(c: 'a', count: 201), null, ["fullName TooLong 200"] },
                { _hundredEmoji + "a", null, ["fullName TooLong 200"] },
                { "Ada \u0007 Example", null, ["fullName Invalid"] },
                { "Ada \0 Example", null, ["fullName Invalid"] },
                { "Ada Example", "Madrid \u0007", ["location Invalid"] },
                { " ", new string(c: 'b', count: 201), ["fullName Required", "location TooLong 200"] },
            };
        }
    }

    /// <summary>Gets a name and a location in several scripts.</summary>
    public static TheoryData<string, string> TextsOfManyScripts
    {
        get
        {
            return new()
            {
                { "Zoë Núñez-Łukasz", "Čačak" },
                { "Ada 👩🏽‍💻 Example", "🏝️" },
                { "عمر الخيام", "תל אביב" },
                { "<b>Ada</b> & {{x}} **y**", "\"Here\" 'there' \\ \u003c/script\u003e" },
                { _hundredEmoji, new string(c: 'é', count: 200) },
            };
        }
    }

    /// <summary>
    /// The first save, which names no version, answers the profile with the version 1, and the library then shows the
    /// same profile. A location that is left out is left out of both answers.
    /// </summary>
    /// <param name="location">The location, or nothing.</param>
    /// <param name="expected">The profile as JSON.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Madrid", """{"version":1,"fullName":"Ada Example","location":"Madrid"}""")]
    [InlineData(null, """{"version":1,"fullName":"Ada Example"}""")]
    public async Task PutProfile_FirstSave_AnswersItWithVersionOneAndTheReadShowsIt(string? location, string expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, location: location));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        saved.Text.ShouldBe(expected: expected);
        saved.IsNoStore.ShouldBeTrue();
        library.Body["profile"].ShouldNotBeNull().ToJsonString().ShouldBe(expected: expected);
    }

    /// <summary>
    /// A later save with the version the user saw replaces every value, also with none, and answers the next version.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_LaterSave_RaisesTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, location: "Madrid"));

        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, fullName: "Ada Other", version: 1));

        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        saved.Text.ShouldBe(expected: """{"version":2,"fullName":"Ada Other"}""");
    }

    /// <summary>
    /// Each save that changes something raises the revision of the library by one and writes one change with one entry,
    /// for the profile.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_Saved_WritesOneChangeSet()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        await LibraryCalls.PutProfileAsync(client: client, body: LibraryCalls.ProfileBody(libraryId: libraryId));
        IReadOnlyList<string> first = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);
        await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, fullName: "Ada Other", version: 1));
        IReadOnlyList<string> second = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        StoredLibraryRows.CountOf(rows: first, table: "change_set").ShouldBe(expected: 1);
        StoredLibraryRows.CountOf(rows: first, table: "change_entry").ShouldBe(expected: 1);
        first.ShouldContain(
                expected: $"library: account_id={libraryId}; revision=1",
                comparer: StringComparer.Ordinal);
        StoredLibraryRows.CountOf(rows: second, table: "change_set").ShouldBe(expected: 2);
        StoredLibraryRows.CountOf(rows: second, table: "change_entry").ShouldBe(expected: 2);
        second.ShouldContain(
                expected: $"library: account_id={libraryId}; revision=2",
                comparer: StringComparer.Ordinal);
    }

    /// <summary>A save of the values that are stored already is a success that stores and records nothing.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_TheSameValues_KeepsTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        await LibraryCalls.PutProfileAsync(client: client, body: LibraryCalls.ProfileBody(libraryId: libraryId));
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, version: 1));

        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        saved.Text.ShouldBe(expected: """{"version":1,"fullName":"Ada Example"}""");
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A name that is missing, blank, too long or holds a control character, and a location that breaks the same
    /// rules, answer 400 with every broken rule, and nothing is stored.
    /// </summary>
    /// <param name="fullName">The name, or nothing for a body without one.</param>
    /// <param name="location">The location, or nothing for a body without one.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public async Task PutProfile_WrongValues_Answers400WithTheFields(
            string? fullName,
            string? location,
            string[] expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, fullName: fullName, location: location));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.Code.ShouldBe(expected: "ValidationFailed");
        answer.FieldErrors.ShouldBe(expected: expected);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// Texts with accents, an emoji of several code points, right-to-left letters and signs that look like markup come
    /// back as typed. The longest name is counted in UTF-16 code units, as the app counts it: 100 emoji of two units
    /// each are 200, which fit.
    /// </summary>
    /// <param name="fullName">The name.</param>
    /// <param name="location">The location.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(TextsOfManyScripts))]
    public async Task PutProfile_TextsOfManyScripts_ComeBackAsTyped(string fullName, string location)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, fullName: fullName, location: location));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        saved.Body["fullName"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: fullName);
        saved.Body["location"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: location);
        library.Body["profile"].ShouldNotBeNull()["fullName"].ShouldNotBeNull().GetValue<string>()
                .ShouldBe(expected: fullName);
        library.Body["profile"].ShouldNotBeNull()["location"].ShouldNotBeNull().GetValue<string>()
                .ShouldBe(expected: location);
    }

    /// <summary>
    /// A save whose version is not the stored one answers 409 with the code <c>ItemChanged</c> and stores nothing:
    /// another version, no version while a profile exists, which another tab made meanwhile, and a version while none
    /// exists.
    /// </summary>
    /// <param name="hasProfile">Whether a profile is stored, with the version 1.</param>
    /// <param name="version">The version of the save, or nothing.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true, 2)]
    [InlineData(true, 0)]
    [InlineData(true, null)]
    [InlineData(false, 1)]
    public async Task PutProfile_AnotherVersion_Answers409AndStoresNothing(bool hasProfile, int? version)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        if (hasProfile)
        {
            await LibraryCalls.PutProfileAsync(client: client, body: LibraryCalls.ProfileBody(libraryId: libraryId));
        }

        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId, fullName: "Ada Late", version: version));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        StoredLibraryRows.CountOf(rows: before, table: "profile").ShouldBe(expected: hasProfile ? 1 : 0);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A form that was opened for another account answers 404 with the code <c>NotFound</c> and makes no library for
    /// either account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_LibraryOfAnotherAccount_Answers404AndStoresNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);

        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: otherId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        answer.IsNoStore.ShouldBeTrue();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: otherId)).ShouldBeEmpty();
    }

    /// <summary>
    /// The values are checked before the library, so wrong values with the library of another account answer the same
    /// 400 as with a library that nobody has and with the own one: the answer does not tell that an account exists.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_WrongValuesAndAnotherLibrary_Answers400()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);
        List<string> answers = [];

        foreach (Guid named in (Guid[])[otherId, Guid.NewGuid(), libraryId])
        {
            LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                    client: client,
                    body: LibraryCalls.ProfileBody(libraryId: named, fullName: " "));
            answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
            answer.FieldErrors.ShouldBe(expected: ["fullName Required"]);
            answers.Add(item: answer.WithoutTheTraceId());
        }

        answers[1].ShouldBe(expected: answers[0]);
        answers[2].ShouldBe(expected: answers[0]);
    }

    /// <summary>
    /// A body that is not the one of the route answers 400 without a code, and nothing is stored: no library id, one
    /// that is no id, a number for the name, and half of a surrogate pair, which is no text.
    /// </summary>
    /// <param name="members">The members of the body, with a place for the library id.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\"fullName\":\"Ada Example\"")]
    [InlineData("\"libraryId\":\"1\",\"fullName\":\"Ada Example\"")]
    [InlineData("\"libraryId\":\"{id}\",\"fullName\":5")]
    [InlineData("\"libraryId\":\"{id}\",\"fullName\":\"Ada \\ud83d\"")]
    public async Task PutProfile_BodyDoesNotBind_Answers400WithoutACode(string members)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        string named = members.Replace(
                oldValue: "{id}",
                newValue: libraryId.ToString(),
                comparisonType: StringComparison.Ordinal);
        using var content = new StringContent(
                content: $"{{{named}}}",
                encoding: Encoding.UTF8,
                mediaType: MediaTypeNames.Application.Json);

        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(client: client, content: content);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.Code.ShouldBeNull();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A save of a session whose account is gone answers 401 with the code <c>NotSignedIn</c>, and the answer deletes
    /// the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_AccountIsGone_Answers401AndEndsTheSession()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        await LibraryCalls.RemoveAccountAsync(factory: factory, accountId: libraryId);

        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: libraryId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeTrue();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static readonly string _hundredEmoji = new StringBuilder()
            .Insert(index: 0, value: "😀", count: 100)
            .ToString();
}
