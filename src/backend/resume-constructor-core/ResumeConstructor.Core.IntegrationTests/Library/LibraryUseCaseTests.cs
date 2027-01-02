using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of what every use case of the library has in common, on the read and on the adding of a job: the order of
/// the checks, the ids the server makes, and the answer for an account that is gone.
/// </summary>
public sealed class LibraryUseCaseTests
{
    /// <summary>A job is answered as it is stored, and the next read of the library shows the same.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_CorrectValues_AnswersTheJobWithItsRoleAndTheLibraryHoldsIt()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement job = InMemoryLibraryStore.DoneItemOf(answer: await AddJobAsync(
                host: host,
                libraryId: _accountId,
                job: JobOf(company: "  Example   Ltd "),
                role: RoleOf(title: "Engineer", start: "2020-01")));

        store.LastAction.ShouldBe(expected: ChangeAction.JobAdded);
        Text(element: job, name: "Company").ShouldBe(expected: "Example Ltd");
        Text(element: job, name: "Description").ShouldBe(expected: "Makes things");
        job.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 1);
        JsonElement role = job.GetProperty(propertyName: "Roles").EnumerateArray().ShouldHaveSingleItem();
        Text(element: role, name: "Title").ShouldBe(expected: "Engineer");
        Text(element: role, name: "Start").ShouldBe(expected: "2020-01");
        Text(element: role, name: "End").ShouldBe(expected: "2021");
        Text(element: role, name: "Location").ShouldBe(expected: "Madrid");
        role.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 1);
        role.GetProperty(propertyName: "Bullets").GetArrayLength().ShouldBe(expected: 0);
        JsonElement library = await ReadAsync(host: host);
        library.GetProperty(propertyName: "LibraryId").GetGuid().ShouldBe(expected: _accountId);
        library.GetProperty(propertyName: "Profile").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        library.GetProperty(propertyName: "Jobs").EnumerateArray().ShouldHaveSingleItem()
                .GetRawText().ShouldBe(expected: job.GetRawText());
    }

    /// <summary>The server makes the ids of new items, as version 7 Guids with the time of its clock.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_NewItems_HaveVersion7IdsOfTheClock()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement job = InMemoryLibraryStore.DoneItemOf(answer: await AddJobAsync(host: host));

        Guid[] ids = IdsOf(job: job);
        ids.ShouldBeUnique();
        ids.ShouldAllBe(elementPredicate: id => id.Version == 7);
        ids.Select(selector: TimeOf).ShouldAllBe(elementPredicate: time => time == InMemoryLibraryStore.Now);
    }

    /// <summary>A save that is done again after another one came in between keeps the ids of its first try.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_ChangeRunsTwice_KeepsTheSameIds()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId]) { IsBeatenOnce = true };
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement job = InMemoryLibraryStore.DoneItemOf(answer: await AddJobAsync(host: host));

        JsonElement stored = (await ReadAsync(host: host)).GetProperty(propertyName: "Jobs")
                .EnumerateArray()
                .ShouldHaveSingleItem();
        IdsOf(job: stored).ShouldBe(expected: IdsOf(job: job));
    }

    /// <summary>A refusal lists every broken value of the job and of its first role, each by its path.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_SeveralWrongValues_ListsThemWithTheirPaths()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement answer = await AddJobAsync(
                host: host,
                libraryId: _accountId,
                job: JobOf(company: new string(c: 'a', count: 201)),
                role: RoleOf(title: " ", start: "2020-13"));

        InMemoryLibraryStore.ShouldRefuse(
                answer: answer,
                errors: ["company TooLong 200", "role.title Required", "role.start Invalid"]);
        store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>A form of another account saves nothing, and the store is not even asked.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_LibraryOfAnotherAccount_AnswersNotFoundAndAsksNoStore()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId, _otherAccountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement answer = await AddJobAsync(host: host, libraryId: _otherAccountId);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "NotFound");
        store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Wrong values are refused the same way for the library of another account, so the refusal tells nothing of it.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_WrongValuesAndLibraryOfAnotherAccount_AnswersTheFieldErrors()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId, _otherAccountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement answer = await AddJobAsync(
                host: host,
                libraryId: _otherAccountId,
                job: JobOf(company: null),
                role: RoleOf(title: "Engineer", start: "2020"));

        InMemoryLibraryStore.ShouldRefuse(answer: answer, errors: ["company Required"]);
        store.Calls.ShouldBe(expected: 0);
    }

    /// <summary>The read of an account that is gone is no empty library.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Read_AccountIsGone_AnswersAccountGone()
    {
        var store = new InMemoryLibraryStore(accountIds: [_otherAccountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement answer = await InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: "ILibraryService.ReadAsync",
                arguments: [_accountId]);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "AccountGone");
    }

    /// <summary>A change for an account that is gone has the outcome by which the session ends.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task AddJob_AccountIsGone_AnswersAccountGone()
    {
        var store = new InMemoryLibraryStore(accountIds: [_otherAccountId]);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement answer = await AddJobAsync(host: host);

        InMemoryLibraryStore.ShouldEnd(answer: answer, outcome: "AccountGone");
    }

    /// <summary>
    /// A contact, a job, a role and a bullet are answered with the moment they were made. An edit on a later day keeps
    /// it, in its answer and in the read of the library. The other kinds have this proof with their use cases.
    /// </summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task EditItem_OfTheFirstKindsOnALaterDay_KeepsTheMomentItWasMade()
    {
        var clock = new TestClock(now: InMemoryLibraryStore.Now);
        var store = new InMemoryLibraryStore(accountIds: [_accountId]);
        await using ResumeApiFactory host = store.CreateHost(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        object contact = InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: ["Phone", "+00 1", null]);
        object otherContact = InMemoryLibraryStore.Dto(name: "ContactValuesDto", values: ["Phone", "+00 2", null]);

        Guid contactId = IdOf(item: await DoneAsync(
                host: host,
                useCase: "IContactService.AddAsync",
                arguments: [_accountId, contact]));
        clock.Advance(by: TimeSpan.FromHours(hours: 1));
        JsonElement job = InMemoryLibraryStore.DoneItemOf(answer: await AddJobAsync(host: host));
        Guid roleId = IdOf(item: job.GetProperty(propertyName: "Roles")[0]);
        clock.Advance(by: TimeSpan.FromHours(hours: 1));
        Guid bulletId = IdOf(item: await DoneAsync(
                host: host,
                useCase: "IBulletService.AddAsync",
                arguments: [roleId, RunOf(text: "Led")]));
        clock.Advance(by: TimeSpan.FromDays(days: 1));
        (string Port, Guid Id, object Values)[] edits =
        [
            ("IContactService", contactId, otherContact),
            ("IJobService", IdOf(item: job), JobOf(company: "Other Ltd")),
            ("IRoleService", roleId, RoleOf(title: "Lead", start: "2020")),
            ("IBulletService", bulletId, RunOf(text: "Built")),
        ];
        double[] edited = new double[edits.Length];
        for (int index = 0; index < edits.Length; index++)
        {
            (string port, Guid id, object values) = edits[index];
            edited[index] = HoursOf(item: await DoneAsync(
                    host: host,
                    useCase: $"{port}.EditAsync",
                    arguments: [id, 1, values]));
        }

        double[] hours = [0, 1, 1, 2];
        edited.ShouldBe(expected: hours);
        JsonElement library = await ReadAsync(host: host);
        JsonElement readJob = library.GetProperty(propertyName: "Jobs")[0];
        JsonElement readRole = readJob.GetProperty(propertyName: "Roles")[0];
        JsonElement[] read =
        [
            library.GetProperty(propertyName: "Contacts")[0],
            readJob,
            readRole,
            readRole.GetProperty(propertyName: "Bullets")[0],
        ];
        read.Select(selector: HoursOf).ShouldBe(expected: hours);
    }

    /// <summary>The library is read with its profile, and with every list in its order under its parent.</summary>
    /// <returns>A task that completes when the proof is done.</returns>
    [Fact]
    public async Task Read_Library_ListsEveryKindInItsOrder()
    {
        var store = new InMemoryLibraryStore(accountIds: [_accountId]);
        await store.ChangeAsync(
                accountId: _accountId,
                action: ChangeAction.JobAdded,
                change: FillLibrary,
                cancellationToken: TestContext.Current.CancellationToken);
        await using ResumeApiFactory host = store.CreateHost();

        JsonElement library = await ReadAsync(host: host);

        JsonElement profile = library.GetProperty(propertyName: "Profile");
        Text(element: profile, name: "FullName").ShouldBe(expected: "Ada Example");
        Text(element: profile, name: "Location").ShouldBe(expected: "Madrid");
        profile.GetProperty(propertyName: "Version").GetInt32().ShouldBe(expected: 1);
        TextsOf(list: library.GetProperty(propertyName: "Contacts"), name: "Type").ShouldBe(
                expected: ["Website", "Email", "Phone", "LinkedIn", "GitHub", "Other"]);
        JsonElement other = library.GetProperty(propertyName: "Contacts")[5];
        Text(element: other, name: "Value").ShouldBe(expected: "https://other.example.test");
        Text(element: other, name: "Label").ShouldBe(expected: "Blog");
        JsonElement jobs = library.GetProperty(propertyName: "Jobs");
        TextsOf(list: jobs, name: "Company").ShouldBe(expected: ["Second Ltd", "First Ltd"]);
        jobs[0].GetProperty(propertyName: "Roles").GetArrayLength().ShouldBe(expected: 1);
        JsonElement roles = jobs[1].GetProperty(propertyName: "Roles");
        TextsOf(list: roles, name: "Title").ShouldBe(expected: ["Lead", "Engineer"]);
        roles[0].GetProperty(propertyName: "Bullets").GetArrayLength().ShouldBe(expected: 0);
        JsonElement bullets = roles[1].GetProperty(propertyName: "Bullets");
        RunsOf(bullet: bullets[0]).ShouldBe(expected: ["Led  False ", "it True https://example.test"]);
        RunsOf(bullet: bullets[1]).ShouldBe(expected: ["Built it False "]);
        ShouldListTheSectionsTurned(library: library);
    }

    private const int ItemsOfTheFirstKinds = 13;

    private static readonly Guid _accountId = new(g: "0197a000-0000-7000-8000-000000000001");
    private static readonly Guid _otherAccountId = new(g: "0197a000-0000-7000-8000-000000000002");

    /// <summary>The seeds of the items of <see cref="FillLibrary"/>, made once, as the port asks for.</summary>
    private static readonly ItemSeed[] _seeds =
    [
        .. Enumerable.Range(start: 0, count: ItemsOfTheFirstKinds + LibraryFiller.ItemsOfTheSections)
                .Select(selector: _ => new ItemSeed(
                        id: Guid.CreateVersion7(timestamp: InMemoryLibraryStore.Now),
                        createdAt: InMemoryLibraryStore.Now)),
    ];

    private static LibraryChangeResult FillLibrary(UserLibrary library, DateTimeOffset now)
    {
        library.SaveProfile(
                version: null,
                values: ProfileValues.Check(fullName: "Ada Example", location: "Madrid").Values.ShouldNotBeNull());
        AddContact(library: library, seed: _seeds[0], type: ContactType.Email, value: "ada@example.test");
        AddContact(library: library, seed: _seeds[1], type: ContactType.Phone, value: "+34 600 000 000");
        AddContact(library: library, seed: _seeds[2], type: ContactType.LinkedIn, value: "https://in.example.test");
        AddContact(library: library, seed: _seeds[3], type: ContactType.GitHub, value: "https://git.example.test");
        AddContact(library: library, seed: _seeds[4], type: ContactType.Other, value: "https://other.example.test");
        AddContact(library: library, seed: _seeds[5], type: ContactType.Website, value: "https://example.test");
        AddJob(library: library, job: _seeds[6], company: "First Ltd", role: _seeds[7]);
        AddJob(library: library, job: _seeds[8], company: "Second Ltd", role: _seeds[9]);
        library.Add(parentId: _seeds[6].Id, seed: _seeds[10], values: RoleNamed(title: "Lead"));
        library.Add(parentId: _seeds[7].Id, seed: _seeds[11], values: BulletOf(new TextRun(
                text: "Built it",
                isBold: false,
                link: null)));
        library.Add(parentId: _seeds[7].Id, seed: _seeds[12], values: BulletOf(
                new TextRun(text: "Led ", isBold: false, link: null),
                new TextRun(text: "it", isBold: true, link: "https://example.test")));
        library.Order<Contact>(
                parentId: null,
                ids: [.. _seeds[5..6].Concat(second: _seeds[..5]).Select(selector: seed => seed.Id)]);
        library.Order<Job>(parentId: null, ids: [_seeds[8].Id, _seeds[6].Id]);
        library.Order<Role>(parentId: _seeds[6].Id, ids: [_seeds[10].Id, _seeds[7].Id]);
        LibraryFiller.AddSections(library: library, seeds: _seeds[ItemsOfTheFirstKinds..]);
        TurnSections(library: library);
        return library.Order<Bullet>(parentId: _seeds[7].Id, ids: [_seeds[12].Id, _seeds[11].Id]);
    }

    /// <summary>Puts each list of two that the filler added into the other order.</summary>
    private static void TurnSections(UserLibrary library)
    {
        Guid groupId = library.ListOf<SkillGroup>(parentId: null)[0].Id;
        Guid sectionId = library.ListOf<CustomSection>(parentId: null)[0].Id;
        Turn<Summary>(library: library, parentId: null);
        Turn<Education>(library: library, parentId: null);
        Turn<SkillGroup>(library: library, parentId: null);
        Turn<Skill>(library: library, parentId: groupId);
        Turn<SpokenLanguage>(library: library, parentId: null);
        Turn<Project>(library: library, parentId: null);
        Turn<Certification>(library: library, parentId: null);
        Turn<CustomSection>(library: library, parentId: null);
        Turn<CustomItem>(library: library, parentId: sectionId);
    }

    private static void Turn<TItem>(UserLibrary library, Guid? parentId)
            where TItem : LibraryItem
    {
        Guid[] ids = [.. library.ListOf<TItem>(parentId: parentId).Select(selector: item => item.Id)];
        ids.Length.ShouldBe(expected: 2);
        library.Order<TItem>(parentId: parentId, ids: [ids[1], ids[0]])
                .HasChanged.ShouldBeTrue();
    }

    private static void ShouldListTheSectionsTurned(JsonElement library)
    {
        (string List, string Name, string?[] Expected)[] lists =
        [
            ("Summaries", "Label", [null, "For a workshop"]),
            ("Education", "Qualification", ["Course in glazing", "Diploma in Joinery"]),
            ("SkillGroups", "Name", ["Measuring", "Hand tools"]),
            ("SpokenLanguages", "Name", ["Esperanto", "Castilian"]),
            ("Projects", "Name", ["Reading lamp", "Garden shed"]),
            ("Certifications", "Name", ["Basic first aid", "Safe lifting"]),
            ("CustomSections", "Title", ["Exhibitions", "Volunteer work"]),
        ];
        foreach ((string list, string name, string?[] expected) in lists)
        {
            TextsOf(list: library.GetProperty(propertyName: list), name: name).ShouldBe(expected: expected);
        }

        JsonElement groups = library.GetProperty(propertyName: "SkillGroups");
        groups[0].GetProperty(propertyName: "Skills").GetArrayLength().ShouldBe(expected: 0);
        TextsOf(list: groups[1].GetProperty(propertyName: "Skills"), name: "Name")
                .ShouldBe(expected: ["Block plane", "Japanese saw"]);
        JsonElement sections = library.GetProperty(propertyName: "CustomSections");
        sections[0].GetProperty(propertyName: "Items").GetArrayLength().ShouldBe(expected: 0);
        TextsOf(list: sections[1].GetProperty(propertyName: "Items"), name: "Title")
                .ShouldBe(expected: ["Toy collection", "Repair evening host"]);
    }

    private static void AddContact(UserLibrary library, ItemSeed seed, ContactType type, string value)
    {
        string? label = type is ContactType.Other ? "Blog" : null;
        library.Add(
                seed: seed,
                values: ContactValues.Check(type: type, value: value, label: label).Values.ShouldNotBeNull());
    }

    private static void AddJob(UserLibrary library, ItemSeed job, string company, ItemSeed role)
    {
        library.AddJob(
                jobSeed: job,
                jobValues: JobValues.Check(company: company, description: null).Values.ShouldNotBeNull(),
                roleSeed: role,
                roleValues: RoleNamed(title: "Engineer"));
    }

    private static RoleValues RoleNamed(string title)
    {
        return RoleValues.Check(title: title, start: "2020", end: null, location: null).Values.ShouldNotBeNull();
    }

    private static BulletValues BulletOf(params TextRun[] runs)
    {
        return BulletValues.Check(runs: runs).Values.ShouldNotBeNull();
    }

    private static object JobOf(string? company)
    {
        return InMemoryLibraryStore.Dto(name: "JobValuesDto", values: [company, "Makes things"]);
    }

    private static object RoleOf(string? title, string? start)
    {
        return InMemoryLibraryStore.Dto(name: "RoleValuesDto", values: [title, start, "2021", "Madrid"]);
    }

    private static Task<JsonElement> AddJobAsync(ResumeApiFactory host)
    {
        return AddJobAsync(host: host, libraryId: _accountId);
    }

    private static Task<JsonElement> AddJobAsync(ResumeApiFactory host, Guid libraryId)
    {
        return AddJobAsync(
                host: host,
                libraryId: libraryId,
                job: JobOf(company: "Example Ltd"),
                role: RoleOf(title: "Engineer", start: "2020"));
    }

    private static Task<JsonElement> AddJobAsync(ResumeApiFactory host, Guid libraryId, object job, object role)
    {
        return InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: "IJobService.AddAsync",
                arguments: [_accountId, libraryId, job, role]);
    }

    private static async Task<JsonElement> ReadAsync(ResumeApiFactory host)
    {
        return InMemoryLibraryStore.DoneItemOf(answer: await InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: "ILibraryService.ReadAsync",
                arguments: [_accountId]));
    }

    /// <summary>Calls a use case that answers an item.</summary>
    private static async Task<JsonElement> DoneAsync(
            ResumeApiFactory host,
            string useCase,
            params object?[] arguments)
    {
        return InMemoryLibraryStore.DoneItemOf(answer: await InMemoryLibraryStore.AskAsync(
                host: host,
                useCase: useCase,
                arguments: [_accountId, .. arguments]));
    }

    private static object RunOf(string text)
    {
        return InMemoryLibraryStore.Runs(runs: InMemoryLibraryStore.Dto(
                name: "TextRunDto",
                values: [text, false, null]));
    }

    private static Guid IdOf(JsonElement item)
    {
        return item.GetProperty(propertyName: "Id").GetGuid();
    }

    /// <summary>Gives how many hours after the start of the test an item was made.</summary>
    private static double HoursOf(JsonElement item)
    {
        DateTimeOffset createdAt = item.GetProperty(propertyName: "CreatedAt").GetDateTimeOffset();
        return (createdAt - InMemoryLibraryStore.Now).TotalHours;
    }

    private static string? Text(JsonElement element, string name)
    {
        return element.GetProperty(propertyName: name).GetString();
    }

    private static string?[] TextsOf(JsonElement list, string name)
    {
        return [.. list.EnumerateArray().Select(selector: element => Text(element: element, name: name))];
    }

    private static string[] RunsOf(JsonElement bullet)
    {
        return
        [
            .. bullet.GetProperty(propertyName: "Runs").EnumerateArray().Select(selector: run =>
                    $"{run.GetProperty(propertyName: "Text")} {run.GetProperty(propertyName: "IsBold")} "
                            + $"{run.GetProperty(propertyName: "Link")}"),
        ];
    }

    private static Guid[] IdsOf(JsonElement job)
    {
        return
        [
            job.GetProperty(propertyName: "Id").GetGuid(),
            .. job.GetProperty(propertyName: "Roles")
                    .EnumerateArray()
                    .Select(selector: role => role.GetProperty(propertyName: "Id").GetGuid()),
        ];
    }

    private static DateTimeOffset TimeOf(Guid id)
    {
        byte[] bytes = id.ToByteArray(bigEndian: true);
        long milliseconds = bytes[..6].Aggregate(seed: 0L, func: (sum, value) => (sum << 8) | value);
        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds: milliseconds);
    }
}
