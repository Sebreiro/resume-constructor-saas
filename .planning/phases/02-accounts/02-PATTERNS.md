# Phase 2: Accounts - Pattern Map

**Mapped:** 2026-12-30
**File kinds analyzed:** 45 (29 backend, 16 web app)
**Analogs found:** 38 / 45 (7 kinds have no analog; 6 of the 38 are partial matches, marked below)

Paths are from the repository root. `…/` stands for `src/backend/resume-constructor-core/`, `RC.` for the project
name prefix `ResumeConstructor.Core.`, and `app/` for `src/frontend/user-app/`. Every analog named here is a
tracked file (`git ls-files`). Line ranges were read on `feature/02-accounts` at commit `e51d93c`.

Names that CONTEXT.md leaves to the plan (ports, DTOs, cookie, header, settings, namespaces, the catcher project)
are written here as `<name>` or with the proposal of RESEARCH.md. They are placeholders, not decisions.

## File Classification

### Backend

| # | New/Modified file kind | Role | Data flow | Closest analog | Match |
|---|------------------------|------|-----------|----------------|-------|
| B1 | `…/Directory.Packages.props`, `…/RC.DAL/RC.DAL.csproj`, lock files | config | — | `…/Directory.Packages.props:13-17`, `…/RC.DAL/RC.DAL.csproj:2-6` | exact |
| B2 | New projects `RC.Integration.Abstractions`, `RC.Integration.<name>` (project file, solution entry, `docs/README.md`, registration class) | config + docs | — | `…/RC.DAL.Abstractions/` (abstractions), `…/RC.Application/` (implementation), `…/ResumeConstructor.Core.slnx:2-10` | exact |
| B3 | `…/RC.API.Abstractions/Account/*RequestDto.cs`, `*ResponseDto.cs`, `Problems/FieldErrorResponseDto.cs` | model (contract) | request-response | `…/RC.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs`, `Health/HealthResponseDto.cs` | exact for answers; role-match for requests (no request DTO exists) |
| B4 | `…/RC.API.Abstractions/Problems/ProblemCode.cs`, `FieldErrorCode.cs`, `Account/SessionState.cs` | model (contract enum) | — | `…/RC.API.Abstractions/ServiceStatus/ServiceReadiness.cs` | exact |
| B5 | `…/RC.API.Abstractions/ApiRoutes.cs` (nine constants) | config | — | same file, lines 11-15 | exact |
| B6 | `…/RC.API/Account/*Endpoint.cs` (nine handlers) and their mapping | controller | request-response | `…/RC.API/ServiceStatus/ServiceStatusEndpoint.cs`, `…/RC.API/ApiRegistration.cs:63-66` | partial: a `GET` with no body; no `POST`, no problem answer, no `204` |
| B7 | `…/RC.API/ApiRegistration.cs` (`AddApi`, `UseApi`) | config (pipeline) | request-response | same file, lines 26-34 and 54-73 | exact |
| B8 | `…/RC.API/Protection/` header middleware, limiter policies; `…/RC.API/Account/` cookie events and session writer | middleware | request-response | none in production code | **no analog** |
| B9 | `…/RC.API/OpenApi/OpenApiContract.cs` (two more transformers) | config (contract) | transform | same file, lines 33-38 and 67-83 | exact |
| B10 | Options classes with private setters and start refusals (`SessionOptions`, limits, account rules, mail, catcher) | config | — | none; nearest is the hand-read setting in `…/RC.DAL/DalRegistration.cs:31-35` | **no analog** |
| B11 | `…/RC.Application.Abstractions/Account/` ports, DTOs, result enums | model (port) | request-response | `…/RC.Application.Abstractions/ServiceStatus/IServiceStatusService.cs`, `ServiceState.cs` | exact |
| B12 | `…/RC.Application/Account/*` use cases, `ApplicationRegistration.cs` | service | CRUD | `…/RC.Application/ServiceStatus/ServiceStatusService.cs`, `…/RC.Application/ApplicationRegistration.cs` | role-match (a read; lifetime differs) |
| B13 | `…/RC.Application/Mail/` embedded JSON texts, their reader, the link builder | utility | transform, file-I/O (embedded) | none | **no analog** |
| B14 | `…/RC.Application/Mail/` outbox worker (`BackgroundService`) | service (hosted) | event-driven, batch | `…/RC.DAL/Persistence/DatabaseMigrator.cs` | partial: a start-up step, no loop, no scope, no suppression |
| B15 | `…/RC.DAL.Abstractions/Account/` account port, queue port, DTOs | model (port) | CRUD | `…/RC.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs` | exact |
| B16 | `…/RC.DAL/Accounts/` account adapter on `UserManager`, reset token provider | service (adapter) | CRUD | `…/RC.DAL/Persistence/DatabaseStatusReader.cs` | partial: class shape only; Identity and a scoped context have no analog |
| B17 | `…/RC.DAL/Outbox/` queue adapter | service (adapter) | CRUD, batch | `…/RC.DAL/Persistence/DatabaseStatusReader.cs` | role-match (same factory pattern) |
| B18 | `…/RC.DAL/Accounts/Account.cs`, `AccountConsent.cs`, `…/Outbox/OutboxMessage.cs`, mappings, `Persistence/UtcTicksConverter.cs` | model (entity) | CRUD | none: the context has no entity | **no analog** |
| B19 | `…/RC.DAL/Persistence/ResumeDbContext.cs` | model (context) | CRUD | same file | exact |
| B20 | `…/RC.DAL/Migrations/<stamp>_<Name>.cs`, designer, snapshot | migration | — | `…/RC.DAL/Migrations/20261230150136_Baseline.cs` and its two siblings | exact (scaffolded, never hand-written) |
| B21 | `…/RC.DAL/DalRegistration.cs` | config | — | same file, lines 26-47 | exact |
| B22 | Log message classes of Application, the catcher and API | utility | — | `…/RC.DAL/Persistence/DalLog.cs`, `…/RC.CompositionRoot/Hosting/HostingLog.cs` | exact |
| B23 | Health check of the mail catcher | service | request-response | `…/RC.DAL/Persistence/DatabaseHealthCheck.cs`, `…/RC.DAL/DalRegistration.cs:43-45` | exact (tag differs) |
| B24 | `…/RC.Integration.<name>/` the catcher that writes one file per e-mail | service (adapter) | file-I/O | none; nearest file-system code is `…/RC.DAL/Persistence/DatabaseMigrator.cs:38-49` and `DatabaseFile.cs:25-28` | **no analog** |
| B25 | `…/RC.CompositionRoot/Program.cs`, project file, `appsettings.json`, `appsettings.Development.json`, `docs/README.md` | config | — | same files | exact |
| B26 | `…/RC.ArchitectureTests/Projects/PackageReferenceTests.cs` | test | — | same file, lines 54 and 80-91 | exact |
| B27 | `…/RC.IntegrationTests/Infrastructure/ResumeApiFactory.cs` and a new mail-reading helper | test (harness) | file-I/O | same file; `CapturedLogs.cs`, `ThrowingRoute.cs` for a helper's shape | exact / role-match |
| B28 | `…/RC.IntegrationTests/Account/`, `Protection/`, `Mail/`, `Outbox/`, `Persistence/`, `OpenApi/` new test classes | test | request-response | `ServiceStatus/ServiceStatusEndpointTests.cs`, `Persistence/DatabaseStartupTests.cs`, `Http/ProblemDetailsTests.cs`, `OpenApi/ApiContractTests.cs`, `Persistence/MigrationChainTests.cs` | exact |
| B29 | Decision records 0005, 0006, repository-wide 0004; project `docs/README.md` edits; `code-architecture.md`, `testing.md` | docs | — | `src/backend/docs/decisions/0004-scaffolded-migrations-are-generated-code.md`, `…/RC.Application/docs/README.md` | exact |

