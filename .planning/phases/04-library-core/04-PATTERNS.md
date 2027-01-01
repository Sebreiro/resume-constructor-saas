# Phase 4: Library core - Pattern Map

**Mapped:** 2027-01-01
**Files analyzed:** 67 rows (a row is one new or changed file, or one group of files of the same kind)
**Analogs found:** 61 / 67 (the other 6, and the one mapping that has an analog for its style only, are in "No Analog Found")

Path prefixes used below:

- `BE/` = `src/backend/resume-constructor-core/`, and `RC.` = `ResumeConstructor.Core.`
- `FE/` = `src/frontend/user-app/`

Names of new files follow the suggestions of `04-RESEARCH.md`; the plan may change them. Line numbers are those of
commit `203b63a`. Nothing was built or run for this map: "turns red" is read from the source of the test.

**Read first: one correction of the research.** `04-RESEARCH.md:814` says `CountRowsAsync` of `AccountStoreTests` "may
stay". It may not. `BE/RC.IntegrationTests/Account/AccountStoreTests.cs:825` compares the number of entity types of the
model with the constant `CountedTables = 6` (line 666), so the first new mapping turns every test that counts rows red.
Details are in "Existing tests that pin a list or a count".

## File Classification

### Backend

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `BE/RC.Domain/RC.Domain.csproj`, `packages.lock.json` (new) | config | - | `BE/RC.DAL.Abstractions/` the same two files | exact |
| `BE/RC.Domain/docs/README.md` (new) | doc | - | `BE/RC.Integration.Abstractions/docs/README.md` | exact |
| `BE/ResumeConstructor.Core.slnx`, `*.csproj` and lock files of the projects that reach Domain | config | - | themselves | exact |
| `BE/RC.Domain/Library/*` entities (new) | model | CRUD | `BE/RC.DAL/Accounts/AccountConsent.cs` | role-match |
| `BE/RC.Domain/Library/*` limits and checks (new) | utility | transform | `BE/RC.Application/Account/AccountRules.cs` | exact |
| `BE/RC.Domain/Text/*` runs, link address (new) | utility | transform | `BE/RC.Application/Account/AccountRules.cs` | partial |
| `BE/RC.Domain/Dates/*` partial date (new) | model | transform | none | none |
| `BE/RC.DAL/Library/*Mapping.cs` (new) | config | CRUD | `BE/RC.DAL/Accounts/AccountConsentMapping.cs` | role-match |
| `BE/RC.DAL/ChangeLog/*` entities and mappings (new) | model | event-driven | `AccountConsent.cs`, `AccountConsentMapping.cs` | role-match |
| `BE/RC.DAL/ChangeLog/*` capture of a save (new) | service | event-driven | none | none |
| `BE/RC.DAL/Persistence/ResumeDbContext.cs` | config | CRUD | itself; the filter loop has no analog | partial |
| `BE/RC.DAL/Persistence/*` runs converter (new) | utility | transform | `BE/RC.DAL/Persistence/UtcTicksConverter.cs` | role-match |
| `BE/RC.DAL/Persistence/*` opener of an owned context (new) | provider | CRUD | `BE/RC.DAL/Outbox/OutboxStore.cs` (context from the factory) | partial |
| `BE/RC.DAL/Library/LibraryStore.cs` (new) | store | CRUD | `BE/RC.DAL/Accounts/AccountLoginStore.cs` + `BE/RC.DAL/Outbox/OutboxStore.cs` | role-match |
| `BE/RC.DAL/Migrations/*` | migration | - | the last migration of the folder, scaffolded | exact |
| `BE/RC.DAL/DalRegistration.cs` | config | - | itself, line 64 | exact |
| `BE/RC.DAL.Abstractions/Library/ILibraryStore.cs` with DTOs and outcomes (new) | service port | CRUD | `BE/RC.DAL.Abstractions/Account/IAccountLoginStore.cs`, `LoginChangeResultDto.cs`, `LoginChangeOutcome.cs` | exact |
| `BE/RC.Application.Abstractions/Library/*` (new) | service port | CRUD | `BE/RC.Application.Abstractions/Account/SetLanguageResultDto.cs`, `FieldErrorDto.cs` | role-match |
| `BE/RC.Application/Library/*Service.cs` (new) | service | CRUD | `BE/RC.Application/Account/SignInMethodsService.cs` | exact |
| `BE/RC.Application/Library/LibraryRegistration.cs` (new), `ApplicationRegistration.cs` | config | - | `BE/RC.Application/Account/AccountRegistration.cs` | exact |
| `BE/RC.API.Abstractions/ApiRoutes.cs` | route | - | itself | exact |
| `BE/RC.API.Abstractions/Library/*Dto.cs`, enums (new) | model | request-response | `BE/RC.API.Abstractions/Account/SessionResponseDto.cs`, `GoogleStartRequestDto.cs`, `SessionState.cs` | exact |
| `BE/RC.API.Abstractions/Problems/ProblemCode.cs` | model | request-response | itself, lines 48-70 | exact |
| `BE/RC.API/Library/` read endpoint (new) | controller | request-response | `BE/RC.API/Account/SignInMethodsEndpoint.cs` | exact |
| `BE/RC.API/Library/` change endpoints (new) | controller | CRUD | `BE/RC.API/Account/LanguageEndpoint.cs` | exact |
| `BE/RC.API/Library/LibraryEndpoints.cs` (new), `ApiRegistration.cs` | route | - | `BE/RC.API/Account/AccountEndpoints.cs` | exact |
| `BE/RC.API/Library/` answers and field mapping (new) | utility | transform | `BE/RC.API/Account/WayInAnswers.cs`, `FieldErrorMapping.cs` | role-match |
| `BE/build/BannedSymbols.Layers.txt`, `build/README.md` | config | - | themselves | exact |
| `AccountMailQueue.cs`, `AccountRestartStore.cs`, `OutboxStore.cs` (suppressions) | store | CRUD | `BE/RC.Application/Mail/OutboxWorker.cs:29-32` | exact |
| `BE/RC.CompositionRoot/appsettings.json` | config | - | itself, line 33 | exact |

