using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the route that puts library items into a resume and leaves them out. What the user ticks is stored as it
/// was sent, up to 500 items at once and with no rule about what stands under what. A request that is refused stores
/// nothing of what it named.
/// </summary>
public sealed class ResumeItemTests
{
    /// <summary>
    /// 500 items go in by one request, which fits the bound of a body. The answer has a row for each of them, and the
    /// next read answers the same.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_500ItemsInOneRequest_StoresAllOfThem()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (Guid id, Guid[] items) = await SignInWithItemsAsync(factory: factory, client: client, count: 500);

        LibraryAnswer ticked = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, itemIds: items);

        string[] rows = [.. items.Select(selector: item => ResumeCalls.Row(itemId: item, isShown: true))];
        ResumeCalls.ShouldHoldRows(answer: ticked, revision: 2, items: rows);
        ticked.IsNoStore.ShouldBeTrue();
        ResumeCalls.ShouldHoldRows(
                answer: await ResumeCalls.GetAsync(client: client, resumeId: id),
                revision: 2,
                items: rows);
    }

    /// <summary>
    /// 501 items of the library answer 400 with the field and the bound, and none of them is in the resume.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_501Items_Answers400WithTheBoundAndStoresNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (Guid id, Guid[] items) = await SignInWithItemsAsync(factory: factory, client: client, count: 501);
        LibraryAnswer before = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: false, items[0]);

        LibraryAnswer refused = await ResumeCalls.ShowAsync(
                client: client,
                resumeId: id,
                isShown: true,
                itemIds: items);

        before.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: before.Text);
        refused.ShouldNameTheFields(expected: ["itemIds TooLong 500"]);
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A tick without an item and one that names an item twice answer 400 with the field, and the resume stays as it
    /// is, the item beside the one that stands twice included.
    /// </summary>
    /// <param name="jobs">The jobs of the library that the request names, each by its number from zero.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData]
    [InlineData(0, 0)]
    [InlineData(1, 0, 1)]
    public async Task ShowItems_NoItemOrOneTwice_Answers400AndStoresNothing(params int[] jobs)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);

        LibraryAnswer refused = await ResumeCalls.ShowAsync(
                client: client,
                resumeId: filled.ResumeId,
                isShown: false,
                itemIds: [.. jobs.Select(selector: job => filled.Library.JobIds[job])]);

        refused.ShouldNameTheFields(expected: ["itemIds Invalid"]);
        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// The same request again, as after an answer that got lost, answers the same rows with the same revision. It
    /// writes no row and no change.
    /// </summary>
    /// <param name="isShown">Whether the items are put in or left out.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowItems_TheSameAgain_AnswersTheSameAndWritesNothing(bool isShown)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        Guid[] items = [library.JobIds[0], library.ContactIds[1]];
        LibraryAnswer first = await ResumeCalls.ShowAsync(
                client: client,
                resumeId: id,
                isShown: isShown,
                itemIds: items);
        IReadOnlyList<string> stored = await StoredLibraryRows.ReadAsync(
                factory: factory,
                accountId: library.LibraryId);

        LibraryAnswer again = await ResumeCalls.ShowAsync(
                client: client,
                resumeId: id,
                isShown: isShown,
                itemIds: items);

        string[] rows = [.. items.Select(selector: item => ResumeCalls.Row(itemId: item, isShown: isShown))];
        ResumeCalls.ShouldHoldRows(answer: first, revision: 2, items: rows);
        ResumeCalls.ShouldHoldRows(answer: again, revision: 2, items: rows);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: library.LibraryId)).ShouldBe(expected: stored);
    }

    /// <summary>
    /// A ticked bullet is stored as it was sent, under a role the resume says nothing about and under one that is left
    /// out. The server makes no row for an item that the request does not name and changes none.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_ChildOfAnItemThatIsNotIn_StoresExactlyWhatWasSent()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        (Guid role, Guid bullet, Guid secondBullet) = (library.RoleIds[0], library.BulletIds[0], library.BulletIds[1]);

        LibraryAnswer alone = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, bullet);
        LibraryAnswer leftOut = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: false, role);
        LibraryAnswer underIt = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, secondBullet);

        ResumeCalls.ShouldHoldRows(
                answer: alone,
                revision: 2,
                ResumeCalls.Row(itemId: bullet, isShown: true));
        ResumeCalls.ShouldHoldRows(
                answer: leftOut,
                revision: 3,
                ResumeCalls.Row(itemId: bullet, isShown: true),
                ResumeCalls.Row(itemId: role, isShown: false));
        foreach (LibraryAnswer answer in (LibraryAnswer[])
                [underIt, await ResumeCalls.GetAsync(client: client, resumeId: id)])
        {
            ResumeCalls.ShouldHoldRows(
                    answer: answer,
                    revision: 4,
                    ResumeCalls.Row(itemId: bullet, isShown: true),
                    ResumeCalls.Row(itemId: role, isShown: false),
                    ResumeCalls.Row(itemId: secondBullet, isShown: true));
        }
    }

    /// <summary>
    /// An item that is put in, left out and put in again has one row, whose word changes each time. Its place in the
    /// order stays, and so does every other row.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ShowItems_InThenOutThenIn_ChangesTheWordOfOneRowOnly()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        (Guid job, Guid secondJob) = (library.JobIds[0], library.JobIds[1]);
        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, secondJob, job);

        LibraryAnswer ticked = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, job);
        LibraryAnswer removed = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: false, job);
        LibraryAnswer again = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, job);

        string other = ResumeCalls.Row(itemId: secondJob, position: 1);
        ResumeCalls.ShouldHoldRows(
                answer: ordered,
                revision: 2,
                other,
                ResumeCalls.Row(itemId: job, position: 2));
        string rowIn = ResumeCalls.Row(itemId: job, isShown: true, position: 2);
        string rowOut = ResumeCalls.Row(itemId: job, isShown: false, position: 2);
        ResumeCalls.ShouldHoldRows(answer: ticked, revision: 3, other, rowIn);
        ResumeCalls.ShouldHoldRows(answer: removed, revision: 4, other, rowOut);
        ResumeCalls.ShouldHoldRows(answer: again, revision: 5, other, rowIn);
    }

    /// <summary>
    /// A request that names an item which the library deleted answers 404, wherever the item stands among the others.
    /// None of the others is stored.
    /// </summary>
    /// <param name="place">The place of the deleted item among three, from zero.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ShowItems_DeletedItemAmongThree_Answers404AndStoresNone(int place)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        List<Guid> items = [filled.Library.SummaryIds[0], filled.Library.SkillIds[1]];
        items.Insert(index: place, item: filled.Library.ProjectIds[0]);
        await DeleteAsync(client: client, list: ApiRoutes.LibraryProjects, id: filled.Library.ProjectIds[0]);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);

        LibraryAnswer refused = await ResumeCalls.ShowAsync(
                client: client,
                resumeId: filled.ResumeId,
                isShown: true,
                itemIds: [.. items]);

        refused.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A ticked item that the library deletes keeps its row with its word and its place, so both are there again when
    /// the item comes back. The deletion does not change the resume, and a later change leaves the row as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteLibraryItem_TickedItem_KeepsItsRowInTheResume()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        (Guid project, Guid secondProject) = (library.ProjectIds[0], library.ProjectIds[1]);
        await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, secondProject, project);
        await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, project);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: id);

        await DeleteAsync(client: client, list: ApiRoutes.LibraryProjects, id: project);
        LibraryAnswer after = await ResumeCalls.GetAsync(client: client, resumeId: id);
        LibraryAnswer later = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, secondProject);

        string kept = ResumeCalls.Row(itemId: project, isShown: true, position: 2);
        ResumeCalls.ShouldHoldRows(
                answer: before,
                revision: 3,
                kept,
                ResumeCalls.Row(itemId: secondProject, position: 1));
        after.Text.ShouldBe(expected: before.Text);
        ResumeCalls.ShouldHoldRows(
                answer: later,
                revision: 4,
                kept,
                ResumeCalls.Row(itemId: secondProject, isShown: true, position: 1));
    }

    /// <summary>
    /// An item that comes into the library after the resumes has a row in none of them, also when it stands under an
    /// item that is in. The library answers the moment it was made, which is later than the one of each resume: from
    /// that the app knows that it is new.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLibraryItem_AfterTheResumes_HasNoRowAndALaterMoment()
    {
        var clock = new TestClock(now: _now, timersRun: false);
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid empty) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        Guid ticked = await ResumeCalls.AddAsync(client: client, libraryId: library.LibraryId);
        await ResumeCalls.ShowAsync(client: client, resumeId: ticked, isShown: true, library.JobIds[0]);
        LibraryAnswer[] before = await ReadAsync(client: client, empty, ticked);
        clock.Advance(by: TimeSpan.FromMinutes(minutes: 1));

        Guid contact = await PostAsync(
                client: client,
                address: ApiRoutes.LibraryContacts,
                body: LibraryCalls.AddContactBody(
                        libraryId: library.LibraryId,
                        type: "Email",
                        value: "ada.later@example.test"));
        Guid role = await PostAsync(
                client: client,
                address: LibraryCalls.RolesOf(jobId: library.JobIds[0]),
                body: LibraryCalls.RoleBody(title: "Night shift lead", start: "2026"));

        LibraryAnswer[] after = await ReadAsync(client: client, empty, ticked);
        after.Select(selector: resume => resume.Text)
                .ShouldBe(expected: before.Select(selector: resume => resume.Text));
        ResumeCalls.ShouldHoldRows(answer: after[0], revision: 1);
        ResumeCalls.ShouldHoldRows(
                answer: after[1],
                revision: 2,
                ResumeCalls.Row(itemId: library.JobIds[0], isShown: true));
        JsonObject stored = (await LibraryCalls.GetLibraryAsync(client: client)).Body;
        JsonObject[] added =
        [
            ItemIn(list: stored["contacts"], id: contact),
            ItemIn(list: ItemIn(list: stored["jobs"], id: library.JobIds[0])["roles"], id: role),
        ];
        foreach (JsonObject item in added)
        {
            MomentOf(body: item).ShouldBe(expected: _now.AddMinutes(minutes: 1));
            after.ShouldAllBe(elementPredicate: resume => MomentOf(body: resume.Body) < MomentOf(body: item));
        }
    }

    private const string Email = "ada.lovelace@example.test";

    private static readonly DateTimeOffset _now = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 9,
            minute: 30,
            second: 0,
            offset: TimeSpan.Zero);

    /// <summary>
    /// Makes an account with a resume without a row and as many items in its library as a test needs: contacts, then
    /// summaries, then skill groups, because one list holds at most 200.
    /// </summary>
    private static async Task<(Guid ResumeId, Guid[] Items)> SignInWithItemsAsync(
            ResumeApiFactory factory,
            HttpClient client,
            int count)
    {
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid[] items = await ResumeCalls.AddItemsAsync(
                factory: factory,
                accountId: accountId,
                count: count,
                add: AddItem);
        return (await ResumeCalls.AddAsync(client: client, libraryId: accountId), items);
    }

    private static LibraryChangeResult AddItem(UserLibrary library, ItemSeed seed, int index)
    {
        return (index / 200) switch
        {
            0 => library.Add(
                    seed: seed,
                    values: ContactValues.Check(
                            type: ContactType.Email,
                            value: $"ada.{index}@example.test",
                            label: null).Values.ShouldNotBeNull()),
            1 => library.Add(
                    seed: seed,
                    values: SummaryValues.Check(
                            runs: [new TextRun(text: $"Summary {index}", isBold: false, link: null)],
                            label: null).Values.ShouldNotBeNull()),
            _ => library.Add(
                    seed: seed,
                    values: SkillGroupValues.Check(name: $"Group {index}").Values.ShouldNotBeNull()),
        };
    }

    private static async Task DeleteAsync(HttpClient client, string list, Guid id)
    {
        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(client: client, list: list, id: id, version: 1);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
    }

    private static async Task<Guid> PostAsync(HttpClient client, string address, JsonObject body)
    {
        LibraryAnswer added = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: address,
                body: body);
        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        return added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    private static async Task<LibraryAnswer[]> ReadAsync(HttpClient client, params Guid[] resumeIds)
    {
        List<LibraryAnswer> answers = [];
        foreach (Guid id in resumeIds)
        {
            answers.Add(item: await ResumeCalls.GetAsync(client: client, resumeId: id));
        }

        return [.. answers];
    }

    private static JsonObject ItemIn(JsonNode? list, Guid id)
    {
        return list.ShouldNotBeNull().AsArray()
                .Select(selector: item => item.ShouldNotBeNull().AsObject())
                .Where(predicate: item => item["id"].ShouldNotBeNull().GetValue<Guid>() == id)
                .ShouldHaveSingleItem();
    }

    private static DateTimeOffset MomentOf(JsonObject body)
    {
        return body["createdAt"].ShouldNotBeNull().GetValue<DateTimeOffset>();
    }
}