### Web app

| # | New/Modified file kind | Role | Data flow | Closest analog | Match |
|---|------------------------|------|-----------|----------------|-------|
| F1 | `app/src/api/transport.ts`, `http-client.ts`, `errors.ts`, `request-display-state.ts` and their tests | utility | request-response | same files | exact |
| F2 | `app/src/api/session-query.ts` (name open) | hook (query options) | request-response | `app/src/api/service-status-query.ts` | exact |
| F3 | `app/src/api/` account calls (eight mutations) | hook (mutation) | request-response | none: the app has no mutation | **no analog** |
| F4 | `app/src/api/mock-scenarios.ts`, `generated-mocks.test.ts`, `mock-worker.ts` | test support | request-response | same files | exact |
| F5 | `app/src/features/account/*-screen.tsx`, `app/src/features/legal/*-screen.tsx`, each `index.ts` | component (page) | request-response | `app/src/features/start/start-screen.tsx`, `app/src/features/start/index.ts` | role-match (a query-driven screen) |
| F6 | Form logic of the account screens: field state, Zod checks, submit, field errors from codes | component / hook | request-response | none: the app has no form | **no analog** |
| F7 | `app/src/shared/ui/` text field, password field, checkbox, form message, text link, with `*.module.css` and `index.ts` | component | — | `app/src/shared/ui/button.tsx`, `page-title.tsx`, `app/src/shared/i18n/language-switcher.tsx:17-42`, `app/src/features/start/start-screen.tsx:112-143` | role-match |
| F8 | `app/src/app/router.tsx` routes and route guards | route | request-response | same file, lines 6-28 | exact for routes; **no analog for guards** |
| F9 | `app/src/app/page-header.tsx` + CSS, new footer, `root-layout.tsx` | component (shell) | request-response | same files | exact |
| F10 | `app/src/app/query-client.ts` (a `401` marks the session stale) | provider | event-driven | same file, lines 7-13 | partial: no cache callback exists |
| F11 | `app/src/shared/i18n/resources.ts`, `locales/<language>/account.json`, `legal.json`, additions to `common.json` | config (texts) | — | same file, lines 1-4 and 31-34; `locales/en/start.json` | exact |
| F12 | Language follows the account (`shared/i18n` and the session) | utility | event-driven | `app/src/shared/i18n/instance.ts:25-31` and `96-99` | role-match |
| F13 | Component tests of screens and parts | test | — | `app/src/features/start/start-screen.test.tsx`, `app/src/shared/ui/button.test.tsx`, `page-title.test.tsx`, `app/src/api/service-status-query.test.ts` | exact |
| F14 | `app/e2e/*.spec.ts` account flows; change of `e2e/language.spec.ts` | test (e2e) | request-response | `app/e2e/app.spec.ts`, `app/e2e/language.spec.ts`, `app/e2e/fixtures.ts` | exact |
| F15 | `app/e2e/` mail helper, `app/playwright.config.ts`, a tooling test of the helper | test (harness) | file-I/O | `app/e2e/database-folder.ts`, `app/playwright.config.ts:12` and `26-30`, `app/tooling/e2e-database-folder.test.ts` | exact |
| F16 | `app/docs/rules.md`, `rule-matrix.md` row F-14, `docs/README.md` | docs | — | `app/docs/rule-matrix.md:58` | exact |

The tooling proofs under `app/proofs/` are not an analog for any file of this phase: the phase adds no frontend
rule (RESEARCH.md, question 11), so it adds no proof folder. The proofs that the existing rules hold still run
against the new files (`check:translations`, the boundaries lint, the literal-text lint).

## Pattern Assignments — Backend

### B1 Package pins

**Analog:** `…/Directory.Packages.props` lines 13-17, `…/RC.DAL/RC.DAL.csproj` lines 2-6.

```xml
  <!-- Persistence: EF Core with its SQLite provider and the design-time services that dotnet-ef loads. -->
  <ItemGroup>
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="[10.0.16]" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="[10.0.16]" />
  </ItemGroup>
```

Copy: one commented `ItemGroup` per purpose, exact pin in square brackets, the version only in the central file and
a bare `<PackageReference Include="…" />` in the project file. The lock files are rewritten by
`dotnet restore ResumeConstructor.Core.slnx --force-evaluate`, never by hand.

### B2 New projects

**Analogs:** `…/RC.DAL.Abstractions/` for `Integration.Abstractions`; `…/RC.Application/` for `Integration.<name>`.

An abstractions project file is empty (`…/RC.DAL.Abstractions/RC.DAL.Abstractions.csproj`, 2 lines):

```xml
<Project Sdk="Microsoft.NET.Sdk">
</Project>
```

An implementation project file (`…/RC.Application/RC.Application.csproj`, lines 1-10) has the framework reference
and references abstractions projects only:

```xml
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\ResumeConstructor.Core.Application.Abstractions\ResumeConstructor.Core.Application.Abstractions.csproj" />
```

Solution entry (`…/ResumeConstructor.Core.slnx` lines 2-10): one `<Project Path="<Folder>/<Folder>.csproj" />`
line, kept in alphabetical order.

`docs/README.md` has exactly three sections, compared with the project file by `ProjectDocumentationTests`.
Template: `…/RC.DAL.Abstractions/docs/README.md` lines 1-22 (abstractions) and `…/RC.Application/docs/README.md`
lines 1-33 (implementation):

```markdown
# ResumeConstructor.Core.Application

## Responsibility
## Allowed dependencies

- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL.Abstractions`

## Rules

- It is an implementation project: its only public type is `ApplicationRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
```

Copy: the "Allowed dependencies" list is one bullet per referenced project in backticks; the abstractions README
says "It holds no behaviour: only interfaces, DTOs, enums and constants." Both end with the bullet that links
`code-style.md` and `code-architecture.md` as `../../../docs/…`.