### Backend tests

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `Persistence/OwnedModelTests.cs` (new) | test | model walk | `BE/RC.IntegrationTests/Persistence/TimeConventionTests.cs`, `AccountLoginTableTests.cs` | exact |
| `Persistence/OwnedContextTests.cs`, `ChangeLogTests.cs` (new) | test | CRUD | `BE/RC.IntegrationTests/Outbox/OutboxStoreTests.cs` | role-match |
| `Library/WrongUserTests.cs` (new) | test | route walk | `BE/RC.IntegrationTests/Protection/RequestHeaderTests.cs` | role-match |
| `Persistence/*BanTests.cs` (new) | test | file-I/O | `BE/RC.IntegrationTests/Persistence/RawSqlBanTests.cs` | exact |
| `Library/ProfileTests.cs`, `ContactTests.cs`, `JobTests.cs`, `RoleTests.cs`, `BulletTests.cs`, `LibraryOrderTests.cs`, `ChangeLogRouteTests.cs` (new) | test | request-response | `BE/RC.IntegrationTests/Account/LanguageTests.cs`, `SignInMethodsTests.cs` | exact |
| `Library/LibrarySaveTests.cs` (new) | test | concurrency | `BE/RC.IntegrationTests/Account/LanguageConcurrentWriteTests.cs` + `Infrastructure/WriteSeam.cs`, `HeldTransactionInterceptor.cs`, `PairGate.cs` | exact |
| `Library/` log secrecy (new) | test | streaming | `BE/RC.IntegrationTests/Account/SecretLogTests.cs` | exact |
| Domain rule tests, `LinkAddressTests` (new) | test | transform | `BE/RC.IntegrationTests/Account/SignUpRulesTests.cs` | role-match |

### Frontend

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `FE/contract/api.json`, `FE/src/api/generated/**` | config | - | written by `contract:write` and `generate` | exact |
| `FE/src/api/library-query.ts` (new) | hook | request-response | `FE/src/api/sign-in-methods-query.ts` | exact |
| `FE/src/api/library-calls.ts` (new) | hook | CRUD | `FE/src/api/account-calls.ts` | exact |
| `FE/src/api/library-mock-scenarios.ts` (new), `mock-worker.ts` | utility | request-response | `FE/src/api/account-mock-scenarios.ts` | exact |
| `FE/src/api/index.ts` | config | - | itself | exact |
| `FE/src/app/query-client.ts`, or a rule file beside it (user data goes with the user) | provider | event-driven | `FE/src/app/query-client.ts:33-47`, `FE/src/app/fresh-after-return.ts` | role-match |
| `FE/src/app/router.tsx`, `return-path.ts` | route | - | the `/account` route, `router.tsx:208-213` | exact |
| `FE/src/app/account-nav.tsx` | component | - | itself, lines 89-95 | exact |
| `FE/src/shared/forms/*` (moved) | hook, utility | request-response | the files of `FE/src/features/account/` | exact |
| `FE/src/shared/ui/select-field.tsx` (new) | component | - | `FE/src/shared/ui/text-field.tsx` | exact |
| `FE/src/shared/ui/button.tsx` (red variant, outlined look) | component | - | itself | exact |
| `FE/src/shared/ui/` text for screen readers (new) | component | - | `FE/src/shared/ui/page-title.tsx` (one small part with its CSS module) | partial |
| `FE/src/shared/formatted-text/` display (new) | component | transform | `FE/src/shared/i18n/rich-text.tsx` | partial |
| `FE/src/shared/formatted-text/` editor (new) | component | event-driven | none | none |
| `FE/src/features/library/library-screen.tsx` (new) | component | request-response | `FE/src/features/account/account-screen.tsx` | exact |
| `FE/src/features/library/` parts: profile, contacts, work (new) | component | CRUD | `FE/src/features/account/ways-in-section.tsx`, `password-row.tsx` | role-match |
| `FE/src/features/library/` item forms (new) | component | CRUD | `FE/src/features/account/password-row.tsx` | exact |
| `FE/src/features/library/` state hooks (new) | hook | CRUD | `FE/src/features/account/use-ways-in.ts` | role-match |
| `FE/src/features/library/` order buttons (new) | component | CRUD | none | none |
| `FE/src/features/library/` delete question (new) | component | CRUD | none | none |
| `FE/src/features/library/` choice after a 409 (new) | component | CRUD | none | none |
| `FE/src/features/library/` texts of codes (new) | utility | transform | `FE/src/features/account/form-texts.ts` | exact |
| `FE/src/shared/i18n/locales/{en,es}/library.json` (new), `common.json`, `legal.json`, `resources.ts` | config | - | `account.json` and its entry in `resources.ts` | exact |
| `FE/src/shared/legal/document-versions.ts` | config | - | itself, line 9 | exact |
| `FE/eslint.config.ts` with `tooling/proofs/` | config | - | block `user-app/i18n-imports`, lines 318-336, and `tooling/proofs/i18n-rules.test.ts` | exact |
| `FE/package.json`, `pnpm-lock.yaml`, `vitest.config.ts` | config | - | themselves | exact |
| `FE/src/features/library/*.test.tsx` with a harness (new) | test | request-response | `ways-in-section.test.tsx`, `screen-harness.tsx`, `screen-cases.tsx` | exact |
| `FE/e2e/library-*.spec.ts`, `e2e/library.ts` (new) | test | request-response | `FE/e2e/session.spec.ts`, `password-reset.spec.ts`, `account.ts` | exact |
| Docs: `src/backend/AGENTS.md`, records 0008 and 0009, project docs, `FE/docs/*` | doc | - | themselves, `src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md` | exact |

---

## Pattern Assignments: backend

### `BE/RC.Domain/` (new project)

**Analog:** `BE/RC.DAL.Abstractions/`. The whole project file is one line, because the shared build files bring the rest:

```xml
<Project Sdk="Microsoft.NET.Sdk"></Project>
```

Everything a new project needs, in one commit, or a check fails:

| Needed | Checked by |
|---|---|
| A `<Project Path="…" />` line in `ResumeConstructor.Core.slnx`, in the alphabetical place after `DAL.Abstractions` | `ArchitectureTests/Projects/ProjectDocumentationTests.cs` |
| `docs/README.md` with `## Responsibility`, `## Allowed dependencies`, `## Rules` | the same class |
| A list item `` - `ResumeConstructor.Core.Domain` `` under "Allowed dependencies" of **every** project that references it (DAL, DAL.Abstractions, Application, IntegrationTests) | the same class |
| `packages.lock.json` of Domain, and new lock files of every project that reaches it: DAL.Abstractions, DAL, Application, CompositionRoot, IntegrationTests | CI restores with `--locked-mode` |
| A row in `src/backend/AGENTS.md`, and the removal of "The one layer that is not created yet is Domain" there (line 30) | the docs links test; the sentence is for the reader |

`Application.Abstractions` and `API` may not name Domain. `DAL.Abstractions/docs/README.md` and
`Application/docs/README.md` hold a sentence that Domain "joins this list in the change that creates the project"; it
goes away in the same change. Coverage needs no change: the filter is `+ResumeConstructor.Core.*;-*Tests`.

