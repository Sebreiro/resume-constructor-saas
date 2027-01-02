using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// The port of the resumes of a test host, and the way of a test to the use cases behind which it stands. It keeps the
/// changes of each resume and no objects: for every call it makes the resume again, by running the kept changes in
/// turn. So a change that is not the same at each run, such as one that makes an id of its own, shows as another resume
/// at the next read. It knows only the accounts and the library items a test gave it.
/// <para>
/// The test project does not reference the application layer, so the use cases and their DTOs are reached by their
/// names, and an answer is read as JSON.
/// </para>
/// </summary>
internal sealed class InMemoryResumeStore : IResumeStore
{
    /// <inheritdoc />
    public Task<IReadOnlyList<Resume>?> ListAsync(Guid accountId, CancellationToken cancellationToken)
    {
        Calls++;
        IReadOnlyList<Resume>? resumes = _resumes.ContainsKey(key: accountId)
                ?
                [
                    .. LiveOf(accountId: accountId)
                            .Select(selector: stored => stored.Resume)
                            .OrderByDescending(keySelector: resume => resume.CreatedAt)
                            .ThenByDescending(keySelector: resume => resume.Id),
                ]
                : null;
        return Task.FromResult(result: resumes);
    }

    /// <inheritdoc />
    public Task<StoredResume?> ReadAsync(Guid accountId, Guid resumeId, CancellationToken cancellationToken)
    {
        Calls++;
        StoredResume? stored = _resumes.ContainsKey(key: accountId)
                ? LiveOf(accountId: accountId).SingleOrDefault(predicate: live => live.Resume.Id == resumeId)
                : null;
        return Task.FromResult(result: stored);
    }

    /// <inheritdoc />
    public Task<ResumeStoreResult?> CreateAsync(
            Guid accountId,
            Func<int, DateTimeOffset, ResumeChangeResult> create,
            CancellationToken cancellationToken)
    {
        Calls++;
        LastAction = ChangeAction.ResumeCreated;
        if (!_resumes.TryGetValue(key: accountId, value: out List<KeptResume>? resumes))
        {
            return Task.FromResult<ResumeStoreResult?>(result: null);
        }

        int count = LiveOf(accountId: accountId).Count;
        ResumeChangeResult result = RunAsTold(run: now => create(count, now), moment: out DateTimeOffset savedAt);
        if (result.Outcome is not ResumeChangeOutcome.Done)
        {
            return Refuse(outcome: result.Outcome);
        }

        var kept = new KeptResume(create: () => create(count, savedAt));
        resumes.Add(item: kept);
        return Store(accountId: accountId, kept: kept);
    }

    /// <inheritdoc />
    public Task<ResumeStoreResult?> ChangeAsync(
            Guid accountId,
            Guid resumeId,
            ChangeAction action,
            Func<UserResume, DateTimeOffset, ResumeChangeResult> change,
            CancellationToken cancellationToken)
    {
        Calls++;
        LastAction = action;
        if (!_resumes.TryGetValue(key: accountId, value: out List<KeptResume>? resumes))
        {
            return Task.FromResult<ResumeStoreResult?>(result: null);
        }

        KeptResume? kept = resumes.SingleOrDefault(predicate: resume =>
                StoredOf(accountId: accountId, kept: resume).Resume is { DeletedAt: null } live
                        && live.Id == resumeId);
        if (kept is null)
        {
            return Refuse(outcome: ResumeChangeOutcome.NotFound);
        }

        ResumeChangeResult result = RunAsTold(
                run: now => change(ResumeOf(accountId: accountId, kept: kept), now),
                moment: out DateTimeOffset savedAt);
        if (result.Outcome is not ResumeChangeOutcome.Done)
        {
            return Refuse(outcome: result.Outcome);
        }

        if (result.HasChanged)
        {
            kept.Changes.Add(item: resume => change(resume, savedAt));
        }

        return Store(accountId: accountId, kept: kept);
    }