Projects whose reference lists change in this phase, each with its README list: Application (gains
`Integration.Abstractions`), CompositionRoot (gains both new projects, project file lines 2-9), IntegrationTests
(its file, lines 14-20, has no reference to Application or to the integration projects today; "Another product
project joins this list in the change that first references it", its README lines 20-21).

### B3 Contract DTOs

**Analog:** `…/RC.API.Abstractions/ServiceStatus/ServiceStatusResponseDto.cs` lines 7-18; for several members
`…/RC.API.Abstractions/Health/HealthResponseDto.cs` lines 9-36.

```csharp
public sealed class ServiceStatusResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ServiceStatusResponseDto"/> class.</summary>
    /// <param name="status">Whether the service can do its work.</param>
    public ServiceStatusResponseDto(ServiceReadiness status)
    {
        Status = status;
    }

    /// <summary>Gets whether the service can do its work.</summary>
    public ServiceReadiness Status { get; private set; }
}
```

Copy: `public sealed`, one constructor that takes every value, `{ get; private set; }`, a `<summary>` that names
the route (`The body of <c>GET /api/service-status</c>`), one file per type in a feature folder whose name is the
namespace segment. `ContractTypeTests` checks the suffixes `RequestDto` and `ResponseDto`. No request DTO exists
yet: a request DTO takes the same shape (RESEARCH.md measured that `FieldErrorResponseDto` passes the test).

### B4 Contract enums

**Analog:** `…/RC.API.Abstractions/ServiceStatus/ServiceReadiness.cs` lines 12-25.

```csharp
public enum ServiceReadiness
{
    /// <summary>Not a valid value. It is never sent and never accepted; it only forces an explicit value.</summary>
    [JsonStringEnumMemberName("Unknown")]
    Unknown = 0,

    /// <summary>The service can read its database, and every migration is applied in it.</summary>
    [JsonStringEnumMemberName("Ready")]
    Ready = 1,
```

Copy: `Unknown = 0` first, explicit numbers, `[JsonStringEnumMemberName]` on every member with the member's own
name, and the type summary's sentence "Values are only ever added, never renamed or removed" (lines 5-11).

### B5 Route constants

**Analog:** `…/RC.API.Abstractions/ApiRoutes.cs` lines 11-15.

```csharp
    /// <summary>
    /// The route of the service status endpoint, which tells the web app whether the service can read its
    /// database: the database opens and every migration is applied.
    /// </summary>
    public const string ServiceStatus = "/api/service-status";
```

Copy: one `public const string` per route, full path, kebab-case under `/api/`
(`ApiContractTests.GetOpenApiDocument_Development_PublishesOnlyKebabCaseApiPaths` checks it).

### B6 Endpoints group

**Analog:** `…/RC.API/ServiceStatus/ServiceStatusEndpoint.cs` lines 15-48; mapping in
`…/RC.API/ApiRegistration.cs` lines 63-66.

```csharp
internal static class ServiceStatusEndpoint
{
    internal const string OperationName = "getServiceStatus";
    internal const string Tag = "service-status";

    internal static async Task<Ok<ServiceStatusResponseDto>> GetAsync(
            IServiceStatusService serviceStatusService,
            CancellationToken cancellationToken)
    {
        ServiceState state = await serviceStatusService.GetAsync(cancellationToken: cancellationToken);
        return TypedResults.Ok(value: new ServiceStatusResponseDto(status: MapState(state: state)));
    }
```

```csharp
        app.MapGet(pattern: ApiRoutes.ServiceStatus, handler: ServiceStatusEndpoint.GetAsync)
                .WithName(endpointName: ServiceStatusEndpoint.OperationName)
                .WithTags(ServiceStatusEndpoint.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
```

Copy: an `internal static` class per route in a feature folder; `OperationName` in camelCase (the client
generator names the call after it) and one `Tag` in kebab-case (the generator names its files after it, so all
nine account routes share one tag); the handler takes the Application port and the `CancellationToken` as
parameters and returns a typed result; the mapping from an Application enum to a contract enum is a `switch`
expression whose default arm throws (lines 39-47).

Not in the analog, take from RESEARCH.md Pattern 8 and Pitfall 11: a JSON body parameter, the typed result of a
route that may answer a problem, `TypedResults.Problem(statusCode, extensions: …)`, `Produces(204)`,
`RequireRateLimiting`, `RequireAuthorization`. Every route declares its success answer.

### B7 API registration and pipeline

**Analog:** `…/RC.API/ApiRegistration.cs` lines 26-34 (`AddApi`) and 54-73 (`UseApi`).

```csharp
        services.AddHealthChecks();
        services.AddProblemDetails();
        services.ConfigureHttpJsonOptions(configureOptions: ApplyJsonContract);
        services.AddHttpLogging(configureOptions: ConfigureRequestLogging);
        services.AddOpenApi(documentName: OpenApiContract.DocumentName, configureOptions: OpenApiContract.Configure);
```

```csharp
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRouting();
        app.UseHttpLogging();
        app.UseExceptionHandler();
```

Copy: each configuration is a private static method passed as a method group with a named argument (lines 75-96),
never an inline lambda with a body; the long `<summary>` on `UseApi` states the order and why (lines 36-51), and
it is rewritten when the four steps join after line 60. `AddProblemDetails()` on line 29 gains its
`CustomizeProblemDetails` the same way. The file is 97 lines; the nine mappings fit better in a mapping method of
the account folder that `UseApi` calls (the size rules of the analyzers apply).

### B8 Header middleware, cookie events, limiter policies — no analog

No production middleware class, no authentication code and no rate limiter exist. The only middleware in the
repository is test-only: `…/RC.IntegrationTests/Infrastructure/ThrowingRoute.cs` lines 38-43, which shows the
ordinal path comparison style and nothing else. Use RESEARCH.md "Cookie, limiter and header check without a
service provider (API)" and Patterns 4 and 9. Conventions that still apply, from B12 and B22: `internal sealed`,
constructor injection only, members in the analyzers' order (public members, then internal, then private fields
last, as `DatabaseMigrator.cs` lines 25-60 shows).

### B9 OpenAPI transformers

**Analog:** `…/RC.API/OpenApi/OpenApiContract.cs` lines 33-38 and 67-83.

```csharp
    internal static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer(transformer: ShapeDocument);
        options.AddSchemaTransformer(transformer: WriteEnumAsPinnedNames);
        options.AddSchemaTransformer(transformer: ClearDescriptionAndAddTraceId);
    }
```

```csharp
        if (context.JsonTypeInfo.Type == typeof(ProblemDetails))
        {
            schema.Properties ??= new Dictionary<string, IOpenApiSchema>(comparer: StringComparer.Ordinal);
            schema.Properties[TraceIdProperty] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
            };
        }
```

Copy: one private static method per transformer with the three-parameter signature, registered by method group;
property names as private constants (line 40). `code` and `errors` join inside the branch at lines 73-80 (the
method becomes `async`), and the fourth transformer is a new method registered on a new line after line 37. The
type summary (lines 16-22) lists what the document's shape is and is extended.

### B10 Options classes — no analog

`src/backend/docs/code-architecture.md` lines 76-78 says "No entity and no options class exists yet" and states
the rule: private setters, bound with `BindNonPublicProperties`. The one setting of Phase 1 is read by hand in
`…/RC.DAL/DalRegistration.cs` lines 31-35 and 49:

```csharp
        string? configuredPath = configuration[key: DatabasePathKey];
        if (string.IsNullOrWhiteSpace(value: configuredPath))
        {
            throw new InvalidOperationException(message: $"The setting {DatabasePathKey} is missing or empty.");
        }
```

Copy from it: the setting key is a private constant, a blank value is a missing setting, and the failure message
names the key (the tests `AddDal_MissingDatabasePath_NamesTheSetting` and `AddDal_BlankDatabasePath_NamesTheSetting`
in `…/RC.IntegrationTests/Persistence/DatabaseStartupTests.cs` lines 179-190 and 223-239 assert exactly that).
The binding call itself comes from RESEARCH.md (`AddOptions<T>().BindConfiguration(configSectionPath:,
configureBinder: binder => binder.BindNonPublicProperties = true)`). How a start is refused outside Development
(public address, cookie setting, catcher not allowed by name) has no analog: the plan chooses between options
validation at start and a check in the registration method, and the refusal must fail the host's start as
`DatabaseMigrator` does.

Settings files: `appsettings.Development.json` lines 1-5 holds the local default as a nested object, with a path
relative to the content root:

```json
{
  "Database": {
    "Path": "../../../../.local/data/resume-constructor.db"
  }
}
```

The mail folder default follows it (`../../../../.local/mail`). `DatabaseStartupTests.CreateBuilder_Development_NamesTheLocalDatabaseFile`
(lines 198-215) is the pattern for a test that a Development setting resolves under the repository root.

### B11 Application ports