### Entities: `BE/RC.Domain/Library/*`, `BE/RC.DAL/ChangeLog/*` (model, CRUD)

**Analog:** `BE/RC.DAL/Accounts/AccountConsent.cs:11-43`. A public constructor with every value, private setters, and a
private constructor for EF Core, last in the class:

```csharp
public AccountConsent(Guid accountId, DocumentKind kind, string version, DateTimeOffset acceptedAt)
{
    AccountId = accountId;
    Kind = kind;
    Version = version;
    AcceptedAt = acceptedAt;
}

/// <summary>Gets the id of the account that accepted the document.</summary>
public Guid AccountId { get; private set; }

[Obsolete(message: "For EF Core only.")]
private AccountConsent()
{
    Version = string.Empty;
}
```

Differences: an entity of Domain is `public`, and it has methods that change it. Domain references no EF Core package
(`PackageReferenceTests`), so mapping stays in DAL.

### Checks and limits: `BE/RC.Domain/Library/*`, `Text/*` (utility, transform)

**Analog:** `BE/RC.Application/Account/AccountRules.cs`: a static class of constants (`MaxEmailLength = 254`) and
functions that return the broken rule or `null` (`CheckEmail` returns `FieldErrorKind?`), with loops over characters and
no regular expression.

The e-mail contact needs the same e-mail rule, and Domain cannot reference Application. Safest default: move the rule
of the shape of an address to Domain and let `AccountRules.CheckEmail` call it, so there is one rule. A copy is not
acceptable. That makes `AccountRules.cs` a changed file, with `SignUpRulesTests.cs` as its unchanged proof.

### Mappings: `BE/RC.DAL/Library/*Mapping.cs` (config)

**Analog:** `BE/RC.DAL/Accounts/AccountConsentMapping.cs:11-34`

```csharp
internal sealed class AccountConsentMapping : IEntityTypeConfiguration<AccountConsent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AccountConsent> builder)
    {
        builder.ToTable(name: "account_consent");
        builder.HasKey(keyExpression: consent => new { consent.AccountId, consent.Kind, consent.Version })
                .HasName(name: "pk_account_consent");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: consent => consent.AccountId)
                .HasConstraintName(name: "fk_account_consent_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: consent => consent.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: consent => consent.Version)
                .HasColumnName(name: "version")
                .HasMaxLength(maxLength: VersionMaxLength)
                .IsRequired();
    }

    private const int VersionMaxLength = 64;
}
```

Every table, key, constraint, index and column is named by hand in snake_case. `Cascade` is for the account only; between
owned rows it is `NoAction` (RESEARCH, Pattern 2). Lengths come from the constants of Domain, not from new ones here.
`ApplyConfigurationsFromAssembly` finds the class, so the context needs no change for a mapping.

### `BE/RC.DAL/Persistence/ResumeDbContext.cs` (config)

**Analog:** itself, lines 14-48. Today's constructor takes only the options:

```csharp
public ResumeDbContext(DbContextOptions<ResumeDbContext> options)
        : base(options: options)
{
}
```

It has to keep working with no owner: `BE/RC.DAL/Persistence/DesignTimeContextFactory.cs`, the migrator, Identity, the key
ring and every test that uses `IDbContextFactory<ResumeDbContext>` make a context that way. A context without an owner
reads no owned row, so a test that counts rows uses `IgnoreQueryFilters`. The filter loop comes from RESEARCH, Pattern 1.

### `BE/RC.DAL/Library/LibraryStore.cs` (store, CRUD)

**Analogs:** the short-lived context of `BE/RC.DAL/Outbox/OutboxStore.cs`:

```csharp
public OutboxStore(IDbContextFactory<ResumeDbContext> contexts)
{
    _contexts = contexts;
}

await using ResumeDbContext context = await _contexts.CreateDbContextAsync(
        cancellationToken: cancellationToken);
```

and the five tries of `BE/RC.DAL/Accounts/AccountLoginStore.cs:180, 387-432`:

```csharp
private const int StoreAttempts = 5;

cancellationToken.ThrowIfCancellationRequested();
for (int tries = 1; tries <= StoreAttempts; tries++)
{
    Account? account = await FindAsync(accountId: accountId);
    if (account is null)
    {
        return Answer(outcome: LoginChangeOutcome.AccountMissing);
    }

    LoginChangeOutcome? outcome = null;
    try
    {
        outcome = await attempt(account);
    }
    catch (DbUpdateException) when (tries < StoreAttempts)
    {
        outcome = null;
    }
```

**Do not copy** the `_context.ChangeTracker.Clear()` of lines 411-417. The library opens a new context for every try, so a
change log of the lost try cannot be saved with the next one (RESEARCH, Patterns 3 and 4).

Production files have limits that fail the build: 500 lines, 20 methods and 15 fields per type
(`BE/.editorconfig:146-149`). One store for five kinds passes them easily, so split it by kind or by use from the start.

### Ports and results: `BE/RC.DAL.Abstractions/Library/`, `BE/RC.Application.Abstractions/Library/`

**Analogs:** `IAccountLoginStore.cs` with `LoginChangeResultDto.cs` and `LoginChangeOutcome.cs`; for the use case
`SetLanguageResultDto.cs` (an outcome and the field errors). An expected refusal is an outcome, never an exception.

`FieldErrorDto` takes the enum `AccountField`, and a library error needs a path such as `role.title`. So the library gets
its own error DTO. `FieldErrorDto` and `AccountField` stay as they are.

### `BE/RC.Application/Library/*Service.cs` (service, CRUD)

**Analog:** `BE/RC.Application/Account/SignInMethodsService.cs:39-75`. The port comes through the constructor, input is checked
before anything is read, and the outcome of the store wins:

```csharp
internal sealed class SignInMethodsService : ISignInMethodsService
{
    public SignInMethodsService(IAccountLoginStore loginStore, IOptions<AccountOptions> accountOptions)
    {
        _loginStore = loginStore;
        _accountOptions = accountOptions.Value;
    }
```

**Registration analog:** `BE/RC.Application/Account/AccountRegistration.cs`, an `internal static` extension with one
`services.AddScoped<IX, X>();` per use case, called in `ApplicationRegistration.cs` beside `services.AddAccount();`. In DAL
the line goes beside `services.AddSingleton<IOutboxStore, OutboxStore>();` (`DalRegistration.cs:64`), and the XML summary of
`DalRegistration.cs`, which lists the ports, grows with it.

### Read endpoint (controller, request-response)

**Analog:** `BE/RC.API/Account/SignInMethodsEndpoint.cs:37-86`

