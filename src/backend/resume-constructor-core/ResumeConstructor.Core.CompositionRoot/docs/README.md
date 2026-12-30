# ResumeConstructor.Core.CompositionRoot

## Responsibility

The only host of the backend. `Program.cs` builds the web application, calls each layer's registration method in
order, writes the startup log line and runs. It owns the configuration files, `appsettings.json` for every
environment and `appsettings.Development.json` for the Development environment only, and the launch profile, which
starts the API on `http://localhost:5080` in the Development environment.

## Allowed dependencies

- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.Application`
- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL`
- `ResumeConstructor.Core.DAL.Abstractions`

It is the one project that references every layer. A new product project joins this list in the change that
creates it.

## Rules

- It holds no product logic: only hosting, configuration and the order of the registrations.
- It is the only production project that may resolve services from `IServiceProvider`; the layer ban list is not
  applied to it.
- Its log messages are source-generated in `Hosting/HostingLog` with fixed event ids.
- A setting has one home: `appsettings.json` when it holds in every environment, `appsettings.Development.json`
  when it is a default of the local run only, or an environment variable in deployment. Secrets are never
  committed.
- The setting `Database:Path` names the database file. It has a default in the Development environment only, in
  `appsettings.Development.json`: `../../../../.local/data/resume-constructor.db`. From the project folder, the
  content root of `dotnet run`, that is the file `.local/data/resume-constructor.db` under the repository root, a
  folder that git skips. The environment variable `Database__Path` overrides it. A relative path is resolved
  against the content root, not against the folder the process was started in, and a missing folder is made.
- In every other environment the setting has no default, so no environment gets a database file at a place nobody
  chose. A value that is missing, empty or only white space fails the start before the host is built: the error
  names the setting, and the process ends with an exit code other than zero. `DatabaseStartupTests` and
  `HostProcessTests` in the integration tests prove the default of Development, the empty value and the failed
  start in Production.
- When the database file cannot be made or opened, the host does not start: the process ends with an exit code
  other than zero, after one error line of the data access layer (event id 2000) that holds the full path of the
  file. The host and the runtime add lines of their own about the failed start. No HTTP response holds the path.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
