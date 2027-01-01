using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs that a signed-in user gets nothing from the library of another user, on a host where both have a full one:
/// the user reads only the own library, and a change that names the library of the other one is answered as if that
/// library did not exist.
/// </summary>
public sealed class WrongUserTests
{
    /// <summary>
    /// A save of the profile that names the library of another user answers 404 with the code <c>NotFound</c>. A caller
    /// can see no difference to the answer for a library that nobody has, in the status, the headers or the body, apart
    /// from the trace id of the request. No row of either user changes, their revisions and changes included.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_LibraryOfAnotherUser_Answers404AndChangesNothingOfBoth()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid accountId = await SignInWithALibraryAsync(factory: factory, client: client, email: Email);
        Guid otherId = await SignInWithALibraryAsync(factory: factory, client: other, email: OtherEmail);
        IReadOnlyList<string> own = await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId);
        IReadOnlyList<string> foreign = await StoredLibraryRows.ReadAsync(factory: factory, accountId: otherId);

        LibraryAnswer ofAnotherUser = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: otherId, fullName: "Ada Intruder", version: 1));
        LibraryAnswer ofNobody = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: Guid.NewGuid(), fullName: "Ada Intruder", version: 1));

        ofAnotherUser.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        ofAnotherUser.WithoutTheTraceId().ShouldBe(expected: ofNobody.WithoutTheTraceId());
        StoredLibraryRows.CountOf(rows: own, table: "library_item").ShouldBe(expected: 9);
        StoredLibraryRows.CountOf(rows: foreign, table: "library_item").ShouldBe(expected: 9);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBe(expected: own);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: otherId)).ShouldBe(expected: foreign);
    }

    /// <summary>
    /// A user who stored nothing reads an empty library, whatever another user stored, and after a save only the own
    /// profile. The answer of the other user stays as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_AnotherUser_ShowsItsOwnLibraryOnly()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        await SignInWithALibraryAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);

        LibraryAnswer empty = await LibraryCalls.GetLibraryAsync(client: other);
        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: other,
                body: LibraryCalls.ProfileBody(libraryId: otherId, fullName: "Grace Example"));
        LibraryAnswer own = await LibraryCalls.GetLibraryAsync(client: other);
        LibraryAnswer after = await LibraryCalls.GetLibraryAsync(client: client);

        empty.ShouldHoldJson(expected: $$"""{"libraryId":"{{otherId}}","contacts":[],"jobs":[]}""");
        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        own.ShouldHoldJson(expected: $$"""
                {
                  "libraryId": "{{otherId}}",
                  "profile": {"version": 1, "fullName": "Grace Example"},
                  "contacts": [],
                  "jobs": []
                }
                """);
        before.Text.ShouldContain(expected: "Ada Example");
        after.Text.ShouldBe(expected: before.Text);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static async Task<Guid> SignInWithALibraryAsync(
            ResumeApiFactory factory,
            HttpClient client,
            string email)
    {
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: email);
        await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        return accountId;
    }
}