```csharp
app.MapGet(pattern: ApiRoutes.AccountSignInMethods, handler: HandleAsync)
        .WithName(endpointName: OperationName)
        .WithTags(AccountEndpoints.Tag)
        .RequireAuthorization()
        .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
        .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);

httpContext.Response.Headers.CacheControl = NoStore;
if (SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
{
    methods = await signInMethodsService.GetAsync(accountId: accountId, cancellationToken: cancellationToken);
}

if (methods is null)
{
    return await WayInAnswers.EndTheSessionAsync(
            authenticationService: authenticationService,
            httpContext: httpContext);
}
```

### Change endpoints (controller, CRUD)

**Analog:** `BE/RC.API/Account/LanguageEndpoint.cs:38-88`. The account id comes from the session only, never from the
route or the body:

```csharp
app.MapPut(pattern: ApiRoutes.AccountLanguage, handler: HandleAsync)
        .WithName(endpointName: OperationName)
        .WithTags(AccountEndpoints.Tag)
        .RequireAuthorization()
        .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
        .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
        .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);

return result.Outcome switch
{
    SetLanguageOutcome.Changed => TypedResults.NoContent(),
    SetLanguageOutcome.Invalid => ProblemResults.Validation(
            errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
    _ => await EndTheSessionAsync(authenticationService: authenticationService, httpContext: httpContext),
};
```

Two differences. The library adds `ProducesProblem` for 404 and 409. And `_ =>` must not end the session for the new
outcomes: only a missing account does that, so "not found" and "changed" are named arms of their own.

Use the shared `WayInAnswers.EndTheSessionAsync`, not the private copy of `LanguageEndpoint.cs:90-101`. One helper for all
library outcomes is the analog of `WayInAnswers.ToAnswerAsync`. The 404 is written by the endpoint with
`ProblemResults.Problem(statusCode, code)`: `Http/ProblemCodeTests.cs` proves that the framework's own 404 has no code.

**Group analog:** `BE/RC.API/Account/AccountEndpoints.cs:12-46`: `internal const string Tag = "account";` and one extension
`MapAccount` that calls `X.Map(app: app);` per endpoint. It is called in `ApiRegistration.cs:132`; `app.MapLibrary();` goes
under it, and the XML summary at line 108 grows. The tag `library` decides the folder of the generated client.

### Contract types

**Analogs:** `SessionResponseDto.cs` (members that may be `null`), `GoogleStartRequestDto.cs` (an optional member,
`string? returnTo = null`), `SessionState.cs` (an enum). The next problem code follows `ProblemCode.cs:68-70`:

```csharp
/// <summary>The Google sign-up cannot be finished, because the pending sign-up is missing or too old.</summary>
[JsonStringEnumMemberName("GoogleSignUpExpired")]
GoogleSignUpExpired = 12,
```

New codes start at 13. `ArchitectureTests/Types/ContractTypeTests.cs` allows only `*RequestDto`, `*ResponseDto`, enums and
constants, one public constructor over all properties, and enums with `Unknown = 0`. So a nested part of a request, such as a
run of text, is a `…RequestDto` too.

### Bans and their suppressions

The eight uses of today that the new entries of `build/BannedSymbols.Layers.txt` will report:

| File | Lines |
|---|---|
| `BE/RC.DAL/Accounts/AccountMailQueue.cs` | 102 |
| `BE/RC.DAL/Accounts/AccountRestartStore.cs` | 228, 249 |
| `BE/RC.DAL/Outbox/OutboxStore.cs` | 51, 72, 93, 103, 122 |

The entries and the suppressions are one commit, because the entry alone breaks the build. **Analog:**
`BE/RC.Application/Mail/OutboxWorker.cs:29-32`

```csharp
[SuppressMessage(
        category: "ApiDesign",
        checkId: "RS0030:Do not use banned APIs",
        Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
```

### Backend tests

- **Routes with a session:** copy `Account/LanguageTests.cs`. Accounts come from
  `Infrastructure/TestAccounts.cs`: `CreateVerifiedAsync(factory:, client:, email:)` and `SignInAsync(client:, email:)`. Two
  clients of one factory are two browsers. Addresses end in `example.test`.
- **Walk over all routes (`WrongUserTests`):** copy `RequestHeaderTests.cs:279-307`, which reads the endpoints of
  the host, so a route without a sample body fails instead of being forgotten.
- **Two writes at once:** `LanguageConcurrentWriteTests.cs` has the two cases to copy: one lost write answers well
  and keeps both changes, and a loss at every try ends after five. `WriteSeam.BeforeWrite` runs something just before a
  transaction starts; an interceptor that makes an insert fail is a sibling of `HeldTransactionInterceptor.cs`.
- **Model walk:** `TimeConventionTests.cs:43-54` is a loop over the properties of the model with an assertion per column.
- **Driver types:** `Microsoft.Data.Sqlite` may be named only in `DatabaseProvider.cs` and `ResumeApiFactory.cs`
  (`PackageReferenceTests`), so a new test never catches `SqliteException`.
- Test names have three parts, `Method_State_Expected` (`Sources/TestNameTests.cs`). Size limits do not apply to test
  projects (`BE/.editorconfig:163-170`).

---

## Pattern Assignments: frontend

### `FE/src/api/library-query.ts` (hook, request-response)

**Analog:** `FE/src/api/sign-in-methods-query.ts:24-52`, the query for data of one user, and "ask again after a change":

```typescript
export const signInMethodsQueryOptions = () =>
  queryOptions({
    queryKey: getGetSignInMethodsQueryKey(),
    queryFn: () => getSignInMethods(),
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    gcTime: 0,
    retry: false,
  });

export const askSignInMethodsAgain = async (queryClient: QueryClient): Promise<void> => {
  const options = signInMethodsQueryOptions();
  const theOneQuery = { queryKey: options.queryKey, exact: true } as const;
  await queryClient.cancelQueries(theOneQuery);
  await queryClient.invalidateQueries({ ...theOneQuery, refetchType: "none" });
  await queryClient.query(options);
};
```

If user data gets a common key prefix, this query changes its key too, and `sign-in-methods-query.test.ts` with it.

### `FE/src/api/library-calls.ts` (hook, CRUD)

**Analog:** `FE/src/api/account-calls.ts:46, 146-153`

```typescript
const sentOnce = { retry: false, gcTime: 0 } as const;

export const useSignIn = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignInMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: () => askSessionAgain(queryClient),
  });
};
```

`onSuccess` is awaited, so an error of the read after a good save rejects the call. The UI contract shows
`load.savedNotShown` for that, so the library has to tell the two failures apart. `sentOnce` is needed by both files: export
it from one place, do not copy it. Everything a feature uses goes through `FE/src/api/index.ts`.

