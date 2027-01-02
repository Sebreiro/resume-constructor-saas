using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs that every route that changes the library or a resume leaves its record. They walk over the rows of
/// <see cref="RouteSamples"/> that name an action, and a changing route under one of the two addresses without one
/// fails. What an entry holds before and after is proved by <see cref="ChangeLogTests"/>.
/// </summary>
public sealed class ChangeLogRouteTests
{
    /// <summary>Gets the routes that change the library or a resume.</summary>
    public static TheoryData<string> ChangingRoutes
    {
        get
        {
            return
            [
                .. RouteSamples.All.Where(predicate: sample => sample.Action is not null)
                        .Select(selector: sample => sample.ToString()),
            ];
        }
    }

    /// <summary>
    /// A changing route, called by the owner of a full library and a filled resume, succeeds and writes exactly one
    /// change set, with the action of its row, in the scope its row names and with the next number of that scope, which
    /// is the revision of its counter after it. A new resume has no counter before, so its creation has the number 1.
    /// No other counter moves: a change of a resume leaves the counter and the change sets of the library as they were.
    /// </summary>
    /// <param name="route">The name of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(ChangingRoutes))]
    public async Task EveryChangingRoute_CalledByItsOwner_WritesExactlyOneChangeSet(string route)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: "ada.lovelace@example.test");
        Guid libraryId = filled.Library.LibraryId;
        Record before = await ReadAsync(factory: factory, accountId: libraryId);
        RouteSample sample = RouteSamples.Find(route: route);

        LibraryAnswer answer = await sample.SendAsync(client: client, ids: RouteSamples.IdsOf(resume: filled));

        _done.ShouldContain(expected: answer.StatusCode, customMessage: answer.Text);
        answer.IsNoStore.ShouldBeTrue();
        Record after = await ReadAsync(factory: factory, accountId: libraryId);
        ChangeSet written = after.Changes.ExceptBy(
                second: before.Changes.Select(selector: change => change.Id),
                keySelector: change => change.Id).ShouldHaveSingleItem();
        written.Action.ShouldBe(expected: sample.Action.ShouldNotBeNull());
        (written.Scope, written.ScopeId).ShouldBe(expected: (sample.Scope, ScopeIdOf(
                sample: sample,
                filled: filled,
                answer: answer)));
        written.Number.ShouldBe(expected: before.RevisionOf(change: written) + 1);
        after.Revisions.ShouldBe(
                expected: new Dictionary<(ChangeScope Scope, Guid Id), int>(collection: before.Revisions)
                {
                    [(written.Scope, written.ScopeId)] = written.Number,
                },
                ignoreOrder: true);
        if (sample.Scope is not ChangeScope.Library)
        {
            after.ChangesOfTheLibrary.ShouldBe(expected: before.ChangesOfTheLibrary, ignoreOrder: true);
        }
    }

    /// <summary>
    /// Every mapped route of user data that is no read has a row with an action, so the walks over the record and over
    /// the limit call it. The failure names the routes without one and says what to add.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryChangingRoute_OfTheHost_IsARowWithAnAction()
    {
        await using var factory = new ResumeApiFactory();

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        ChangingRoutes.ShouldNotBeEmpty();
        RouteSamples.ChangesWithoutAnAction(routes: routes).ShouldBeEmpty(
                customMessage: RouteSamples.HowToAddAnAction);
    }

    /// <summary>
    /// The check that finds a changing route without an action is proved on a host of the test, which maps one more
    /// changing route: under the address of the library, of the resumes, and of a kind of user data that nobody named.
    /// </summary>
    /// <param name="address">The address the route is under.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(ApiRoutes.Library)]
    [InlineData(ApiRoutes.Resumes)]
    [InlineData("/api/a-later-kind")]
    public async Task Table_ChangingRouteWithoutAnAction_IsFound(string address)
    {
        string forgotten = $"{address}/forgotten-by-the-test";
        await using var factory = new ResumeApiFactory(testServices: services => MappedRoutes.AddTo(
                services: services,
                map: endpoints => endpoints.MapPost(
                        pattern: forgotten,
                        handler: () => TypedResults.NoContent())));

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        RouteSamples.ChangesWithoutAnAction(routes: routes).ShouldContain(
                expected: $"POST {forgotten}",
                comparer: StringComparer.Ordinal);
    }

    private static readonly HttpStatusCode[] _done = [HttpStatusCode.OK, HttpStatusCode.NoContent];

    /// <summary>
    /// Gives the id of the scope that the change of a row belongs to: the library, the resume that the row names, or
    /// for a row without one the resume that the answer shows.
    /// </summary>
    private static Guid ScopeIdOf(RouteSample sample, ResumeFiller.Filled filled, LibraryAnswer answer)
    {
        if (sample.Scope is ChangeScope.Library)
        {
            return filled.Library.LibraryId;
        }

        return sample.Ids.Contains(value: RouteSamples.ResumeId, comparer: StringComparer.Ordinal)
                ? filled.ResumeId
                : answer.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    private static async Task<Record> ReadAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        LibraryCounter library = await context.Set<LibraryCounter>()
                .SingleAsync(cancellationToken: TestContext.Current.CancellationToken);
        ResumeRevision[] resumes = await context.Set<ResumeRevision>()
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
        IChangeCounter[] counters = [library, .. resumes];
        ChangeSet[] changes = await context.Set<ChangeSet>()
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
        return new Record(
                changes: changes,
                revisions: counters.ToDictionary(
                        keySelector: counter => (counter.Scope, counter.ScopeId),
                        elementSelector: counter => counter.Revision));
    }

    /// <summary>The change sets of an account and the revision of each of its counters by its scope.</summary>
    private sealed class Record
    {
        internal Record(
                IReadOnlyList<ChangeSet> changes,
                IReadOnlyDictionary<(ChangeScope Scope, Guid Id), int> revisions)
        {
            Changes = changes;
            Revisions = revisions;
        }

        internal IReadOnlyList<ChangeSet> Changes { get; }

        internal IReadOnlyDictionary<(ChangeScope Scope, Guid Id), int> Revisions { get; }

        internal Guid[] ChangesOfTheLibrary
        {
            get
            {
                return
                [
                    .. Changes.Where(predicate: change => change.Scope is ChangeScope.Library)
                            .Select(selector: change => change.Id),
                ];
            }
        }

        internal int RevisionOf(ChangeSet change)
        {
            return Revisions.GetValueOrDefault(key: (change.Scope, change.ScopeId));
        }
    }
}