**Analog:** `…/RC.Application.Abstractions/ServiceStatus/IServiceStatusService.cs` lines 6-13, `ServiceState.cs`
lines 7-14.

```csharp
/// <summary>Tells whether the service can do its work.</summary>
public interface IServiceStatusService
{
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>A task whose result is the state of the service.</returns>
    Task<ServiceState> GetAsync(CancellationToken cancellationToken);
}
```

Copy: one interface per file in a feature folder, `CancellationToken cancellationToken` as the last parameter
with no default, an Application enum of its own (not the contract enum) whose zero value is the safe one
(`NotReady = 0`, with the reason in the summary). The result of a use case is such an enum or a sealed DTO, and
API maps it to the contract (B6).

### B12 Application use cases and registration

**Analog:** `…/RC.Application/ServiceStatus/ServiceStatusService.cs` lines 9-26;
`…/RC.Application/ApplicationRegistration.cs` lines 13-17.

```csharp
internal sealed class ServiceStatusService : IServiceStatusService
{
    public ServiceStatusService(IDatabaseStatusReader databaseStatusReader)
    {
        _databaseStatusReader = databaseStatusReader;
    }

    /// <inheritdoc />
    public async Task<ServiceState> GetAsync(CancellationToken cancellationToken)
    {
        bool isDatabaseReady = await _databaseStatusReader.IsReadyAsync(cancellationToken: cancellationToken);
        return isDatabaseReady ? ServiceState.Ready : ServiceState.NotReady;
    }

    private readonly IDatabaseStatusReader _databaseStatusReader;
}
```

```csharp
        services.AddSingleton<IServiceStatusService, ServiceStatusService>();
        return services;
```

Copy: `internal sealed`, a public constructor that only stores its ports, `/// <inheritdoc />` on the port's
methods, private readonly fields at the end of the class, explicit local types. Difference to state in the plan:
the analog is a singleton, and the account use cases are **scoped** (RESEARCH.md, question 2), so they are
registered with `AddScoped`. The summary of `AddApplication` (line 10) lists what it registers and grows with
each registration.

### B13 E-mail texts and link builder — no analog

No project embeds a resource, reads a JSON file at run time or builds an address. Use CONTEXT.md (JSON files as
embedded resources, one file per language with the same keys, read in one class, fallback to English) and
RESEARCH.md Pattern 6. The Application README rule "no database, HTTP or file-system type" (`…/RC.Application/docs/README.md`
lines 25-26) stays true for an embedded resource stream; the plan states this in the README edit.

### B14 Hosted worker — partial analog

**Analog:** `…/RC.DAL/Persistence/DatabaseMigrator.cs` lines 19-61, registered at
`…/RC.DAL/DalRegistration.cs` line 41 (`services.AddHostedService<DatabaseMigrator>();`).

```csharp
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(path: Path.GetDirectoryName(path: _file.FullPath) ?? _file.FullPath);
            await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                    cancellationToken: cancellationToken);
            await context.Database.MigrateAsync(cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException)
        {
            DalLog.DatabaseUnavailable(logger: _logger, exception: exception, path: _file.FullPath);
            throw;
        }
    }
```

Copy: the class summary that says what the step does and what a failure does (lines 12-18), the exception filter
with named types instead of a bare `catch`, one source-generated log line per failure, constructor injection.
Not in the analog: a loop on `PeriodicTimer` with the injected `TimeProvider`, a scope per pass, and the
`[SuppressMessage]` for `RS0030`. No suppression exists anywhere in the product code; RESEARCH.md "The worker's
scope (Application)" has the measured attribute, and backend record 0001 allows it. The worker must be registered
after the migrator, so `AddApplication` runs after `AddDal` (B25).

### B15 DAL ports

**Analog:** `…/RC.DAL.Abstractions/Persistence/IDatabaseStatusReader.cs` lines 6-18.

```csharp
public interface IDatabaseStatusReader
{
    /// <summary>
    /// Asks the database whether it opens and whether every migration of the service is applied in it. A database
    /// that cannot be opened or read is an answer, not an error.
    /// </summary>
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
```

Copy: the port names no EF Core type and no Identity type (README rule, `…/RC.DAL.Abstractions/docs/README.md`
lines 17-18); the project has no reference at all, so a port speaks primitives, `Guid`, `DateTimeOffset` and its
own sealed DTOs and enums; an expected failure is an answer, not an exception. DTOs of a port follow B3 without
the `Dto` suffix rule of the contract.

### B16 DAL account adapter with Identity — partial analog

**Analog for the class shape only:** `…/RC.DAL/Persistence/DatabaseStatusReader.cs` lines 16-48.

```csharp
internal sealed class DatabaseStatusReader : IDatabaseStatusReader
{
    public DatabaseStatusReader(IDbContextFactory<ResumeDbContext> contexts)
    {
        _contexts = contexts;
    }
```

No analog for: a scoped adapter that takes `UserManager<Account>` and the scoped `ResumeDbContext`, a transaction
over several inserts, a token provider subclass, URL-safe token encoding. Use RESEARCH.md Patterns 1 and 3 and
Pitfalls 5 and 6. The adapter is registered `AddScoped` in `DalRegistration`, unlike line 42.

### B17 DAL queue adapter

**Analog:** `…/RC.DAL/Persistence/DatabaseStatusReader.cs` lines 26-45.

```csharp
            await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
                    cancellationToken: cancellationToken);
```

Copy: a singleton that takes `IDbContextFactory<ResumeDbContext>` and makes a short-lived context per call with
`await using`; continuation lines indented by eight spaces; every argument named. The conditional update itself
is RESEARCH.md "Taking a queue row (DAL)" (`SetProperty` needs `propertyExpression:` and `valueExpression:`).

### B18 Entities, mappings, converter — no analog

`…/RC.DAL/Persistence/ResumeDbContext.cs` lines 5-8: "It has no entity yet". No `OnModelCreating`, no entity
class and no value converter exist. Use the rule text of `src/backend/docs/code-architecture.md` lines 76-78
(private setters, a constructor with every required value, a private `[Obsolete]` parameterless constructor) and
RESEARCH.md "The account entity and the converter (DAL)" and Pattern 2 (explicit snake_case names with
`HasDatabaseName`, `HasConstraintName`, `HasName`). The account entity is the one recorded exemption. The DAL
README table (lines 12-15) gets a row per new folder.

### B19 Context

**Analog:** `…/RC.DAL/Persistence/ResumeDbContext.cs` lines 9-17.

```csharp
internal sealed class ResumeDbContext : DbContext
{
    public ResumeDbContext(DbContextOptions<ResumeDbContext> options)
            : base(options: options)
    {
    }
}
```

Copy: stays `internal sealed`, base class stays `DbContext` (plus `IDataProtectionKeyContext`); the base call on
its own line with a named argument. The summary on lines 5-8 is rewritten. The design-time factory
(`DesignTimeContextFactory.cs` lines 13-18) needs no change as long as the constructor keeps this signature.

### B20 Migration

**Analog:** `…/RC.DAL/Migrations/20261230150136_Baseline.cs` (22 lines), `…Baseline.Designer.cs`,
`ResumeDbContextModelSnapshot.cs`.

The three files are written by `dotnet ef migrations add` only (command in RESEARCH.md Pattern 2) and are never
edited: backend record 0004 and `SourceFileTests` treat `Migrations/` as the one generated folder. One migration
for the whole phase. Proofs to keep green: `…/RC.IntegrationTests/Persistence/MigrationChainTests.cs` lines 29-57
(down to the empty database and up again) and 63-71 (`HasPendingModelChanges` on the design-time context).