### `FE/src/api/library-mock-scenarios.ts` (utility)

**Analog:** `FE/src/api/account-mock-scenarios.ts`, wired in `mock-worker.ts` (`startMockWorker`, `applyAccountMock`,
`resetMockScenarios`, `stopMockWorker`). A request to `/api/` with no handler fails the test, so `GET /api/library` needs a
default handler in the worker in the same change that adds the query. The problem answers use `statusOfProblemCode` (lines 229,
376): share that table, do not make a second one.

### Query client and the data of the last user

**Analog:** `FE/src/app/query-client.ts:33-47`, where the caches' `onError` holds the 401 rule. For a rule that listens to the
session, `FE/src/app/fresh-after-return.ts` is the shape: a function `startX(queryClient)` that returns its own
stopper, mounted in `app.tsx` by a component that renders nothing:

```typescript
const FreshAfterReturn = () => {
  useEffect(() => startFreshAfterReturn(queryClient), []);

  return null;
};
```

The tests to copy are `query-client.test.tsx` and `fresh-after-return.test.tsx`.

### Route, return address, header link

`router.tsx:208-213` (`createRoute` with `getParentRoute`, `path`, `component`), the page wrapped in `<RequireSession>`
(lines 142-146), the route added to `routeTree`, the path added to `return-path.ts:6-14`. The doc comment of the router counts
"Seven routes" and is changed with it. The header link, `account-nav.tsx:91-93`, comes before "Account" (UI contract):

```tsx
<Link to="/account" className={styles["item"]}>
  {t("header.account")}
</Link>
```

### Library page and its parts

| Part | Copy from | What to take |
|---|---|---|
| Page with the load block | `account-screen.tsx:56-64, 112-146` | `useKeptFailure`, the block with `aria-busy`, `FormMessage`, `TryAgainButton`; focus to the title only when `isOnPage()` |
| Section of the page | `ways-in-section.tsx`, `ways-in-section.module.css` | heading, status block, rows |
| Item with a form in place | `password-row.tsx` | `role="group"`, `noValidate`, `useErrorLines(formFields, refs)`, `FormMessage`, the order of focus |
| State of the page | `use-ways-in.ts` (411 lines) | one hook per concern; a function body has at most 60 lines (F-31) and no comment inside (F-32) |
| Texts of codes | `form-texts.ts:96-135` | total `Record` over the codes, so a new code fails the type check |

```tsx
<div className={styles["status"]} aria-busy={ask.isAsking}>
  <FormMessage {...message} />
  {hasFailed ? <TryAgainButton className={styles["retry"]} isWaiting={ask.isAsking} onPress={onTryAgain} /> : null}
</div>
```

The duplication check fails on a copied block of 6 lines, tests included (`FE/.jscpd.json`). So the five kinds of items share
one card, one action row and one form frame. A feature may not import another feature.

### Parts of `shared/ui`

**Select field:** `FE/src/shared/ui/text-field.tsx:40-64`; the same wiring around a `select`:

```tsx
const errorId = error === undefined ? undefined : `${inputId}-error`;
const hintId = hint === undefined ? undefined : `${inputId}-hint`;
const describedBy = [errorId, hintId].filter((lineId) => lineId !== undefined);
```

Share this wiring with the text field, because a copy is longer than 6 lines. Its look is the one of the language select,
`FE/src/shared/i18n/language-switcher.module.css`.

**Red button:** a fourth value of `ButtonVariant` (`button.tsx:8`) and one class in `button.module.css`. The outlined look
changes in the same file, so both go into one plan, with `button.test.tsx`. Each part is exported from
`FE/src/shared/ui/index.ts`.

### Import bans for the editor and for raw HTML

**Analog:** `FE/eslint.config.ts:318-336`

```typescript
name: "user-app/i18n-imports",
files: ["src/**/*.{ts,tsx}"],
ignores: ["src/shared/i18n/**"],
rules: {
  "no-restricted-imports": ["error", { paths: [/* … */], patterns: [/* … */] }],
  "no-restricted-syntax": ["error", { selector: translationLibraryImportCall, message: translationLibraryMessage }],
},
```

A second block with the same two rule names replaces this one without a word. So this block gets the new entries, and each
exempt folder gets a block that repeats the other bans (RESEARCH, Pitfall 7). Proof: `tooling/proofs/i18n-rules.test.ts` with
samples in `proofs/i18n-import/{clean,known-bad}`. A rule needs its heading in `docs/rules.md` and its row in
`docs/rule-matrix.md`, or `check:matrix` fails.

### Tests

- **Component:** `renderScreen(element, { path })` of `screen-harness.tsx` and the cases of `screen-cases.tsx`. Move them if
  the library uses them, because a test of a feature may not import another feature either. For the whole app:
  `openAppAt(...)` of `FE/src/app/app-harness.tsx`.
- **E2E:** `e2e/account.ts` has `makeVerifiedAccount` (364), `signIn` (351), `signOut` (323), `tabThrough`, `FocusStop`. Two
  users at once: `openGuardedContext(browser)` of `e2e/fixtures.ts:94`; a context opened any other way has no guard.

---

## Existing tests that pin a list or a count

"Red" means the phase turns it red. "Silent" means it stays green and proves nothing about the new part until extended.

### Backend (under `BE/`)

