# ResumeConstructor.Core.CompositionRoot

## Responsibility

The only host of the backend. `Program.cs` builds the web application, calls each layer's registration method in
order, writes the startup log line and runs. It owns the configuration files (`appsettings.json`) and the launch
profile, which starts the API on `http://localhost:5080`.

## Allowed dependencies

- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- every other product project, once it exists: it is the one project that references every layer

## Rules

- It holds no product logic: only hosting, configuration and the order of the registrations.
- It is the only production project that may resolve services from `IServiceProvider`; the layer ban list is not
  applied to it.
- Its log messages are source-generated in `Hosting/HostingLog` with fixed event ids.
- A setting has one home, `appsettings.json` or an environment variable in deployment. Secrets are never committed.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
