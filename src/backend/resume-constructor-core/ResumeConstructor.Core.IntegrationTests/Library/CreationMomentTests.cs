using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs that an answer names the moment an item was made, each proof for every list of <see cref="LibraryLists"/>.
/// A reader tells by it whether an item is newer than something else, so no edit may change it.
/// </summary>
public sealed class CreationMomentTests
{
    /// <summary>Gets the names of the lists, one case for each entry of <see cref="LibraryLists"/>.</summary>
    public static TheoryData<string> Lists
    {
        get { return [.. LibraryLists.All.Select(selector: list => list.Name)]; }
    }

    /// <summary>
    /// A new item is answered with the moment of its add, by the clock of the service. An edit an hour later answers
    /// the same moment beside the next version, and so does the library.
    /// </summary>
    /// <param name="list">The name of the list in <see cref="LibraryLists"/>.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(Lists))]
    public async Task AddThenEdit_ItemOfAList_KeepsTheMomentOfTheAdd(string list)
    {
        var clock = new TestClock(now: TimeProvider.System.GetUtcNow());
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: "ada.lovelace@example.test");
        LibraryLists.Entry entry = LibraryLists.Find(name: list);
        clock.Advance(by: TimeSpan.FromMinutes(minutes: 1));
        DateTimeOffset made = clock.GetUtcNow();

        LibraryAnswer added = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: entry.AddressOf(filled),
                body: entry.NewItemOf(filled.LibraryId));
        clock.Advance(by: TimeSpan.FromHours(hours: 1));
        LibraryAnswer edited = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(
                        list: entry.AddressOfItems,
                        id: added.Body["id"].ShouldNotBeNull().GetValue<Guid>()),
                body: entry.EditOfTheNewItem());
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        MomentOf(item: added.Body).ShouldBe(expected: made);
        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        edited.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 2);
        MomentOf(item: edited.Body).ShouldBe(expected: made);
        entry.ReadFrom(library: library.Body)[2].ShouldNotBeNull().ToJsonString()
                .ShouldBe(expected: edited.Body.ToJsonString());
    }

    private static DateTimeOffset MomentOf(JsonObject item)
    {
        return item["createdAt"].ShouldNotBeNull().GetValue<DateTimeOffset>();
    }
}