### B21 DAL registration

**Analog:** `…/RC.DAL/DalRegistration.cs` lines 37-46.

```csharp
        var file = DatabaseFile.Resolve(configuredPath: configuredPath, contentRootPath: contentRootPath);
        services.AddSingleton(implementationInstance: file);
        services.AddDbContextFactory<ResumeDbContext>(
                optionsAction: builder => DatabaseProvider.Configure(builder: builder, file: file));
        services.AddHostedService<DatabaseMigrator>();
        services.AddSingleton<IDatabaseStatusReader, DatabaseStatusReader>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(
                name: DatabaseHealthCheck.Name,
                tags: [DatabaseHealthCheck.Tag]);
        return services;
```

Copy: the one public method, with a `<summary>` that lists every registration and every setting read (lines
12-18). Identity and Data Protection are added **after** line 41, so the migrator starts before the key ring is
read (RESEARCH.md Pitfall 1). The method will pass the body-length rule only if the Identity and key-store
registration move into private static methods of the class.

### B22 Log messages

**Analog:** `…/RC.DAL/Persistence/DalLog.cs` lines 7-24; `…/RC.CompositionRoot/Hosting/HostingLog.cs` lines 6-19.

```csharp
internal static partial class DalLog
{
    internal const int DatabaseUnavailableEventId = 2000;

    [LoggerMessage(
            EventId = DatabaseUnavailableEventId,
            Level = LogLevel.Error,
            Message = "The database file {Path} cannot be made or opened")]
    internal static partial void DatabaseUnavailable(ILogger logger, Exception exception, string path);
}
```

Copy: one `internal static partial` log class per project, each event id an `internal const int`. The host uses
1000 and DAL 2000, so each project has its own thousand: new DAL messages continue at 2001, and Application, API
and the catcher each take a free thousand (the plan picks them and the code architecture doc records them). A
message names an account by its id only; no address, token or link is a template value.

### B23 Health check of the catcher

**Analog:** `…/RC.DAL/Persistence/DatabaseHealthCheck.cs` lines 14-42; registration `DalRegistration.cs` lines
43-45.

```csharp
    public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
    {
        bool isReady = await _reader.IsReadyAsync(cancellationToken: cancellationToken);
        return isReady ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }

    internal const string Name = "database";
    internal const string Tag = "critical";
```

Copy: `Name` and `Tag` as internal constants of the check, a result with no description, exception or data, and
registration by the owning layer with `AddHealthChecks().AddCheck<T>(name:, tags: [T.Tag])`. The catcher's tag is
`"non-critical"`. `…/RC.API/Health/HealthResponseWriter.cs` reads the tags and
`…/RC.IntegrationTests/Health/HealthEndpointTests.cs` is the pattern for the test of a degraded answer.

### B24 Mail catcher — no analog

No class writes a file. Nearest file-system conventions: resolve a relative setting against the content root
(`…/RC.DAL/Persistence/DatabaseFile.cs` lines 25-28, `Path.GetFullPath(path:, basePath:)`), make the folder
before use and log one line with the path on `IOException or UnauthorizedAccessException`
(`DatabaseMigrator.cs` lines 40 and 45-48). The file format, the temporary name and rename, and the sortable
file name come from CONTEXT.md and RESEARCH.md Pattern 6. The registration class follows B2 and B21 (one public
static class with one extension method that takes the configuration and the content root path).

### B25 Composition root

**Analog:** `…/RC.CompositionRoot/Program.cs` lines 7-15.

```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args: args);
builder.Services.AddApi();
builder.Services.AddApplication();
builder.Services.AddDal(configuration: builder.Configuration, contentRootPath: builder.Environment.ContentRootPath);
```

