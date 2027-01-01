using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// The library port of a test host, and the way of a test to the use cases behind which it stands. It keeps the
/// changes of each account and no objects: for every call it makes the library again from an empty one, by running
/// the kept changes in turn. So a change that is not the same at each run, such as one that makes an id of its own,
/// shows as another library at the next read. It knows only the accounts a test gave it.
/// <para>
/// The test project does not reference the application layer, so the use cases and their DTOs are reached by their
/// names, and an answer is read as JSON.
/// </para>
/// </summary>
internal sealed class InMemoryLibraryStore : ILibraryStore
{
    /// <inheritdoc />
    public Task<UserLibrary?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(result: _changes.ContainsKey(key: accountId) ? LibraryOf(accountId: accountId) : null);
    }

    /// <inheritdoc />
    public Task<LibraryChangeResult?> ChangeAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, DateTimeOffset, LibraryChangeResult> change,
            CancellationToken cancellationToken)
    {
        Calls++;
        LastAction = action;
        if (!_changes.TryGetValue(key: accountId, value: out List<Func<UserLibrary, LibraryChangeResult>>? changes))
        {
            return Task.FromResult<LibraryChangeResult?>(result: null);
        }

        DateTimeOffset now = _clock.GetUtcNow();
        if (IsBeatenOnce)
        {
            change(LibraryOf(accountId: accountId), now);
        }

        LibraryChangeResult result = change(LibraryOf(accountId: accountId), now);
        if (result.HasChanged)
        {
            changes.Add(item: library => change(library, now));
        }

        return Task.FromResult<LibraryChangeResult?>(result: result);
    }

    /// <summary>The time of every host of <see cref="CreateHost"/>.</summary>
    internal static readonly DateTimeOffset Now = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            offset: TimeSpan.Zero);

    /// <summary>Initializes a new instance of the <see cref="InMemoryLibraryStore"/> class.</summary>
    /// <param name="accountIds">The ids of the accounts that exist, each with an empty library.</param>
    internal InMemoryLibraryStore(params Guid[] accountIds)
    {
        _changes = accountIds.ToDictionary(
                keySelector: accountId => accountId,
                elementSelector: _ => new List<Func<UserLibrary, LibraryChangeResult>>());
    }

    /// <summary>Gets how often the port was asked, for a read or for a change.</summary>
    internal int Calls { get; private set; }

    /// <summary>Gets the action of the last change that was asked for, or nothing before the first one.</summary>
    internal ChangeAction? LastAction { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether each change is run twice, the first time on a library that is
    /// thrown away, as the port of the product does after another save came in between.
    /// </summary>
    internal bool IsBeatenOnce { get; set; }

    /// <summary>Calls a use case of the host and expects that it answers.</summary>
    /// <param name="host">The host.</param>
    /// <param name="useCase">The port and the method, such as <c>IJobService.AddAsync</c>.</param>
    /// <param name="arguments">The arguments in their order, without the token that cancels the call.</param>
    /// <returns>A task whose result is the answer, with each enum by its name.</returns>
    internal static async Task<JsonElement> AskAsync(
            ResumeApiFactory host,
            string useCase,
            params object?[] arguments)
    {
        string[] names = useCase.Split(separator: '.');
        Type port = TypeOf(assembly: PortAssembly, name: $"{PortAssembly}.{Feature}.{names[0]}");
        MethodInfo method = port.GetMethod(name: names[1])
                .ShouldNotBeNull(customMessage: $"There is no use case {useCase}.");
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        object service = scope.ServiceProvider.GetRequiredService(serviceType: port);
        object? running = method.Invoke(
                obj: service,
                parameters: [.. arguments, TestContext.Current.CancellationToken]);
        Task task = running.ShouldBeAssignableTo<Task>().ShouldNotBeNull();
        await task;
        object? result = task.GetType().GetProperty(name: ResultName).ShouldNotBeNull().GetValue(obj: task);
        return JsonSerializer.SerializeToElement(value: result.ShouldNotBeNull(), options: _json);
    }

    /// <summary>Makes a DTO that a use case takes.</summary>
    /// <param name="name">The name of its type, such as <c>JobValuesDto</c>.</param>
    /// <param name="values">The values of its constructor in their order; an enum is given by its name.</param>
    /// <returns>The DTO.</returns>
    internal static object Dto(string name, params object?[] values)
    {
        ConstructorInfo constructor = TypeOf(assembly: PortAssembly, name: $"{PortAssembly}.{Feature}.{name}")
                .GetConstructors()
                .ShouldHaveSingleItem();
        ParameterInfo[] parameters = constructor.GetParameters();
        object?[] arguments =
        [
            .. values.Select(selector: (value, index) =>
                    value is string text && parameters[index].ParameterType.IsEnum
                            ? Enum.Parse(enumType: parameters[index].ParameterType, value: text)
                            : value),
        ];
        return constructor.Invoke(parameters: arguments);
    }

    /// <summary>Makes the list of runs that the use cases of a bullet take.</summary>
    /// <param name="runs">The runs, each made with <see cref="Dto"/> or nothing.</param>
    /// <returns>The list.</returns>
    internal static object Runs(params object?[] runs)
    {
        Type run = TypeOf(assembly: PortAssembly, name: $"{PortAssembly}.{Feature}.TextRunDto");
        var list = Array.CreateInstance(elementType: run, length: runs.Length);
        runs.CopyTo(array: list, index: 0);
        return list;
    }

    /// <summary>Expects that a use case ended with an outcome that is no list of broken rules.</summary>
    /// <param name="answer">The answer of the use case.</param>
    /// <param name="outcome">The name of the outcome.</param>
    internal static void ShouldEnd(JsonElement answer, string outcome)
    {
        answer.GetProperty(propertyName: "Outcome").GetString().ShouldBe(expected: outcome);
        answer.GetProperty(propertyName: "Errors").GetArrayLength().ShouldBe(expected: 0);
        bool isDone = string.Equals(a: outcome, b: Done, comparisonType: StringComparison.Ordinal);
        if (!isDone)
        {
            ItemOf(answer: answer).ValueKind.ShouldBe(expected: JsonValueKind.Null);
        }
    }

    /// <summary>Expects that a use case was done and answered an item.</summary>
    /// <param name="answer">The answer of the use case.</param>
    /// <returns>The item.</returns>
    internal static JsonElement DoneItemOf(JsonElement answer)
    {
        ShouldEnd(answer: answer, outcome: Done);
        JsonElement item = ItemOf(answer: answer);
        item.ValueKind.ShouldBe(expected: JsonValueKind.Object);
        return item;
    }

    /// <summary>Expects that a use case refused values.</summary>
    /// <param name="answer">The answer of the use case.</param>
    /// <param name="errors">The broken rules in their order, each as its path, its kind and its limit.</param>
    internal static void ShouldRefuse(JsonElement answer, params string[] errors)
    {
        answer.GetProperty(propertyName: "Outcome").GetString().ShouldBe(expected: "Invalid");
        ItemOf(answer: answer).ValueKind.ShouldBe(expected: JsonValueKind.Null);
        string[] found =
        [
            .. answer.GetProperty(propertyName: "Errors").EnumerateArray().Select(selector: error =>
                    $"{error.GetProperty(propertyName: "Path")} {error.GetProperty(propertyName: "Kind")} "
                            + $"{error.GetProperty(propertyName: "Limit")}"),
        ];
        found.Select(selector: error => error.TrimEnd()).ShouldBe(expected: errors);
    }

    /// <summary>
    /// Starts a host with the use cases of the library, this store behind them and a clock that stands at
    /// <see cref="Now"/>.
    /// </summary>
    /// <param name="testServices">More services of the test, or none.</param>
    /// <returns>The host, which the test disposes.</returns>
    internal ResumeApiFactory CreateHost(Action<IServiceCollection>? testServices = null)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            TypeOf(assembly: UseCaseAssembly, name: $"{UseCaseAssembly}.{Feature}.LibraryRegistration")
                    .GetMethod(name: "AddLibrary", bindingAttr: BindingFlags.Static | BindingFlags.NonPublic)
                    .ShouldNotBeNull()
                    .Invoke(obj: null, parameters: [services]);
            services.AddSingleton<ILibraryStore>(implementationInstance: this);
            services.AddSingleton<TimeProvider>(implementationInstance: _clock);
            testServices?.Invoke(obj: services);
        });
    }

    private const string UseCaseAssembly = "ResumeConstructor.Core.Application";
    private const string PortAssembly = "ResumeConstructor.Core.Application.Abstractions";
    private const string Feature = "Library";
    private const string ResultName = "Result";
    private const string Done = "Done";

    private static readonly JsonSerializerOptions _json = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly TestClock _clock = new(now: Now);
    private readonly Dictionary<Guid, List<Func<UserLibrary, LibraryChangeResult>>> _changes;

    private static Type TypeOf(string assembly, string name)
    {
        return Assembly.Load(assemblyString: assembly)
                .GetType(name: name, throwOnError: false)
                .ShouldNotBeNull(customMessage: $"There is no type {name}.");
    }

    private static JsonElement ItemOf(JsonElement answer)
    {
        return answer.GetProperty(propertyName: "Item");
    }

    private UserLibrary LibraryOf(Guid accountId)
    {
        var library = new UserLibrary(accountId: accountId, profile: null, items: []);
        foreach (Func<UserLibrary, LibraryChangeResult> change in _changes[accountId])
        {
            change(library).Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        }

        return library;
    }
}