    /// <summary>The time at which the clock of every host of <see cref="CreateHost"/> starts.</summary>
    internal static readonly DateTimeOffset Now = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            offset: TimeSpan.Zero);

    /// <summary>How far the clock moves between the two runs of a change that is beaten.</summary>
    internal static readonly TimeSpan BeatenFor = TimeSpan.FromSeconds(seconds: 1);

    /// <summary>Initializes a new instance of the <see cref="InMemoryResumeStore"/> class.</summary>
    /// <param name="accountIds">The ids of the accounts that exist, each without a resume and a library item.</param>
    internal InMemoryResumeStore(params Guid[] accountIds)
    {
        _resumes = accountIds.ToDictionary(
                keySelector: accountId => accountId,
                elementSelector: _ => new List<KeptResume>());
    }

    /// <summary>Gets the clock of every host of <see cref="CreateHost"/>.</summary>
    internal TestClock Clock { get; } = new(now: Now);

    /// <summary>Gets how often the port was asked, for a read or for a change.</summary>
    internal int Calls { get; private set; }

    /// <summary>Gets the action of the last change that was asked for, or nothing before the first one.</summary>
    internal ChangeAction? LastAction { get; private set; }

    /// <summary>
    /// Gets what each run of the last change made, in the order of the runs: the id of the resume, and after it the id
    /// of every row the run added. A run that made no resume has no id.
    /// </summary>
    internal IReadOnlyList<Guid[]> LastRuns => _lastRuns;

    /// <summary>
    /// Gets or sets a value indicating whether each change is run twice, as the port of the product does after another
    /// save came in between. The clock moves between the runs by <see cref="BeatenFor"/>, and only the second run is
    /// kept.
    /// </summary>
    internal bool IsBeatenOnce { get; set; }

    /// <summary>Calls a use case of the host and expects that it answers.</summary>
    /// <param name="host">The host.</param>
    /// <param name="useCase">The method of the port, such as <c>CreateAsync</c>.</param>
    /// <param name="arguments">The arguments in their order, without the token that cancels the call.</param>
    /// <returns>A task whose result is the answer, with each enum by its name.</returns>
    internal static async Task<JsonElement> AskAsync(
            ResumeApiFactory host,
            string useCase,
            params object?[] arguments)
    {
        Type port = TypeOf(assembly: PortAssembly, name: "IResumeService");
        MethodInfo method = port.GetMethod(name: useCase)
                .ShouldNotBeNull(customMessage: $"There is no use case {useCase}.");
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        object? running = method.Invoke(
                obj: scope.ServiceProvider.GetRequiredService(serviceType: port),
                parameters: [.. arguments, TestContext.Current.CancellationToken]);
        Task task = running.ShouldBeAssignableTo<Task>().ShouldNotBeNull();
        await task;
        object? result = task.GetType().GetProperty(name: "Result").ShouldNotBeNull().GetValue(obj: task);
        return JsonSerializer.SerializeToElement(value: result.ShouldNotBeNull(), options: _json);
    }

    /// <summary>Makes the list of places that the order of the sections takes.</summary>
    /// <param name="places">
    /// The places, each with its fixed section by name or number and the id of its own one; or nothing in place of one.
    /// </param>
    /// <returns>The list.</returns>
    internal static object Places(params (string? Section, Guid? ItemId)?[] places)
    {
        Type type = TypeOf(assembly: PortAssembly, name: "SectionPlaceDto");
        Type section = TypeOf(assembly: PortAssembly, name: "FixedSection");
        ConstructorInfo constructor = type.GetConstructors().ShouldHaveSingleItem();
        object?[] made =
        [
            .. places.Select(selector: place => place is null
                    ? null
                    : constructor.Invoke(parameters:
                    [
                        place.Value.Section is string name ? Enum.Parse(enumType: section, value: name) : null,
                        place.Value.ItemId,
                    ])),
        ];
        var list = Array.CreateInstance(elementType: type, length: made.Length);
        made.CopyTo(array: list, index: 0);
        return list;
    }

    /// <summary>Gives an account the items of its library, in place of the ones it had.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="items">The items.</param>
    internal void GiveLibrary(Guid accountId, params OutlineItem[] items)
    {
        _outlines[accountId] = items;
    }

    /// <summary>
    /// Starts a host with this store behind the use cases of the resumes, and with its clock. It adds the class of the
    /// use cases too, which it finds by its name in the application assembly.
    /// </summary>
    /// <returns>The host, which the test disposes.</returns>
    internal ResumeApiFactory CreateHost()
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<IResumeStore>(implementationInstance: this);
            services.AddSingleton<TimeProvider>(implementationInstance: Clock);
            services.AddScoped(
                    serviceType: TypeOf(assembly: PortAssembly, name: "IResumeService"),
                    implementationType: TypeOf(assembly: ApplicationAssembly, name: "ResumeService"));
        });
    }

    private const string ApplicationAssembly = "ResumeConstructor.Core.Application";
    private const string PortAssembly = "ResumeConstructor.Core.Application.Abstractions";

    private static readonly JsonSerializerOptions _json = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly List<Guid[]> _lastRuns = [];
    private readonly Dictionary<Guid, IReadOnlyList<OutlineItem>> _outlines = [];
    private readonly Dictionary<Guid, List<KeptResume>> _resumes;

    private static Type TypeOf(string assembly, string name)
    {
        return Assembly.Load(assemblyString: assembly)
                .GetType(name: $"{assembly}.Resumes.{name}", throwOnError: false)
                .ShouldNotBeNull(customMessage: $"There is no type {name}.");
    }

    private static Task<ResumeStoreResult?> Refuse(ResumeChangeOutcome outcome)
    {
        return Task.FromResult<ResumeStoreResult?>(result: new ResumeStoreResult(outcome: outcome, stored: null));
    }

    private static Guid[] IdsOf(ResumeChangeResult result)
    {
        return result.Resume is UserResume resume
                ?
                [
                    resume.Resume.Id,
                    .. resume.AddedItems.Select(selector: row => row.Id),
                    .. resume.AddedSections.Select(selector: row => row.Id),
                ]
                : [];
    }

    private ResumeChangeResult RunAsTold(Func<DateTimeOffset, ResumeChangeResult> run, out DateTimeOffset moment)
    {
        _lastRuns.Clear();
        if (IsBeatenOnce)
        {
            _lastRuns.Add(item: IdsOf(result: run(Clock.GetUtcNow())));
            Clock.Advance(by: BeatenFor);
        }

        moment = Clock.GetUtcNow();
        ResumeChangeResult result = run(moment);
        _lastRuns.Add(item: IdsOf(result: result));
        return result;
    }

    private Task<ResumeStoreResult?> Store(Guid accountId, KeptResume kept)
    {
        return Task.FromResult<ResumeStoreResult?>(result: new ResumeStoreResult(
                outcome: ResumeChangeOutcome.Done,
                stored: StoredOf(accountId: accountId, kept: kept)));
    }

    private IReadOnlyList<StoredResume> LiveOf(Guid accountId)
    {
        return
        [
            .. _resumes[accountId]
                    .Select(selector: kept => StoredOf(accountId: accountId, kept: kept))
                    .Where(predicate: stored => stored.Resume.DeletedAt is null),
        ];
    }

    private StoredResume StoredOf(Guid accountId, KeptResume kept)
    {
        UserResume resume = ResumeOf(accountId: accountId, kept: kept);
        return new StoredResume(
                resume: resume.Resume,
                items: resume.Items,
                sections: resume.Sections,
                revision: 1 + kept.Changes.Count);
    }

    private UserResume ResumeOf(Guid accountId, KeptResume kept)
    {
        var resume = new UserResume(
                accountId: accountId,
                resume: kept.Create().Resume.ShouldNotBeNull().Resume,
                items: [],
                sections: [],
                outline: _outlines.GetValueOrDefault(key: accountId, defaultValue: []));
        foreach (Func<UserResume, ResumeChangeResult> change in kept.Changes)
        {
            change(resume).Outcome.ShouldBe(expected: ResumeChangeOutcome.Done);
        }

        return resume;
    }

    /// <summary>A resume as this store keeps it: how it was made, and every change that changed it since.</summary>
    private sealed class KeptResume
    {
        internal KeptResume(Func<ResumeChangeResult> create)
        {
            Create = create;
        }

        internal Func<ResumeChangeResult> Create { get; }

        internal List<Func<UserResume, ResumeChangeResult>> Changes { get; } = [];
    }
}
