# Backend build policy files

These files are inputs of the compiler, not notes. [Directory.Build.targets](../Directory.Build.targets) attaches
them to the projects they apply to, and the banned-API analyzer reports each use as `RS0030`.

| File | Applies to | What it bans |
|------|------------|--------------|
| [BannedSymbols.txt](BannedSymbols.txt) | Every project | Reading the clock without `TimeProvider`, `Console`, `Thread.Sleep`, blocking on a task, constructing `HttpClient` |
| [BannedSymbols.Layers.txt](BannedSymbols.Layers.txt) | Every production project other than CompositionRoot | Resolving services from `IServiceProvider`, a scope or `ActivatorUtilities` |
| [BannedSymbols.Tests.txt](BannedSymbols.Tests.txt) | Test projects | `Xunit.Assert`, and hosting the application other than through `ResumeApiFactory` |

Test projects get the first list as well, so a test reads time and waits the same way production code does. The
one exemption is the entry point that xUnit v3 generates into `obj/`, which blocks on the runner's task; it is
scoped in [.editorconfig](../.editorconfig).

To ban another API, add a line to the list whose scope fits. Do not remove a line to make a build pass: change the
code, or record an exemption at the site as [code style](../../docs/code-style.md#exemptions) describes.