| Test | What it pins | Effect | Change it in the plan that |
|---|---|---|---|
| `RC.IntegrationTests/Account/AccountStoreTests.cs:666, 820-835` | `CountedTables = 6` against `context.Model.GetEntityTypes().Count()`, then six row counts | **Red** at the first mapping | adds a mapping, **every time** |
| `RC.IntegrationTests/Account/AccountRestartStoreTests.cs:313, 420, 458, 642` | `[1, 2, 0, 0, 1]` over five tables | Silent | no change needed |
| `RC.IntegrationTests/Persistence/TimeConventionTests.cs:161` | `_timeColumns`, seven names, each must exist; every time column uses the converter | Silent | adds time columns (`library_item`, `change_set`) |
| `RC.IntegrationTests/Persistence/MigrationChainTests.cs` | no pending change of the model; `Down` works | **Red** for a mapping without its migration | adds a mapping |
| `RC.IntegrationTests/Persistence/RawSqlBanTests.cs:66` | reads `BannedSymbols.txt` only, seventeen entries or more | Silent for the layer list | adds the bans; the layer list must be copied beside the assembly, as `RC.IntegrationTests.csproj:28` does |
| `RC.IntegrationTests/OpenApi/ProblemDocumentTests.cs:45, 151` | `_problemCodes`: exact names in order; the word "twelve" | **Red** | adds a problem code |
| same file, `:45, 167` | `_fieldErrorCodes`: exact five names | **Red** if a field code is added | adds a field code |
| `RC.IntegrationTests/OpenApi/ApiContractTests.cs` | the served document equals `FE/contract/api.json`; kebab-case paths under `/api/`; no `Unknown` | **Red** for every route, DTO or code | adds it; run `contract:write` in the same plan |
| `RC.IntegrationTests/Protection/RequestHeaderTests.cs:206, 302-307` | every changing route refuses a call without the header; the parameter value is `"1"` | **Red**: `1` does not match `{id:guid}` | adds the first route with an id; use a Guid |
| `RC.IntegrationTests/Hosting/HostSettingsTests.cs:323, 437` | privacy version `2026-12-draft-2` | **Red** | changes the policy |
| `RC.IntegrationTests/Infrastructure/TestAccounts.cs:40` | the same version, sent by every test sign-up | **Red**, in every test that signs up | changes the policy |
| `RC.IntegrationTests/Account/SignUpRulesTests.cs:356` | `EarlierPrivacyVersion = "2026-12-draft"`, an old name | Stays valid | no change needed |
| `RC.ArchitectureTests/Projects/ProjectDocumentationTests.cs` | projects on disk = solution file; docs and their dependency lists | **Red** | creates Domain |
| `RC.ArchitectureTests/Projects/PackageReferenceTests.cs` | EF Core in DAL only; the two files that may name the driver | Red if broken | - |
| `RC.ArchitectureTests/Types/ContractTypeTests.cs` | names and shape of contract types | Red if broken | adds DTOs |
| `RC.ArchitectureTests/Documentation/*` | every doc is reached by links; links resolve; template and unique number of a record | **Red** for an unlinked doc or record | adds docs |

How to count `CountedTables`: it counts **entity types, not tables**. Each class of a hierarchy counts, and so does an
abstract base that is mapped. With a library row, a profile, the base item and its four kinds, a change set and a change entry,
the number would be 15. Read the true number from the failing test. The new row counts need `IgnoreQueryFilters`,
because a context without an owner reads 0 and the "nothing was written" proof would prove nothing.

### Frontend (under `FE/`)

| Test or typed list | What it pins | Effect | Change it in the plan that |
|---|---|---|---|
| `src/api/generated-mocks.test.ts:14` `schemaOfMock` | exactly the five mock factories that end in `ResponseMock` | **Red** once the new module is listed | regenerates the client |
| same file, `:22` `mockModules` | the two mock modules, listed by hand | **Silent: a new module `library` is simply not checked** | regenerates the client |
| `src/api/account-mock-scenarios.ts:229` `statusOfProblemCode` | a status for every problem code | **Red** in the type check | regenerates with a new code |
| `src/features/account/form-texts.ts:123` `problemKeys` | an entry for every problem code except `LinkInvalid` | **Red** in the type check | the same |
| `src/features/account/form-texts.ts:96` `fieldErrorKeys` | an entry for every field code | Red only for a new field code | the same |
| `src/features/account/form-texts.test.ts` `ownProblemKeys`, `problemCases` | every other code gives no text of its own on an account page | Green if the new codes map to `undefined` there | moves the form parts |
| `src/api/account-mock-scenarios.test.ts:200-203` | 13 account calls, 12 without a body | Green if the library has its own module | - |
| `src/shared/i18n/locales.test.ts:5, 181` `accountKeys` | every key of `account.json`; 85 | **Red** if a text moves out of `account.json` | moves the form parts |
| same file, `:110, 190` `headerKeys` | the four `header.*` keys | **Red** | adds `header.library` |
| same file, `:112, 169` `marksWithText` | every text with a tag, over **all** files | **Red** if `library.json` has a tag; the UI contract has none | adds `library.json` |
| same file, `:101, 182` `legalKeys` | 24 keys, five sections per document | Green while only texts change | - |
| same file | no test of the keys of `library.json` | Silent | adds `libraryKeys` beside `accountKeys` |
| `src/app/return-path.test.ts:42-46` | `returnPaths` = all routes but the three for visitors | **Red** if only one of `router.tsx` and `return-path.ts` changes | adds the route |
| `src/app/account-nav.test.tsx:24-33`, and the rows of `headerLinks` | the controls of the header, in both languages | **Red** | adds the link |
| `src/app/sign-out.test.tsx:25` `items.signedIn` | `["Account", "Sign out"]` | **Red** | adds the link |
| `e2e/keyboard.spec.ts:44` `signedInHeaderStops` | the Tab order of the header | **Red, in the e2e job only** | adds the link |
| `e2e/google-keyboard.spec.ts:56` `memberHeader` | the same order, a second copy | **Red, in the e2e job only** | adds the link |
| `src/features/account/screen-harness.tsx` `appPaths` | the paths of the app, by hand | Silent; a link to `/library` in a test shows no marker | adds the route |
| `src/features/legal/legal-screens.test.tsx:22, 28, 49, 198` | five sections; `googleFacts`, the facts about Google in the policy; the privacy version | **Red** for the version; red for a fact if the new text drops its words | changes the policy |
| `src/api/account-calls.test.ts:117, 169`, `src/api/http-client.test.ts:21`, `e2e/sign-up.spec.ts:57` | privacy version | `sign-up.spec.ts` **red**; change all three together | changes the policy |
| `tooling/document-versions.test.ts` | the app's version = the backend's `appsettings.json:33` | **Red** if only one side changes | changes the policy |
| `tsconfig.app.json:32-33`, `tsconfig.test.json:11-12` | test helpers by path | **Red** in the type check if a helper moves or is added | moves or adds a helper |
| `pnpm run generate:check` | the generated folders = the output of orval | **Red** for a contract without `generate` | changes the contract |
| `pnpm run check:matrix` | each rule has a heading, a row and a proof that exists by name | **Red** | adds F-39, F-40, or renames a cited test |
| `pnpm run check:translations` | the two languages have the same files, keys and placeholders | **Red** for one language alone | adds texts |
| `tooling/toolchain.ts:129` | no `minimumReleaseAge` in the workspace file | Red if the editor packages are let in that way | adds the packages |

One policy change is one plan, with these files: `BE/RC.CompositionRoot/appsettings.json:33`, its `docs/README.md:106`,
`HostSettingsTests.cs`, `TestAccounts.cs`, `FE/src/shared/legal/document-versions.ts:9`, both `legal.json`,
`legal-screens.test.tsx`, `account-calls.test.ts`, `http-client.test.ts`, `e2e/sign-up.spec.ts`.