Copy: one line per layer, no logic in the file. The order changes to DAL, Application, the integration layer,
API (RESEARCH.md Pitfall 1), and this is a behaviour change that needs its test ("a fresh host logs no entry at
`Error`"). `appsettings.json` (16 lines) holds no product setting today; settings that have one value everywhere
go there, local defaults go to the Development file (B10).

### B26 Architecture test change

**Analog:** `…/RC.ArchitectureTests/Projects/PackageReferenceTests.cs` lines 54 and 80-91.

```csharp
    private const string EfCorePrefix = "Microsoft.EntityFrameworkCore";
```
```csharp
                .Any(predicate: name => name.StartsWith(
                        value: EfCorePrefix,
                        comparisonType: StringComparison.OrdinalIgnoreCase));
```

Change: the match becomes "contains `EntityFrameworkCore`" (a stronger check), and the test's summary on lines
20-25 is rewritten with it. The expectation `ShouldBe(expected: [DalProjectFile])` on line 36 stays.

### B27 Test host factory and mail helper

**Analog:** `…/RC.IntegrationTests/Infrastructure/ResumeApiFactory.cs` lines 32-41, 54-64, 67-75, 77-78.

```csharp
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment: _environment);
        builder.UseSetting(
                key: DatabasePathKey,
                value: _databasePath ?? Path.Combine(path1: _databaseFolder, path2: $"{Guid.NewGuid():N}.db"));
```

Copy: every new host default (mail folder, public address, low hash count, generous limits, document versions,
mail interval zero) is one more `UseSetting` with a private constant key; the mail folder is a subfolder of the
factory's temp folder, so `Dispose` (lines 67-75) already removes it. A test that needs other values derives a
host with `WithWebHostBuilder` (pattern: `Http/ProblemDetailsTests.cs` lines 93-95) and never changes the process
environment. The class summary (lines 12-22) states what each host gets and is extended. It stays the only
factory class (an architecture test allows no other).

The mail-reading helper is a new `internal sealed` class in `Infrastructure/`; `CapturedLogs.cs` lines 14-58 is
the shape (a small type with `internal` query methods that return `IReadOnlyList<T>`).

### B28 Integration tests

**Analogs:** `…/RC.IntegrationTests/ServiceStatus/ServiceStatusEndpointTests.cs` lines 28-44 (a route test),
`Persistence/DatabaseStartupTests.cs` lines 33-54 (a start that fails, with captured logs), lines 101-113
(another environment), `Http/ProblemDetailsTests.cs` lines 91-125 (an error body), `OpenApi/ApiContractTests.cs`
lines 23-68 (the document read as JSON).

```csharp
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigratedDatabase_Returns200Ready()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        StatusResult result = await GetStatusAsync(client: client);

        ShouldBeTheBody(result: result, expectedBody: ReadyBody);
    }
```

```csharp
        using var logs = new CapturedLogs();
        using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs),
                databasePath: databasePath);
```

Copy: `public sealed` test class with a summary that starts "Proofs of …"; a summary on every test; names in
exactly three parts `Method_State_Expected`; arrange, act, assert separated by blank lines; Shouldly only;
`TestContext.Current.CancellationToken` on every async call; private constants and private nested result types
at the end of the class (`ProblemDetailsTests.cs` lines 141-155). Test folders are named after the production
folder they test (README lines 31-34), so the new folders mirror `Account/`, `Protection/`, `Mail/`, `Outbox/`.
`ApiContractTests.cs` is 391 lines of a 500 limit: new document tests go into a new class beside it.
`ProblemDetailsTests` reads only `traceId` from a body (lines 127-133), so a `code` member added by
`CustomizeProblemDetails` does not break it. The log test for "no address, password or token" uses `CapturedLogs`
with `InNamespace` (lines 48-58) or a new query over all entries.

### B29 Decision records and docs

**Analog:** `src/backend/docs/decisions/0004-scaffolded-migrations-are-generated-code.md` lines 1-5.

```markdown
# 0004 Scaffolded migrations are generated code

Status: Accepted, 2026-12-30

## Context
```

Copy: file name `NNNN-short-name.md`, the `Status:` line with a date, the sections Context, Decision and
Consequences (`DecisionRecordTests`), a link from `src/backend/AGENTS.md` (or `docs/architecture/README.md` for
the repository-wide record), every relative link to an existing path with the same casing (`MarkdownLinkTests`).
The text names no tool and says "versions".

## Pattern Assignments — Web app

### F1 Transport, mutator, errors, display state

**`app/src/api/transport.ts` lines 131-144** — the one `ky.create`; the custom header is one more key here:

```ts
  const client = ky.create({
    fetch: currentFetch,
    throwHttpErrors: (status) => retryableStatuses.includes(status),
    timeout: attemptTimeoutMs,
    totalTimeout: totalTimeoutMs,
    retry: {
      limit: retryLimit,
      methods: ["get"],
```

Only `GET` is retried (line 138), so a `POST` that gets `429` comes back at once with its `Retry-After`.

**`app/src/api/http-client.ts` lines 15-18, 44-51, 53-69** — the option type to widen, `readProblem` to give its
fallback, `validateBody`:

```ts
export type HttpClientOptions<T> = RequestInit & {
  /** The generated schema of the 2xx body; an operation without one must answer with an empty body. */
  schema?: ZodMiniType<T>;
};
```
```ts
const readProblem = (text: string): ApiProblemDetails | undefined => {
  const json = parseJson(text);
  if (!json.ok) {
    return undefined;
  }
  const result = ProblemDetails.safeParse(json.value);
  return result.success ? result.data : undefined;
};
```

**`app/src/api/errors.ts` lines 13-37** — `ApiHttpError` keeps `status`, `problem` and `traceId`; the problem
code and the field errors are read from `problem`, typed by the generated `ProblemDetailsOutput` (line 8), never
by a hand-written union.

**`app/src/api/request-display-state.ts` lines 9-14 and 32-33** — the union and the HTTP branch that gain the
problem code and the field codes:

```ts
export type RequestDisplayState =
  | { readonly kind: "none" }
  | {
      readonly kind: "failed" | "offline" | "timed-out" | "invalid-response";
      readonly traceId?: string;
    };
```
```ts
const fromHttpError = (error: ApiHttpError): RequestDisplayState =>
  error.traceId === undefined ? failed : { kind: "failed", traceId: error.traceId };
```

Copy: an optional member is left out, not set to `undefined` (`exactOptionalPropertyTypes`); the state holds
codes and no text; the TSDoc of the type and of the mapper (lines 3-8, 35-47) is the rule text in code and
changes with rule F-14. New exports go through `app/src/api/index.ts` (7 lines, grouped by source file).
Tests: `app/src/api/request-display-state.test.ts` lines 12-30 for the style of a mapper test;
`http-client.test.ts` holds the tests the matrix row F-14 names.

### F2 Session query

**Analog:** `app/src/api/service-status-query.ts` lines 1-23 (whole file).

```ts
export const serviceStatusQueryOptions = () =>
  queryOptions({
    ...getGetServiceStatusQueryOptions<ServiceStatusResponseDto, Error>(),
    queryKey: getGetServiceStatusQueryKey(),
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });
```

Copy: a function that returns `queryOptions`, built on the generated options and the generated key, with the
generated DTO type from `./generated/model/*.zod`; both refetch settings off (the UI contract asks the session
once); the long TSDoc that says what the data and the error are. Test pattern:
`app/src/api/service-status-query.test.ts` lines 19-35 and 56-63 (a fresh `QueryClient`, the fetched path, the
key, the options, and a type test of the generated enum).

### F3 Account calls (mutations) — no analog

The app has no mutation, no `useMutation` and no invalidation. Use the generated hooks (`useSignIn` and so on,
RESEARCH.md Pattern 10) wrapped in the api module in the style of F2: a named export per call, with TSDoc, that
fixes the generated call and what it invalidates. The api module stays the only importer of
`./generated/**` (boundaries lint). The `Record<ProblemCode, translation key>` map that RESEARCH.md describes
lives with the screens or in the api module; the plan picks one place.

### F4 Mocks

**Analog:** `app/src/api/mock-scenarios.ts` lines 8, 29-35 and 71-92; `app/src/api/generated-mocks.test.ts`
lines 4-13.

```ts
export const createMockScenarioHandler = async (name: MockScenarioName): Promise<RequestHandler> => {
  const [{ HttpResponse, http }, { getGetServiceStatusMockHandler }] = await Promise.all([
    import("msw"),
    import("./generated/mocks/service-status/service-status.msw"),
  ]);
```
```ts
const schemaOfMock: Readonly<Record<string, ZodMiniType>> = {
  getGetServiceStatusResponseMock: ServiceStatusResponseDto,
};

const mockFactories = Object.entries(serviceStatusMocks).filter(([name]) => name.endsWith("ResponseMock"));
```

Copy: scenario names as one `as const` array with a derived type; fixed bodies as exported constants so tests see
the same data on every run; MSW and the generated mocks loaded with dynamic imports so no mock code reaches the
production bundle; a non-200 answer is built on the generated handler's own `info.path` (lines 82-90). Both files
list the tag's module by hand: the account tag is added to each. The scenario names are today the four of the
status route only (line 8); the plan decides whether the account scenarios join this list or get a list of their
own.

### F5 Screens

**Analog:** `app/src/features/start/start-screen.tsx` lines 1-8 and 157-172; `app/src/features/start/index.ts`.

```tsx
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { serviceStatusQueryOptions, toRequestDisplayState } from "@/api";
import type { RequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { PageTitle, PrimaryButton } from "@/shared/ui";
import styles from "./start-screen.module.css";
import { useAbortReask } from "./use-abort-reask";
```
```tsx
export const StartScreen = () => {
  const { t } = useTranslation("start");
  const query = useQuery(serviceStatusQueryOptions());
  ...
  return (
    <section>
      <PageTitle>{t("title")}</PageTitle>
      <p className={styles["sentence"]}>{t("sentence")}</p>
```

Copy: other modules only through their `index.ts` with the `@/` alias, own files by relative path; a screen is
one `section` with `PageTitle` first and sets no padding; texts from `useTranslation("<namespace>")`, shared
request texts from `useTranslation()` (lines 66-76 show the `Record<Kind, string>` that maps every kind to a
text, so a kind without a text fails the type check); CSS Module classes read as `styles["name"]`; TSDoc on every
export and on every non-trivial local; a feature's `index.ts` exports its screens only
(`export { StartScreen } from "./start-screen";`). A feature never imports another feature: `account` and `legal`
share only through `shared` and `api`, so the legal version constant that the sign-up form sends cannot be
imported from `features/legal` by `features/account` — it has to sit where both may read it (the plan resolves
this against CONTEXT.md's "one constant of the app's legal module").

The verify page posts by itself when it opens. The nearest pattern for "an effect that must run once" is
`app/src/features/start/use-abort-reask.ts` lines 48-61 (a ref guard inside the effect):

```ts
  useEffect(() => {
    if (!aborted || isFetching || reaskedRef.current) {
      return;
    }
    reaskedRef.current = true;
    void refetch().then((result) => {
```

### F6 Forms — no analog

No form, input handler, Zod check of user input or field-error mapping exists in the app (Zod is used only by the
generated schemas and the mutator). Use CONTEXT.md (React state, Zod in the browser, no form library) and the UI
contract's "Form parts" and "Forms" sections. Conventions that still bind: named exports, kebab-case files,
no literal text in JSX, a body-length limit per function (so the submit logic lives in a hook beside the screen,
as `use-abort-reask.ts` lives beside `start-screen.tsx`), and at most the allowed count of optional props per
component (`tooling/eslint-rules/max-optional-props.ts`).

### F7 Shared form parts

**Analogs:** `app/src/shared/ui/button.tsx` lines 18-42 (a part that passes native attributes through),
`app/src/shared/ui/page-title.tsx` lines 7-19 (a minimal part), `app/src/shared/ui/primary-button.tsx` lines 7-16
(a variant that wraps a base part), `app/src/shared/i18n/language-switcher.tsx` lines 17-41 (a visible label
bound to a native control), `app/src/features/start/start-screen.tsx` lines 112-143 (the status line that becomes
the shared form message).

```tsx
export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  /** The look; `filled` when absent. */
  readonly variant?: ButtonVariant;
};

export const Button = ({ variant = "filled", size = "default", type = "button", className, ...native }: ButtonProps) => {
  const classNames = [styles["button"], styles[variant], styles[size], className].filter((name) => name !== undefined);
  return <button {...native} type={type} className={classNames.join(" ")} />;
};
```
```tsx
  const selectId = useId();
  ...
      <label className={styles["label"]} htmlFor={selectId}>
        {t("language.label")}
      </label>
      <select id={selectId} className={styles["select"]} value={language} onChange={switchLanguage}>
```
```tsx
          <p className={styles["message"]} role="status">
            {isCalm ? message : null}
          </p>
          {isCalm ? null : (
            <p key={answeredAt} className={styles["message"]} role="alert">
              {message}
            </p>
          )}
```

Copy: props type is the native attributes plus a few own `readonly` members, each with a one-line TSDoc; `useId`
for the label binding; a part of `shared/ui` takes its texts as props or children and never calls the translation
hook (the switcher may, because it is in `shared/i18n`); one `*.module.css` beside the part, colors only as
`var(--token)`, sizes in `px` (`button.module.css` lines 1-14); the disabled look is one rule at the end of the
file (lines 53-59), which the UI contract extends to `aria-disabled="true"`; `index.ts` exports the component and
its props type on two lines (lines 1-6). The mounted `status` region with a keyed `alert` beside it is the exact
live-region pattern the form message keeps; the start screen then uses the shared part, and its 595-line test
keeps passing or moves with the part.

### F8 Routes and guards

**Analog:** `app/src/app/router.tsx` lines 6-28.

```tsx
const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
  component: StartScreen,
});

const routeTree = rootRoute.addChildren([indexRoute]);

export const router = createRouter({
  routeTree,
  defaultNotFoundComponent: NotFoundScreen,
  defaultErrorComponent: ErrorScreen,
});
```

Copy: a code-based tree, one `createRoute` constant per page, all listed in `addChildren`; the TSDoc on `router`
(lines 18-23) lists every route and is extended. **Guards have no analog**: no `beforeLoad`, no redirect and no
router context exist. `router` is a module constant that `app.tsx` line 17 passes to `RouterProvider`, and
`queryClient` is a module constant too (`query-client.ts` line 7), so a guard can read the session query from the
imported client; the plan decides between that and a router context. The app shell may import `@/api` and
features; a feature may not import the app shell.

### F9 Page header, footer, root layout

**Analogs:** `app/src/app/page-header.tsx` lines 14-25, `page-header.module.css` lines 7-22,
`app/src/app/root-layout.tsx` lines 15-24.

```tsx
    <header className={styles["header"]}>
      <div className={styles["row"]}>
        <span className={styles["name"]}>{t("productName")}</span>
        <LanguageSwitcher />
      </div>
    </header>
```
```tsx
export const RootLayout = () => (
  <>
    <PageHeader />
    <main className={styles["main"]}>
      <div className={styles["page"]}>
        <Outlet />
      </div>
    </main>
  </>
);
```

Copy: the row already wraps (`flex-wrap: wrap; gap: 8px 16px`, CSS lines 7-15) and caps at `--box-w`; the footer
is a new shell component beside the header with the same box rules, rendered after `main`. The header's TSDoc
ends "makes no request, and holds no heading and no link" (lines 4-12): that sentence becomes false and is
rewritten. `app/src/app/app.test.tsx` and `fallback-screens.test.tsx` are the test patterns for shell parts.

### F10 Query client

**Analog:** `app/src/app/query-client.ts` lines 7-13.

```ts
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
    },
  },
});
```

Partial: the client has no cache and no error callback today. Marking the session stale on a `401` is new
(RESEARCH.md assumption A6, not measured). Mutations do not retry by default, which matches the transport's
"only `GET` is retried".

### F11 Translation namespaces

**Analog:** `app/src/shared/i18n/resources.ts` lines 1-4 and 31-34; `locales/en/start.json`;
`app/src/shared/i18n/i18next.d.ts`.

```ts
import enCommon from "./locales/en/common.json";
import enStart from "./locales/en/start.json";
...
export const resources = {
  en: { common: enCommon, start: enStart },
  es: { common: esCommon, start: esStart },
} as const satisfies Record<Language, { common: typeof enCommon; start: typeof enStart }>;
```
```json
{
  "title": "One library, many resumes",
  "status": {
    "checking": "Checking the service…",
    "notReady": "The service is not ready yet. Try again in a moment."
  }
}
```

Copy: one JSON file per namespace per language, imported by hand in both places of `resources.ts` (the object and
the `satisfies` type), camelCase keys nested one level by topic, interpolation as `{{name}}`
(`common.json` line 21). The typed keys come from the English files through `i18next.d.ts`, with no change there.
`instance.ts` line 52 reads the namespace list from `resources`, so a new namespace needs no other registration.
`pnpm run check:translations` compares the languages.

### F12 Language follows the account

**Analog:** `app/src/shared/i18n/instance.ts` lines 25-31 and 96-99.

```ts
const readSavedLanguage = (): string | null => withStorage((storage) => storage.getItem(storageKey), null);
...
export const setLanguage = async (language: Language): Promise<void> => {
  await i18n.changeLanguage(language);
  saveLanguage(language);
};
```

`readSavedLanguage` is private to the module, and "this browser has no saved choice" is the condition of
CONTEXT.md, so `shared/i18n` needs a new export for it (or a "switch without saving" action; `initI18n` lines
77-86 already switches without saving on a later call). `shared` may not import `api`, so the piece that joins
the session with the language sits in the app shell or in the account feature. `LanguageSwitcher`
(`language-switcher.tsx` lines 21-26) calls `setLanguage` directly; the `PUT language` call of a signed-in user
has to hook in without `shared/i18n` importing `@/api`.

### F13 Component tests

**Analogs:** `app/src/shared/ui/page-title.test.tsx` lines 1-20 and `button.test.tsx` lines 1-35 (a part),
`app/src/features/start/start-screen.test.tsx` lines 1-67 (a screen), `app/tooling/vitest-browser-setup.ts`
(the shared setup).

```tsx
import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import { PageTitle } from "./page-title";

test("PageTitle renders a level-one heading", async () => {
  const screen = await render(<PageTitle>My resumes</PageTitle>);

  await expect.element(screen.getByRole("heading", { level: 1, name: "My resumes" })).toBeVisible();
});
```

Copy: `*.test.tsx` beside the file it tests; top-level `test(...)` with a full sentence as its name (the rule
matrix cites tests as `file::name`); locators by role and name; computed styles for look assertions; a screen
test renders inside its own `QueryClientProvider` and `I18nProvider`, drives answers with `applyMockScenario`
from `@/api`, and keeps the texts of both languages as two typed objects (`english`, `spanish: Texts`, lines
16-50) looped with `bothLanguages`. The setup file starts the mock worker and resets scenarios and the language
after each test, so a test never does that itself.

### F14 e2e specs

**Analogs:** `app/e2e/app.spec.ts` lines 1-25, `app/e2e/language.spec.ts` lines 27-59, `app/e2e/fixtures.ts`
lines 26-45.

```ts
import { expect, test } from "./fixtures.ts";

test("the start screen shows the ready text from the real backend through the app's own origin", async ({ page }) => {
  const statusAnswered = page.waitForResponse((response) => new URL(response.url()).pathname === statusPath);
  await page.goto("/");
  const response = await statusAnswered;

  expect(response.fromServiceWorker()).toBe(false);
```

Copy: `*.spec.ts` in `e2e/`, `test` and `expect` imported from `./fixtures.ts` (with the extension), so every
page is guarded against a request to another origin; the real backend through the app's own origin; expected
texts as constants at the top; helpers as local arrow functions with TSDoc. The "still signed in" test opens a
second context: the guard is a fixture of the test's own `context` (lines 27-39), so a context made by
`browser.newContext` is not guarded unless the test routes it the same way. `language.spec.ts` lines 61-68 press
Tab once and expect the language select to have focus; the UI contract changes the tab order, so this test
changes in this phase.

### F15 e2e helpers and config

**Analogs:** `app/e2e/database-folder.ts` lines 10 and 33-44, `app/playwright.config.ts` lines 12 and 23-32,
`app/tooling/e2e-database-folder.test.ts` lines 1-27.

```ts
export const runDatabaseFolder = (): string => {
  const inherited = process.env[databaseFolderVariable];
  if (inherited !== undefined && inherited !== "") {
    return inherited;
  }
  const folder = mkdtempSync(join(tmpdir(), "resume-constructor-e2e-"));
  process.env[databaseFolderVariable] = folder;
  process.once("exit", () => {
    removeFolder(folder);
  });
  return folder;
};
```
```ts
      env: {
        ASPNETCORE_URLS: backendUrl,
        ASPNETCORE_ENVIRONMENT: "Development",
        Database__Path: databasePath,
      },
```

Copy: the mail folder is a subfolder of the run folder this helper already makes and removes, so no second
temp folder and no second environment variable are needed; a worker process reads the same folder through the
inherited variable. Backend settings are environment variables with `__` for the section separator. The mail
helper is a plain module in `e2e/` (not a spec), with a tooling test in `app/tooling/` in the style of
`e2e-database-folder.test.ts`.

### F16 Frontend docs and the rule matrix

**Analog:** `app/docs/rule-matrix.md` line 58 (row F-14): the cells are rule link, mechanism, scope, proofs as
`file::test name` joined by `<br>`, and the kind of check. `pnpm run check:matrix` reads the row, so the rule
text in `rules.md` (lines 298-309), the row and the named tests change in one change. The row names
`src/features/start/start-screen.tsx` as "the screen that shows the mapper's result"; the new screens join the
scope cell.

## Shared Patterns

### Named arguments, member order, line length (backend)
**Source:** every backend file above; `src/backend/docs/code-style.md`.
**Apply to:** all backend files.
Every call names its arguments (`cancellationToken: cancellationToken`), continuation lines are indented eight
spaces, lines stay under 120 characters, a class lists public members, then internal, then private constants and
fields last (`DatabaseHealthCheck.cs` lines 18-41), every type and member has an XML summary, locals have
explicit types except `var x = new T(...)`. The analyzers fail the build otherwise.

### One public type per implementation project
**Source:** `…/RC.DAL/DalRegistration.cs` line 10, `…/RC.Application/ApplicationRegistration.cs` line 8.
**Apply to:** DAL, Application, API, `Integration.<name>`.
Everything except the registration class is `internal sealed` (or `internal static`). Abstractions projects hold
`public` interfaces, DTOs, enums and constants only.

### Errors are answers, not text
**Source:** `…/RC.API/ServiceStatus/ServiceStatusEndpoint.cs` lines 39-47; `app/src/api/request-display-state.ts`
lines 35-47.
**Apply to:** all endpoints, use cases, screens.
A layer answers with an enum of its own, the next layer maps it with a `switch` whose default throws; the server
sends codes and values, the app maps a code to a translation key, and no sentence of the server reaches a page.

### Settings reach a test host only through `UseSetting`
**Source:** `…/RC.IntegrationTests/Infrastructure/ResumeApiFactory.cs` lines 54-64.
**Apply to:** every integration test of this phase (limits, short lifetimes, mail folder, hash count).

### Time
**Source:** `src/backend/docs/code-architecture.md` (Time section); no code analog yet — no production class takes
`TimeProvider` today.
**Apply to:** use cases, the worker, cookie events, entity construction. Identity's link lifetimes and lockout
read the system clock (RESEARCH.md Pitfall 2); that exception is recorded, not hidden.

### Module boundaries (web app)
**Source:** `app/src/features/start/start-screen.tsx` lines 3-8; `app/src/api/index.ts`.
**Apply to:** every new web app file.
Import another module through its `index.ts` with `@/`; only the api module imports `./generated/**`; only
`shared/i18n` imports the translation library; a feature imports `api` and `shared`, never the app shell or
another feature; `shared` imports nothing above it.

### Texts
**Source:** `app/src/shared/i18n/locales/en/common.json`, `resources.ts` lines 31-34.
**Apply to:** every screen, part and shell component.
No literal text in JSX (lint), every key in both languages (`check:translations`), drafts in English and Spanish.

## No Analog Found

The planner uses CONTEXT.md, RESEARCH.md and the UI contract for these.

| # | File kind | Role | Data flow | Reason |
|---|-----------|------|-----------|--------|
| B8 | Header middleware, cookie events, session writer, limiter policies | middleware | request-response | No production middleware, authentication or rate limiting exists |
| B10 | Options classes and start refusals outside Development | config | — | "No entity and no options class exists yet"; the one setting is read by hand |
| B13 | Embedded e-mail texts, their reader, the link builder | utility | transform | No embedded resource, no run-time JSON read, no address building |
| B18 | Entities, EF mappings, the UTC ticks converter | model | CRUD | The context has no entity and no `OnModelCreating` |
| B24 | The mail catcher that writes one file per e-mail | service | file-I/O | No class writes a file |
| F3 | Account calls as mutations | hook | request-response | The app has only one query and no mutation |
| F6 | Form state, Zod checks of input, submit, field errors from codes | component / hook | request-response | The app has no form and no input |

Partial matches, where the analog gives the class shape and RESEARCH.md gives the rest: B6 (no `POST`, body or
problem answer), B14 (no loop, scope or suppression), B16 (no Identity, no scoped context, no transaction), F8
(routes yes, guards no), F10 (no cache callback), F12 (the saved choice is private to the module).

## Metadata

**Analog search scope:** `src/backend/resume-constructor-core/` (all product and test projects, the solution and
build files), `src/backend/docs/`, `src/frontend/user-app/` (`src/`, `e2e/`, `tooling/`, `proofs/`, `docs/`,
config files), from `git ls-files src`.
**Files read:** about 90, in whole or in part (35 backend production, config and docs; 12 backend test; about 43 web app), plus the three phase inputs.
**Pattern extraction date:** 2026-12-30
