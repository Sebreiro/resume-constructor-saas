using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Hosting;

/// <summary>
/// Proofs of what keeps a test host cheap, because a test run makes more than a thousand hosts in one process. A host
/// builds its routes once, and it leaves the memory when its factory is disposed: a timer or a watch of files that
/// outlives its host keeps the whole host, and then every test costs more than the one before it. The proofs count and
/// measure no time.
/// </summary>
public sealed class HostCostTests
{
    /// <summary>
    /// A host builds a route once from its start to the answers of several requests, also of one that needs a session.
    /// Each build of a route compiles the code that reads its request, which is most of what a host costs.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_RouteOfTheHost_IsBuiltOnce()
    {
        int builds = 0;
        await using var factory = new ResumeApiFactory(testServices: services => MappedRoutes.AddTo(
                services: services,
                map: endpoints => endpoints.MapGet(pattern: CountedRoute, handler: () => TypedResults.NoContent())
                        .Add(convention: _ => Interlocked.Increment(location: ref builds))));
        using HttpClient client = factory.CreateClient();

        HttpStatusCode counted = await AnswerOfAsync(client: client, address: CountedRoute);
        HttpStatusCode library = await AnswerOfAsync(client: client, address: ApiRoutes.Library);

        counted.ShouldBe(expected: HttpStatusCode.NoContent);
        library.ShouldBe(expected: HttpStatusCode.Unauthorized);
        builds.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Development hosts that signed a user in, stored a library and read it are gone after they are disposed: a
    /// collection finds none of them.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Dispose_HostsThatServedALibrary_LeaveTheMemory()
    {
        IReadOnlyList<WeakReference> hosts = await RunHostsAsync(run: ServeALibraryAsync);

        (await CountTheLivingAsync(hosts: hosts)).ShouldBe(expected: 0, customMessage: WhatToLookFor);
    }

    /// <summary>
    /// Hosts outside Development, whose identity provider cannot be reached, are gone after they are disposed too.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Dispose_HostsOutsideDevelopment_LeaveTheMemory()
    {
        IReadOnlyList<WeakReference> hosts = await RunHostsAsync(run: AnswerOutsideDevelopmentAsync);

        (await CountTheLivingAsync(hosts: hosts)).ShouldBe(expected: 0, customMessage: WhatToLookFor);
    }

    private const string CountedRoute = "/counted-by-the-test";
    private const int CountedHosts = 3;
    private const string Email = "ada.lovelace@example.test";

    private const string WhatToLookFor =
            "A disposed host is still in memory. Look for a timer, a watch of files or a static list that the host "
                    + "made and does not end. \"What one host costs\" in docs/testing.md names those found so far.";

    private static readonly TimeSpan _longestWait = TimeSpan.FromSeconds(seconds: 60);
    private static readonly TimeSpan _betweenLooks = TimeSpan.FromMilliseconds(milliseconds: 200);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>
    /// Runs one host that is not counted and then the counted ones. What a library makes once for the process, such as
    /// the timer of the connection pools, is made by the first host that needs it and may keep that one.
    /// </summary>
    private static async Task<IReadOnlyList<WeakReference>> RunHostsAsync(Func<Task<WeakReference>> run)
    {
        await run();
        List<WeakReference> hosts = [];
        for (int host = 0; host < CountedHosts; host++)
        {
            hosts.Add(item: await run());
        }

        return hosts;
    }

    [MethodImpl(methodImplOptions: MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> ServeALibraryAsync()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        library.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return new WeakReference(target: factory.Services);
    }

    [MethodImpl(methodImplOptions: MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> AnswerOutsideDevelopmentAsync()
    {
        await using var factory = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = factory.CreateClient();
        HttpStatusCode status = await AnswerOfAsync(client: client, address: ApiRoutes.ServiceStatus);
        status.ShouldBe(expected: HttpStatusCode.OK);
        return new WeakReference(target: factory.Services);
    }

    private static async Task<HttpStatusCode> AnswerOfAsync(HttpClient client, string address)
    {
        using HttpResponseMessage answer = await client.GetAsync(requestUri: address, cancellationToken: Token);
        return answer.StatusCode;
    }

    /// <summary>
    /// Collects until no host is left, or until the longest wait is over: work that a host began right before its end
    /// may hold it for a moment.
    /// </summary>
    private static async Task<int> CountTheLivingAsync(IReadOnlyList<WeakReference> hosts)
    {
        using var bound = new CancellationTokenSource(delay: _longestWait);
        while (true)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            int living = hosts.Count(predicate: host => host.IsAlive);
            if (living == 0 || bound.IsCancellationRequested)
            {
                return living;
            }

            await Task.Delay(delay: _betweenLooks, cancellationToken: Token);
        }
    }
}