### Words and counts in docs (no test sees them)

`src/backend/AGENTS.md:30`; `src/backend/docs/code-architecture.md:60, 66-67, 521`;
`src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md:49-50`; `BE/RC.DAL/docs/README.md:16` ("six tables"),
`:21`, `:89`; `BE/RC.DAL.Abstractions/docs/README.md:11, 26`; `BE/RC.API/docs/README.md:23, 384`;
`BE/RC.API.Abstractions/docs/README.md:14`; `BE/RC.IntegrationTests/docs/README.md:6, 19, 55`; `BE/build/README.md`;
`FE/docs/README.md:52` ("seven account pages"), `:57-64` (the form helpers by name); `FE/docs/rule-matrix.md:58`, the row
F-14, which names `src/features/account/use-form-request.ts`, `use-asked-request.ts` and `use-ways-in.ts`.

---

## Parts of `src/features/account` that move

Target: `FE/src/shared/forms/`, with an `index.ts`. All paths here are in `FE/src/features/account/`. Nothing outside this
folder imports these files, apart from the two tsconfig lists and the names in the docs. The feature's `index.ts` exports
only the seven screens, so no importer outside changes.

| File | General part, moves | Account part, stays | Files that import it |
|---|---|---|---|
| `use-form-request.ts` (245 lines) | `FormRequestOutcome` 18-22, `ProgressKey` 27, `SuccessKey` 33-38, `displayOf` 111-114, `outcomeOf` 116-130, `useProblemProps` 140-152, `useMessage` 163-183, `useFormRequest` 203-245 | the namespace `account`, which `useProblemProps` names; it becomes an argument | `use-asked-request.ts`, `use-error-lines.ts`, `use-ways-in.ts`, `ways-in-claims.ts`, `email-request-form.tsx`, `google-block.tsx`, `google-sign-up-screen.tsx`, `inbox-view.tsx`, `reset-password-screen.tsx`, `sign-in-resend.tsx`, `sign-in-screen.tsx`, `sign-up-form.tsx`, `verify-email-screen.tsx`, `use-form-request.test.tsx` |
| `use-error-lines.ts` (124) | `FieldErrorsOf` 15, `FieldInputs` 22, `useErrorLines` 88-124 | `useTranslation("account")` and `fieldErrorText`; they become arguments | `email-request-form.tsx`, `google-sign-up-screen.tsx`, `password-row.tsx`, `reset-password-screen.tsx`, `sign-in-screen.tsx`, `sign-up-form.tsx`, `use-error-lines.test.tsx` |
| `form-texts.ts` (292) | `RequestKey` 44, `FormProblem` 61-69, `requestKeys` 152-157, `requestProblem`, `failedProblem`, `fieldErrorsOfPage` 244-259, `toFormProblem` 280-292 | `AccountField` 8, `AccountPage` 13, `FieldErrorKey` 18-25, `ProblemKey` 30-39, `fieldErrorKeys` 96-113, `problemKeys` 123-135, `linkProblemKeys` 141-150, `pageFields` 162-171 | `use-asked-request.ts`, `use-error-lines.ts`, `use-form-request.ts`, `email-request-form.tsx`, `inbox-view.tsx`, `verify-email-screen.tsx`, `form-texts.test.ts`, `use-form-request.test.tsx` |
| `field-checks.ts` (100) | `FieldError` 8-14, `required`, `isAddress` and `checkEmail` 37-64 (the e-mail contact needs them) | the checks of the passwords and of the consent | `form-texts.ts`, `use-error-lines.ts`, `email-request-form.tsx`, `google-sign-up-screen.tsx`, `new-password-field.tsx`, `password-row.tsx`, `reset-password-screen.tsx`, `sign-in-screen.tsx`, `sign-up-form.tsx`, `field-checks.test.ts`, `form-texts.test.ts` |
| `use-asked-request.ts` (77) | `AskedRequest` 13-24, `useKeptFailure` 40-48, `useAskedMessage` 63-77 | nothing | `use-ways-in.ts`, `account-screen.tsx`, `google-sign-up-screen.tsx`, `ways-in-section.tsx` |
| `try-again-button.tsx` | all | nothing | `account-screen.tsx`, `google-sign-up-screen.tsx`, `verify-email-screen.tsx`, `ways-in-section.tsx` |
| `use-is-on-page.ts` | all | nothing | `use-google-trip.ts`, `account-screen.tsx`, `google-sign-up-screen.tsx`, `verify-email-screen.tsx` |
| `use-notice-message.ts` | `afterNextPaint` only, if the library moves focus late | the rest | `use-ways-in.ts`, `google-notice.tsx` |

RESEARCH names the first four only. The library page cannot build its load block without `use-asked-request.ts`,
`try-again-button.tsx` and `use-is-on-page.ts`, and the UI contract counts "Try again" and the status block among the parts
that move.

Points that decide whether the move works:

- `FieldInputs` allows `HTMLInputElement` only. A select and the editor need `HTMLElement`; all it uses is focus.
- `shared/forms` may not import `features/account`, so the types `AccountPage` and `AccountField` leave the
  signatures: the page's map of texts is passed in.
- Texts used by the moved parts (such as a progress text of `account.json`) either stay as arguments or move to
  `common.json`. Staying is the safest default: it leaves `accountKeys` and the 85 untouched.
- The move is a plan of its own, before the library's forms, with no change of behaviour: every account test stays green with
  changed import lines only.

Test helpers, if the library's tests use them:

| Helper | Files that import it |
|---|---|
| `screen-harness.tsx` and `screen-cases.tsx` | the tests of `account-screen`, `email-request-form`, `forgot-password-screen`, `google-block`, `google-sign-up-screen`, `inbox-view`, `reset-password-screen`, `sign-in-screen`, `sign-up-screen`, `verify-email-screen`, `ways-in-section` |
| `screen-harness.tsx` only | `account-pages.test.tsx`, `link-fragment.test.tsx` |
| `screen-cases.tsx` only | `use-form-request.test.tsx` |

Both are listed by path in `FE/tsconfig.app.json:32-33` and `FE/tsconfig.test.json:11-12`, and named in
`FE/docs/README.md:64`.

---

## Files that two plans of one wave would both touch

In one wave, each row belongs to one plan. Where two plans need it, they go into different waves.

