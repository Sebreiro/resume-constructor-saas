using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the use cases of the profile and of the contacts: what each one stores and answers, and every refusal.
/// The contacts stand for every kind in the proofs of a deletion and of an order, which are written once.
/// </summary>
public sealed class ProfileAndContactUseCaseTests : IAsyncDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ProfileAndContactUseCaseTests"/> class.</summary>
    public ProfileAndContactUseCaseTests()
    {
        _host = _store.CreateHost();
    }

    /// <summary>The first save makes the profile and names no version.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task SaveProfile_FirstTime_AnswersVersionOne()
    {
        JsonElement profile = InMemoryLibraryStore.DoneItemOf(
                answer: await SaveProfileAsync(version: null, fullName: " Ada  Example "));

        ShouldBeProfile(profile: profile, fullName: "Ada Example", version: 1);
        _store.LastAction.ShouldBe(expected: ChangeAction.ProfileSaved);
        JsonElement library = await ReadAsync();
        library.GetProperty(propertyName: "Profile").GetRawText().ShouldBe(expected: profile.GetRawText());
    }

    /// <summary>Another name raises the version, and the same one again keeps it.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task SaveProfile_VersionTheUserSaw_StoresTheValuesAndRaisesTheVersionOnce()
    {
        await SaveProfileAsync(version: null, fullName: "Ada Example");

        JsonElement other = await SaveProfileAsync(version: 1, fullName: "Ada Sample");
        JsonElement same = await SaveProfileAsync(version: 2, fullName: "Ada Sample");

        ShouldBeProfile(
                profile: InMemoryLibraryStore.DoneItemOf(answer: other),
                fullName: "Ada Sample",
                version: 2);
        ShouldBeProfile(
                profile: InMemoryLibraryStore.DoneItemOf(answer: same),
                fullName: "Ada Sample",
                version: 2);
    }

    /// <summary>
    /// A save with another version than the stored one changes nothing, also when it names none because its form was
    /// opened before the profile was made in another tab.
    /// </summary>
    /// <param name="version">The version of the save.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public async Task SaveProfile_AnotherVersion_AnswersItemChanged(int? version)
    {
        await SaveProfileAsync(version: null, fullName: "Ada Example");

        JsonElement answer = await SaveProfileAsync(version: version, fullName: "Ada Sample");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ItemChanged");
        JsonElement library = await ReadAsync();
        ShouldBeProfile(
                profile: library.GetProperty(propertyName: "Profile"),
                fullName: "Ada Example",
                version: 1);
    }

    /// <summary>A version of a profile that does not exist is another version too.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task SaveProfile_VersionWithoutAProfile_AnswersItemChanged()
    {
        JsonElement answer = await SaveProfileAsync(version: 1, fullName: "Ada Example");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ItemChanged");
    }

    /// <summary>A form of another account saves no profile, and the store is not even asked.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task SaveProfile_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore()
    {
        JsonElement answer = await SaveProfileAsync(
                version: null,
                fullName: "Ada Example",
                libraryId: _otherAccountId);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>Wrong values of a profile are refused the same way for the library of another account.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task SaveProfile_WrongValuesAndLibraryOfAnotherAccount_AnswersTheFieldErrors()
    {
        JsonElement answer = await SaveProfileAsync(
                version: null,
                fullName: null,
                location: new string(c: 'a', count: 201),
                libraryId: _otherAccountId);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["fullName Required", "location TooLong 200"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A contact of each type is stored at the end and answered with its type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">A value of the type.</param>
    /// <param name="label">The label, which only the last type has.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData("Email", "ada@example.test", null)]
    [InlineData("Phone", "+34 600 000 000", null)]
    [InlineData("LinkedIn", "https://in.example.test/ada", null)]
    [InlineData("GitHub", "https://git.example.test/ada", null)]
    [InlineData("Website", "https://ada.example.test", null)]
    [InlineData("Other", "https://blog.example.test", "Blog")]
    public async Task AddContact_EachType_AnswersTheContactAndTheLibraryHoldsIt(
            string type,
            string value,
            string? label)
    {
        await AddContactAsync(value: "first@example.test");

        JsonElement contact = InMemoryLibraryStore.DoneItemOf(answer: await AddAsync(
                libraryId: _accountId,
                values: ContactOf(type: type, value: value, label: label)));

        _store.LastAction.ShouldBe(expected: ChangeAction.ContactAdded);
        contact.GetProperty(propertyName: "Type").GetString().ShouldBe(expected: type);
        contact.GetProperty(propertyName: "Value").GetString().ShouldBe(expected: value);
        contact.GetProperty(propertyName: "Label").GetString().ShouldBe(expected: label);
        contact.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 1);
        contact.GetProperty(propertyName: "Id").GetGuid().Version.ShouldBe(expected: 7);
        JsonElement contacts = (await ReadAsync()).GetProperty(propertyName: "Contacts");
        contacts.GetArrayLength().ShouldBe(expected: 2);
        contacts[1].GetRawText().ShouldBe(expected: contact.GetRawText());
    }

    /// <summary>A contact without a known type is refused at its type.</summary>
    /// <param name="type">A type that is none.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData("Unknown")]
    [InlineData("99")]
    public async Task AddContact_TypeThatIsNone_NamesTheType(string type)
    {
        JsonElement answer = await AddAsync(
                libraryId: _accountId,
                values: ContactOf(type: type, value: "ada@example.test", label: null));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["type Invalid"]);
    }

    /// <summary>A form of another account adds no contact, and the store is not even asked.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddContact_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore()
    {
        JsonElement answer = await AddAsync(libraryId: _otherAccountId, values: EmailOf(value: "ada@example.test"));

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>Wrong values of a contact are refused the same way for the library of another account.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddContact_WrongValuesAndLibraryOfAnotherAccount_AnswersTheFieldErrors()
    {
        JsonElement answer = await AddAsync(
                libraryId: _otherAccountId,
                values: ContactOf(type: "Email", value: "no address", label: "Work"));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["value InvalidEmail", "label Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A list of 200 contacts takes no more.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddContact_FullList_AnswersListFull()
    {
        ItemSeed[] seeds = NewSeeds(count: LibraryLimits.MaxItemsInList);
        await FillAsync(change: library =>
                seeds.Select(selector: seed => library.AddContact(seed: seed, values: Phone())).ToArray()[^1]);

        JsonElement answer = await AddAsync(libraryId: _accountId, values: EmailOf(value: "ada@example.test"));

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ListFull");
    }

    /// <summary>A library of 2,000 items takes no contact, also when the list of the contacts has room.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddContact_FullLibrary_AnswersLibraryFull()
    {
        const int Jobs = 10;
        ItemSeed[][] parts =
        [
            .. NewSeeds(count: LibraryLimits.MaxItemsInLibrary).Chunk(size: LibraryLimits.MaxItemsInLibrary / Jobs),
        ];
        await FillAsync(change: library =>
                parts.Select(selector: part => AddFullJob(library: library, part: part)).ToArray()[^1]);

        JsonElement answer = await AddAsync(libraryId: _accountId, values: EmailOf(value: "ada@example.test"));

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "LibraryFull");
    }

    /// <summary>An edit keeps the id, raises the version and is stored.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditContact_OtherValues_KeepsTheIdAndRaisesTheVersion()
    {
        Guid id = await AddContactAsync(value: "ada@example.test");

        JsonElement contact = InMemoryLibraryStore.DoneItemOf(
                answer: await EditAsync(id: id, version: 1, value: "other@example.test"));

        _store.LastAction.ShouldBe(expected: ChangeAction.ContactEdited);
        contact.GetProperty(propertyName: "Id").GetGuid().ShouldBe(expected: id);
        contact.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 2);
        contact.GetProperty(propertyName: "Value").GetString().ShouldBe(expected: "other@example.test");
        (await ReadAsync()).GetProperty(propertyName: "Contacts")[0].GetRawText()
                .ShouldBe(expected: contact.GetRawText());
    }

    /// <summary>An edit for another version than the stored one changes nothing.</summary>
    /// <param name="version">The version of the edit.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public async Task EditContact_AnotherVersion_AnswersItemChanged(int version)
    {
        Guid id = await AddContactAsync(value: "ada@example.test");

        JsonElement answer = await EditAsync(id: id, version: version, value: "other@example.test");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ItemChanged");
    }

    /// <summary>An id that no item has is not found.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditContact_UnknownId_AnswersNotFound()
    {
        await AddContactAsync(value: "ada@example.test");

        JsonElement answer = await EditAsync(id: _unknownId, version: 1, value: "other@example.test");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
    }

    /// <summary>A contact of another account answers exactly as an id that no item has.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditContact_IdOfAnotherAccount_AnswersNotFound()
    {
        ItemSeed seed = NewSeeds(count: 1)[0];
        await FillAsync(
                change: library => library.AddContact(seed: seed, values: Phone()),
                accountId: _otherAccountId);

        JsonElement answer = await EditAsync(id: seed.Id, version: 1, value: "other@example.test");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
    }

    /// <summary>The id of an item of another kind is not found.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditContact_IdOfAJob_AnswersNotFound()
    {
        ItemSeed[] seeds = NewSeeds(count: 2);
        await FillAsync(change: library => AddFullJob(library: library, part: seeds));

        JsonElement answer = await EditAsync(id: seeds[0].Id, version: 1, value: "other@example.test");

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
    }

    /// <summary>A wrong value is refused the same way for every id, so the refusal tells nothing of the id.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditContact_WrongValueAndUnknownId_AnswersTheFieldErrors()
    {
        JsonElement answer = await EditAsync(id: _unknownId, version: 1, value: " ");

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["value Required"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A deletion for another version leaves the contact where it is.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task DeleteContact_AnotherVersion_AnswersItemChanged()
    {
        Guid id = await AddContactAsync(value: "ada@example.test");

        JsonElement answer = await DeleteAsync(id: id, version: 2);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "ItemChanged");
        (await ContactIdsAsync()).ShouldBe(expected: [id]);
    }

    /// <summary>A contact is deleted once; after that its id is as unknown as any other.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task DeleteContact_Twice_AnswersNotFound()
    {
        Guid id = await AddContactAsync(value: "ada@example.test");

        JsonElement first = await DeleteAsync(id: id, version: 1);
        JsonElement second = await DeleteAsync(id: id, version: 1);

        InMemoryLibraryStore.ShouldEnd(answer: first, outcome: "Done");
        InMemoryLibraryStore.ShouldEnd(answer: second, outcome: "NotFound");
        _store.LastAction.ShouldBe(expected: ChangeAction.ContactDeleted);
        (await ContactIdsAsync()).ShouldBeEmpty();
    }

    /// <summary>The contacts take the order of the ids.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_AnotherOrder_IsStored()
    {
        Guid[] ids = await AddThreeContactsAsync();
        Guid[] order = [ids[2], ids[0], ids[1]];

        JsonElement answer = await ReorderAsync(ids: order);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        _store.LastAction.ShouldBe(expected: ChangeAction.ContactsReordered);
        (await ContactIdsAsync()).ShouldBe(expected: order);
    }

    /// <summary>The order the contacts already have is a success.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_TheSameOrderAgain_IsDone()
    {
        Guid[] ids = await AddThreeContactsAsync();

        JsonElement answer = await ReorderAsync(ids: ids);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "Done");
        (await ContactIdsAsync()).ShouldBe(expected: ids);
    }

    /// <summary>An order that names one item twice is no order, whether the ids exist or not.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_TheSameIdTwice_AnswersAFieldError()
    {
        JsonElement answer = await ReorderAsync(ids: [_unknownId, _unknownId]);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["ids Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>An order without an id is no order.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_EmptyList_AnswersAFieldError()
    {
        JsonElement answer = await ReorderAsync(ids: []);

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["ids Invalid"]);
        _store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>An order has at most as many ids as a list can hold items.</summary>
    /// <param name="count">The number of ids.</param>
    /// <param name="isTooLong">Whether that is more than a list can hold.</param>
    /// <returns>A task that completes when the proof is done.</returns>
    [Theory]
    [InlineData(200, false)]
    [InlineData(201, true)]
    public async Task ReorderContacts_MoreIdsThanAListHolds_AnswersTooLong(int count, bool isTooLong)
    {
        Guid[] ids = [.. NewSeeds(count: count).Select(selector: seed => seed.Id)];

        JsonElement answer = await ReorderAsync(ids: ids);

        if (isTooLong)
        {
            InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["ids TooLong 200"]);
        }
        else
        {
            InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        }
    }

    /// <summary>An order with an id that no contact has is not found.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_AnUnknownId_AnswersNotFound()
    {
        Guid[] ids = await AddThreeContactsAsync();

        JsonElement answer = await ReorderAsync(ids: [ids[2], ids[1], ids[0], _unknownId]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        (await ContactIdsAsync()).ShouldBe(expected: ids);
    }

    /// <summary>An order that leaves out a contact, as one that was added meanwhile, changes nothing.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task ReorderContacts_OneLeftOut_AnswersOrderChanged()
    {
        Guid[] ids = await AddThreeContactsAsync();

        JsonElement answer = await ReorderAsync(ids: [ids[1], ids[0]]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "OrderChanged");
        (await ContactIdsAsync()).ShouldBe(expected: ids);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _host.DisposeAsync();
    }

    private static readonly Guid _accountId = new(g: "0197a000-0000-7000-8000-000000000001");
    private static readonly Guid _otherAccountId = new(g: "0197a000-0000-7000-8000-000000000002");
    private static readonly Guid _unknownId = new(g: "0197a000-0000-7000-8000-000000000003");

    private readonly InMemoryLibraryStore _store = new(accountIds: [_accountId, _otherAccountId]);
    private readonly ResumeApiFactory _host;

    private static void ShouldBeProfile(JsonElement profile, string fullName, int version)
    {
        profile.GetProperty(propertyName: "FullName").GetString().ShouldBe(expected: fullName);
        profile.GetProperty(propertyName: "Location").GetString().ShouldBe(expected: "Madrid");
        profile.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: version);
    }

    private static ItemSeed[] NewSeeds(int count)
    {
        return
        [
            .. Enumerable.Range(start: 0, count: count).Select(selector: _ => new ItemSeed(
                    id: Guid.CreateVersion7(timestamp: InMemoryLibraryStore.Now),
                    createdAt: InMemoryLibraryStore.Now)),
        ];
    }

    private static ContactValues Phone()
    {
        return ContactValues.Check(type: ContactType.Phone, value: "1", label: null).Values.ShouldNotBeNull();
    }

    /// <summary>Adds a job, its first role and bullets under it, one item for each seed.</summary>
    private static LibraryChangeResult AddFullJob(UserLibrary library, ItemSeed[] part)
    {
        FormattedText text = BulletRules.Check(runs: [new TextRun(text: "a", isBold: false, link: null)])
                .Values.ShouldNotBeNull();
        LibraryChangeResult result = library.AddJob(
                jobSeed: part[0],
                jobValues: JobValues.Check(company: "Example Ltd", description: null).Values.ShouldNotBeNull(),
                roleSeed: part[1],
                roleValues: RoleValues.Check(title: "Engineer", start: "2020", end: null, location: null)
                        .Values.ShouldNotBeNull());
        foreach (ItemSeed seed in part.Skip(count: 2))
        {
            result = library.AddBullet(roleId: part[1].Id, seed: seed, text: text);
        }

        return result;
    }

    private static object ContactOf(string type, string? value, string? label)
    {
        return InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: [type, value, label]);
    }

    private static object EmailOf(string value)
    {
        return ContactOf(type: "Email", value: value, label: null);
    }

    private async Task FillAsync(Func<UserLibrary, LibraryChangeResult> change, Guid? accountId = null)
    {
        LibraryChangeResult? result = await _store.ChangeAsync(
                accountId: accountId ?? _accountId,
                action: ChangeAction.ContactAdded,
                change: (library, _) => change(library),
                cancellationToken: TestContext.Current.CancellationToken);
        result.ShouldNotBeNull().Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
    }

    private Task<JsonElement> SaveProfileAsync(
            int? version,
            string? fullName,
            string? location = "Madrid",
            Guid? libraryId = null)
    {
        object values = InMemoryLibraryStore.Dto(name: "ProfileValuesDto", values: [fullName, location]);
        return AskAsync(
                useCase: "ILibraryService.SaveProfileAsync",
                arguments: [_accountId, libraryId ?? _accountId, version, values]);
    }

    private Task<JsonElement> AddAsync(Guid libraryId, object values)
    {
        return AskAsync(useCase: "IContactService.AddAsync", arguments: [_accountId, libraryId, values]);
    }

    private async Task<Guid> AddContactAsync(string value)
    {
        JsonElement answer = await AddAsync(libraryId: _accountId, values: EmailOf(value: value));
        return InMemoryLibraryStore.DoneItemOf(answer: answer).GetProperty(propertyName: "Id").GetGuid();
    }

    private async Task<Guid[]> AddThreeContactsAsync()
    {
        return
        [
            await AddContactAsync(value: "first@example.test"),
            await AddContactAsync(value: "second@example.test"),
            await AddContactAsync(value: "third@example.test"),
        ];
    }

    private Task<JsonElement> EditAsync(Guid id, int version, string value)
    {
        return AskAsync(
                useCase: "IContactService.EditAsync",
                arguments: [_accountId, id, version, EmailOf(value: value)]);
    }

    private Task<JsonElement> DeleteAsync(Guid id, int version)
    {
        return AskAsync(useCase: "IContactService.DeleteAsync", arguments: [_accountId, id, version]);
    }

    private Task<JsonElement> ReorderAsync(Guid[] ids)
    {
        return AskAsync(useCase: "IContactService.ReorderAsync", arguments: [_accountId, ids]);
    }

    private async Task<JsonElement> ReadAsync()
    {
        return InMemoryLibraryStore.DoneItemOf(
                answer: await AskAsync(useCase: "ILibraryService.ReadAsync", arguments: [_accountId]));
    }

    private async Task<Guid[]> ContactIdsAsync()
    {
        JsonElement library = await ReadAsync();
        return
        [
            .. library.GetProperty(propertyName: "Contacts")
                    .EnumerateArray()
                    .Select(selector: contact => contact.GetProperty(propertyName: "Id").GetGuid()),
        ];
    }

    private Task<JsonElement> AskAsync(string useCase, object?[] arguments)
    {
        return InMemoryLibraryStore.AskAsync(host: _host, useCase: useCase, arguments: arguments);
    }
}
