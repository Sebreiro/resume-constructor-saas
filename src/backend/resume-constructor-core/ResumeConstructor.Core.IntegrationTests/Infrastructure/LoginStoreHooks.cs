using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The steps a test runs inside the login port of its host, <see cref="HookedLoginStore"/>. A step runs once: the
/// first call after the test set it takes it, and every later call goes on without one. Without a step the port
/// behaves as the product's own.
/// </summary>
internal sealed class LoginStoreHooks
{
    /// <summary>Sets the step that runs after an account was looked up by its link, before the answer.</summary>
    internal Func<Task>? AfterFind
    {
        set { _ = Interlocked.Exchange(location1: ref _afterFind, value: value); }
    }

    /// <summary>Sets the step that runs before a link is stored.</summary>
    internal Func<Task>? BeforeAdd
    {
        set { _ = Interlocked.Exchange(location1: ref _beforeAdd, value: value); }
    }

    /// <summary>Takes and runs the step after a look-up.</summary>
    /// <returns>A task that completes when the step has run, at once without a step.</returns>
    internal Task AfterFindAsync()
    {
        return Interlocked.Exchange(location1: ref _afterFind, value: null)?.Invoke() ?? Task.CompletedTask;
    }

    /// <summary>Takes and runs the step before a link is stored.</summary>
    /// <returns>A task that completes when the step has run, at once without a step.</returns>
    internal Task BeforeAddAsync()
    {
        return Interlocked.Exchange(location1: ref _beforeAdd, value: null)?.Invoke() ?? Task.CompletedTask;
    }

    private Func<Task>? _afterFind;
    private Func<Task>? _beforeAdd;
}
