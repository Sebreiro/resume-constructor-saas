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
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs that every route that changes the library leaves its record. They walk over the rows of
/// <see cref="RouteSamples"/> that name an action, and a changing route of the library without one fails. What an
/// entry holds before and after is proved by <see cref="ChangeLogTests"/>.
/// </summary>
public sealed class ChangeLogRouteTests
{
    /// <summary>Gets the routes that change the library.</summary>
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
    /// A changing route, called by the owner of a full library, succeeds and writes exactly one change set, with the
    /// action of its row and the next number, which is the revision of the library after it.
    /// </summary>
    /// <param name="route">The name of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(ChangingRoutes))]
    public async Task EveryChangingLibraryRoute_CalledByItsOwner_WritesExactlyOneChangeSet(string route)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: "ada.lovelace@example.test");
        (ChangeSet[] before, int revisionBefore) = await ReadAsync(factory: factory, accountId: filled.LibraryId);
        RouteSample sample = RouteSamples.Find(route: route);

        LibraryAnswer answer = await sample.SendAsync(client: client, ids: RouteSamples.IdsOf(filled: filled));

        _done.ShouldContain(expected: answer.StatusCode, customMessage: answer.Text);
        (ChangeSet[] after, int revisionAfter) = await ReadAsync(factory: factory, accountId: filled.LibraryId);
        ChangeSet written = after.ExceptBy(
                second: before.Select(selector: change => change.Id),
                keySelector: change => change.Id).ShouldHaveSingleItem();
        written.Action.ShouldBe(expected: sample.Action.ShouldNotBeNull());
        written.Number.ShouldBe(expected: revisionBefore + 1);
        revisionAfter.ShouldBe(expected: revisionBefore + 1);
    }

    /// <summary>
    /// Every mapped route under <c>/api/library</c> that is no read has a row with an action, so the walks over the
    /// record and over the limit call it. The failure names the routes without one and says what to add.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryChangingLibraryRoute_OfTheHost_IsARowWithAnAction()
    {
        await using var factory = new ResumeApiFactory();

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        ChangingRoutes.ShouldNotBeEmpty();
        RouteSamples.ChangesWithoutAnAction(routes: routes).ShouldBeEmpty(
                customMessage: RouteSamples.HowToAddAnAction);
    }

    /// <summary>
    /// The check that finds a changing route without an action is proved on a host of the test, which maps one more
    /// changing route under the address of the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Table_ChangingRouteWithoutAnAction_IsFound()
    {
        await using var factory = new ResumeApiFactory(testServices: services => MappedRoutes.AddTo(
                services: services,
                map: endpoints => endpoints.MapPost(
                        pattern: ForgottenRoute,
                        handler: () => TypedResults.NoContent())));

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        RouteSamples.ChangesWithoutAnAction(routes: routes).ShouldContain(
                expected: $"POST {ForgottenRoute}",
                comparer: StringComparer.Ordinal);
    }

    private const string ForgottenRoute = ApiRoutes.Library + "/forgotten-by-the-test";

    private static readonly HttpStatusCode[] _done = [HttpStatusCode.OK, HttpStatusCode.NoContent];

    private static async Task<(ChangeSet[] Changes, int Revision)> ReadAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        LibraryCounter counter = await context.Set<LibraryCounter>()
                .SingleAsync(cancellationToken: TestContext.Current.CancellationToken);
        ChangeSet[] changes = await context.Set<ChangeSet>()
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
        return (changes, counter.Revision);
    }
}