| File or group | Who wants it |
|---|---|
| `BE/ResumeConstructor.Core.slnx`, all `packages.lock.json` | the new project, every new reference |
| `BE/RC.DAL/Persistence/ResumeDbContext.cs` | the owner filter, the change log |
| `BE/RC.DAL/Migrations/` with the snapshot | every mapping; two migrations of one wave conflict in the snapshot |
| `BE/RC.IntegrationTests/Account/AccountStoreTests.cs`, `Persistence/TimeConventionTests.cs` | every mapping |
| `BE/RC.DAL/DalRegistration.cs`, `BE/RC.DAL/docs/README.md` | the opener, the stores, the log |
| `BE/build/BannedSymbols.Layers.txt`, `BE/RC.IntegrationTests/RC.IntegrationTests.csproj` | the bans, the reference to Domain |
| `BE/RC.DAL/Library/` store and its port | every kind of item |
| `BE/RC.Application/ApplicationRegistration.cs`, `LibraryRegistration.cs` | every use case |
| `BE/RC.API.Abstractions/ApiRoutes.cs`, `Problems/ProblemCode.cs` | every group of routes |
| `BE/RC.API/ApiRegistration.cs`, `LibraryEndpoints.cs`, the library's answer helper | every group of routes |
| `BE/RC.IntegrationTests/OpenApi/ProblemDocumentTests.cs`, `Protection/RequestHeaderTests.cs`, the sample bodies of `WrongUserTests` | every group of routes |
| `FE/contract/api.json`, `FE/src/api/generated/**`, `FE/src/api/generated-mocks.test.ts` | **every** backend plan that adds a route, DTO or code |
| `FE/src/features/account/form-texts.ts`, `FE/src/api/account-mock-scenarios.ts` | the new problem codes (type check) **and** the move of the form parts |
| `FE/src/api/index.ts`, `mock-worker.ts`, the library's calls and mocks | every frontend plan on the api |
| `FE/src/shared/i18n/locales/{en,es}/*.json`, `resources.ts`, `locales.test.ts` | every screen part, the header, the policy |
| `FE/src/app/router.tsx`, `return-path.ts`, `account-nav.tsx` with its tests, both keyboard specs | the route, the link |
| `FE/src/app/query-client.ts`, `app.tsx` | the rule for user data |
| `FE/src/shared/ui/index.ts`, `button.tsx`, `button.module.css` | select field, red button, text for screen readers |
| `FE/eslint.config.ts`, `FE/docs/rules.md`, `FE/docs/rule-matrix.md` | the editor ban, the raw HTML ban; the matrix also changes with the move (row F-14) |
| `FE/package.json`, `pnpm-lock.yaml`, `vitest.config.ts` | the editor packages |
| `FE/tsconfig.app.json`, `tsconfig.test.json` | every new or moved test helper |
| `FE/src/features/library/library-screen.tsx`, its `index.ts` and its state hook | every part of the page |
| `FE/e2e/library.ts` | every library spec |
| `src/backend/AGENTS.md`, `src/backend/docs/code-architecture.md`, `src/backend/docs/testing.md`, `FE/docs/README.md` | every plan with docs |

Ways to avoid the conflicts:

- One plan adds **all** routes' constants, DTOs and problem codes, with endpoints, and writes the contract and the client once. If the
  routes need two plans, they are in two waves.
- One plan makes all mappings and the one migration, with `CountedTables`.
- One early plan writes both `library.json` files with all texts 114-244 of the UI contract. The screen plans then only read them.
- One plan makes the three parts of `shared/ui`.
- A plan that adds a problem code also owns `form-texts.ts` and `account-mock-scenarios.ts`, so it is not in the wave of the move.
- A backend plan that changes the contract leaves `pnpm typecheck` red until the client is generated. Both belong to one plan.

---

## Shared Patterns

### The account of a request
**Source:** `SessionAuthentication.TryGetAccountId`, used at `BE/RC.API/Account/LanguageEndpoint.cs:72` and `SignInMethodsEndpoint.cs:67`
**Apply to:** every library endpoint. `RequireAuthorization()` on the route, the id from the principal, and the id handed down as `accountId`.

### Error answers
**Source:** `BE/RC.API/Problems/ProblemResults.cs`: `Problem(statusCode:, code:)` and `Validation(errors:)`
**Apply to:** every refusal. No text for a user and no name of another person's item in a problem. A row of another user and a row that does not exist give the same 404.

### Outcomes, not exceptions
**Source:** `SetLanguageOutcome`, `LoginChangeOutcome`
**Apply to:** ports, use cases, endpoints. Only a failure nobody expected is thrown, and it answers 500.

### C# style
Named arguments on every call, `internal sealed` by default, private members under public ones, private fields as `_name`, XML docs on every type and public member, no primary constructors in the analogs, time from `TimeProvider`, ids from `Guid.CreateVersion7(timestamp: now)`.

### Request errors in the app
**Source:** `FE/src/api/request-display-state.ts` `toRequestDisplayState`, through `use-form-request.ts`
**Apply to:** every library form, delete and move. A screen never shows `title` or `detail` of a problem.

### Logs
**Source:** `BE/RC.IntegrationTests/Account/SecretLogTests.cs`
**Apply to:** the library flow: no name, contact, company or bullet in any log entry at any level.

### Frontend style
Arrow-function components, `readonly` props with a doc line each, CSS modules read as `styles["name"]`, `cond ? a : null`, TSDoc on exports, no comment in a body, at most 60 lines per body, texts only through `t()`.

---

## No Analog Found

Use the patterns of `04-RESEARCH.md` and the looks of `04-UI-SPEC.md` for these.

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `BE/RC.Domain/Dates/` partial date | model | transform | No value of a year with an optional month exists |
| `BE/RC.DAL/ChangeLog/` capture inside `SaveChanges` | service | event-driven | No override of a save and no log of changes exist (RESEARCH, Pattern 3) |
| `FE/src/shared/formatted-text/` editor | component | event-driven | No rich text input, paste rule or lazy chunk exists (RESEARCH, Pattern 7) |
| Order buttons of a list | component | CRUD | No list can be reordered, and no screen changes before its answer |
| Delete question in the item | component | CRUD | No screen asks before a change |
| Choice after a 409 | component | CRUD | No screen handles a version conflict |
| `BE/RC.DAL/Library/` mapping of the item hierarchy, with the two named query filters | config | CRUD | The model has no hierarchy and no filter; only the style of `AccountConsentMapping.cs` carries over (RESEARCH, Patterns 1 and 2) |

## Metadata

**Analog search scope:** `src/backend/resume-constructor-core` (all projects, tests and `build/`), `src/backend/docs`, `src/frontend/user-app` (`src`, `e2e`, `tooling`, `docs`, configs), `.github/workflows`
**Method:** reading and searching only; no build and no test was run
**Tracked source:** the analogs are files of the repository's tracked source folders; no generated mirror is named
**Pattern extraction date:** 2027-01-01
