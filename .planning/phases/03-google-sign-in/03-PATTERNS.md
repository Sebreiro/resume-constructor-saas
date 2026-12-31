# Phase 3: Google sign-in - Pattern Map

**Mapped:** 2026-12-31
**Files analyzed:** 82 entries (38 new files or file groups, 44 changed files or file groups)
**Analogs found:** 79 / 82 (3 new entries have no close analog)

How to read this document:

- Every analog path is a tracked file of this repository (checked with `git ls-files`). Line numbers are those of
  the branch `feature/03-google-sign-in` at commit `e60ae4f`.
- Backend paths are relative to `src/backend/resume-constructor-core/`, with the prefix `ResumeConstructor.Core.`
  left out of the folder name: `API/Account/SignInEndpoint.cs` is
  `src/backend/resume-constructor-core/ResumeConstructor.Core.API/Account/SignInEndpoint.cs`.
- Web app paths are relative to `src/frontend/user-app/`.
- The names of new files are proposals. CONTEXT.md leaves the names to the plan; the analog and the pattern stay
  the same under another name.
- Two corrections to the inputs, found while reading the code:
  - The folder of the data-access ports is `DAL.Abstractions/Account/` (singular). The implementation folder is
    `DAL/Accounts/` (plural). RESEARCH.md writes `DAL.Abstractions/Accounts/` in its structure sketch.
  - `PublicAddressOptions` is `internal` to Application (`Application/Mail/PublicAddressOptions.cs:9`), so API and
    the stand-in cannot read it. Each binds the section `App` itself, as `MailCatcherOptions` binds two sections.

## File Classification

### New files

| # | New file (proposed name) | Role | Data flow | Closest analog | Match |
|---|--------------------------|------|-----------|----------------|-------|
| N1 | `Integration.Abstractions/Identity/IIdentityProvider.cs` | port | request-response | `Integration.Abstractions/Mail/IMailSender.cs` | exact |
| N2 | `Integration.Abstractions/Identity/*Dto.cs` (the request, the redemption, the outcome, the identity) | model | transform | `Integration.Abstractions/Mail/MailMessageDto.cs` | exact |
| N3 | `Integration.Google/ResumeConstructor.Core.Integration.Google.csproj` | config | — | `Integration.MailCatcher/ResumeConstructor.Core.Integration.MailCatcher.csproj` | exact |
| N4 | `Integration.Google/GoogleRegistration.cs` | config (registration) | — | `Integration.MailCatcher/MailCatcherRegistration.cs` | exact |
| N5 | `Integration.Google/GoogleOptions.cs` | config (options) | — | `Integration.MailCatcher/MailCatcherOptions.cs` | exact |
| N6 | `Integration.Google/GoogleOptionsValidator.cs` | config (start rule) | — | `Integration.MailCatcher/MailCatcherOptionsValidator.cs` + `Application/Mail/PublicAddressOptionsValidator.cs` | exact |
| N7 | `Integration.Google/GoogleIdentityProvider.cs` (the client) | service (adapter) | request-response over HTTP | `Integration.MailCatcher/LocalMailCatcher.cs` | role-match |
| N8 | `Integration.Google/FactoryDocumentRetriever.cs`, `ProviderConfigurationCache.cs` | utility | request-response, cache | none in the codebase | none |
| N9 | `Integration.Google/GoogleWarmUp.cs` (loads the document once in `StartedAsync`) | hosted service | event-driven | `DAL/Persistence/DatabaseMigrator.cs` | role-match |
| N10 | `Integration.Google/GoogleHealthCheck.cs` | health check | request-response | `Integration.MailCatcher/MailCatcherHealthCheck.cs` | exact |
| N11 | `Integration.Google/GoogleLog.cs` | utility (log) | — | `Integration.MailCatcher/MailCatcherLog.cs` | exact |
| N12 | `Integration.Google/docs/README.md` | doc | — | `Integration.MailCatcher/docs/README.md` | exact |
| N13 | `Integration.GoogleStandIn/ResumeConstructor.Core.Integration.GoogleStandIn.csproj` | config | — | `Integration.MailCatcher/…MailCatcher.csproj` | exact |
| N14 | `Integration.GoogleStandIn/GoogleStandInRegistration.cs` (services and routes) | config (registration) | — | `Integration.MailCatcher/MailCatcherRegistration.cs` + `API/ApiRegistration.cs` (`UseApi`) | role-match |
| N15 | `Integration.GoogleStandIn/GoogleStandInOptions.cs` | config (options) | — | `Integration.MailCatcher/MailCatcherOptions.cs` (two sections) | exact |
| N16 | `Integration.GoogleStandIn/` provider state, token signer, the five route handlers, the authorize page | service + route | request-response | `Integration.MailCatcher/LocalMailCatcher.cs` (a local stand-in on the clock port); routes: `API/Account/SessionEndpoint.cs` | partial |
| N17 | `Integration.GoogleStandIn/docs/README.md` | doc | — | `Integration.MailCatcher/docs/README.md` | exact |
| N18 | `API.Abstractions/Account/` six contract types: the start request and answer, the pending sign-up answer, the Google sign-up request, the sign-in-methods answer, the set-password request; the purpose enum | model (contract) | request-response | `API.Abstractions/Account/SignUpRequestDto.cs`, `SessionResponseDto.cs`, `SessionState.cs` | exact |
| N19 | `API.Abstractions/Account/GoogleResultCodes.cs` (the callback's `google=<code>` names) | model (constants) | — | `API.Abstractions/ApiRoutes.cs`, `ApiHeaders.cs` | role-match |
| N20 | `API/Account/GoogleStartEndpoint.cs` | route | request-response | `API/Account/SignInEndpoint.cs` (limit, body) + `SessionEndpoint.cs` (`Ok<T>`) | exact |
| N21 | `API/Account/GoogleCallbackEndpoint.cs` | route | request-response, redirect | `API/Account/SignInEndpoint.cs` (issues the cookie) | partial |
| N22 | `API/Account/GooglePendingSignUpEndpoint.cs`, `SignInMethodsEndpoint.cs` | route | request-response (read) | `API/Account/SessionEndpoint.cs` | exact |
| N23 | `API/Account/GoogleSignUpEndpoint.cs` | route | CRUD (create) | `API/Account/SignUpEndpoint.cs` + `SignInEndpoint.cs` | exact |
| N24 | `API/Account/GoogleUnlinkEndpoint.cs`, `SetPasswordEndpoint.cs`, `RemovePasswordEndpoint.cs` | route | CRUD (update) | `API/Account/LanguageEndpoint.cs` + `SignInEndpoint.cs` | exact |
| N25 | `API/Account/` the protected-cookie helper and the two cookie payload records | utility | transform | `API/Session/SessionCookieSetup.cs` (attributes only) | none |
| N26 | `API/Account/GoogleFlowOptions.cs` + validator (the two lifetimes, `App:PublicAddress`) | config (options) | — | `API/Session/SessionOptions.cs`, `SessionOptionsValidator.cs`, `API/Protection/RateLimitOptions.cs` | exact |
| N27 | `API/Protection/GoogleStartLimitPolicy.cs`, `GoogleCallbackLimitPolicy.cs`, `GoogleSignUpLimitPolicy.cs` | middleware (limit) | request-response | `API/Protection/SignUpLimitPolicy.cs` | exact |
| N28 | `Application.Abstractions/Account/` use-case ports, outcome enums, result DTOs (Google start, callback, Google sign-up, ways in) | port + model | request-response | `Application.Abstractions/Account/ISignUpService.cs`, `SignUpOutcome.cs`, `SetLanguageResultDto.cs` | exact |
| N29 | `Application/Account/` the use cases: Google sign-in (the linking rule), Google sign-up, ways in | service | CRUD | `Application/Account/SignUpService.cs`, `SessionService.cs`, `EmailVerificationService.cs` | exact |
| N30 | `DAL.Abstractions/Account/IAccountLoginStore.cs` + its DTOs and outcome enums | port + model | CRUD | `DAL.Abstractions/Account/IAccountSignInStore.cs`, `LinkOutcome.cs`, `NewAccountDto.cs` | exact |
| N31 | `DAL/Accounts/AccountLoginMapping.cs` | model (mapping) | — | `DAL/Accounts/AccountConsentMapping.cs` | exact |
| N32 | `DAL/Accounts/AccountLoginStore.cs` | store | CRUD | `DAL/Accounts/AccountLinkStore.cs`, `AccountStore.cs` | exact |
| N33 | `DAL/Migrations/<timestamp>_AccountLogins.cs` + its `.Designer.cs` | migration | — | `DAL/Migrations/20261231011654_Accounts.cs` | exact |
| N34 | `IntegrationTests/Google/*Tests.cs` and `IntegrationTests/Infrastructure/GoogleFlow.cs` (the flow helper) | test | request-response | `IntegrationTests/Infrastructure/TestAccounts.cs`, `Session/SessionStampTests.cs`, `Mail/LocalMailCatcherTests.cs`, `Mail/MailSettingsTests.cs`, `Protection/RateLimitTests.cs`, `Account/AccountLinkStoreTests.cs` | exact |
| N35 | `src/backend/docs/decisions/0007-…md`; optionally `docs/architecture/decisions/0005-…md` | doc | — | `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md` | exact |
| N36 | `src/api/sign-in-methods-query.ts` and `src/api/leave-for-provider.ts` (+ tests) | hook / utility | request-response | `src/api/session-query.ts`; the leave helper has none | exact / none |
| N37 | `src/features/account/`: `consent-label.tsx`, `google-block.tsx`, `google-result.ts`, `google-sign-up-screen.tsx`, `sign-in-methods-section.tsx` (+ its rows), their `*.module.css` and `*.test.tsx` | component | request-response | `sign-up-form.tsx`, `sign-in-resend.tsx`, `form-texts.ts`, `verify-email-screen.tsx`, `account-screen.tsx` and their tests | exact |
| N38 | `e2e/google-sign-in.spec.ts` (one or more specs) | test (browser) | request-response | `e2e/sign-up.spec.ts`, `e2e/session.spec.ts`, `e2e/keyboard.spec.ts` | exact |

### Changed files

| # | Changed file | The existing pattern the change follows |
|---|--------------|------------------------------------------|
| C1 | `Directory.Packages.props` | The transitive pin with its comment at lines 37-38 ("Pinned transitively: …") |
| C2 | `ResumeConstructor.Core.slnx` | One `<Project Path=…/>` line per project, alphabetical (lines 10-11) |
| C3 | `CompositionRoot/ResumeConstructor.Core.CompositionRoot.csproj` | One `ProjectReference` per implementation project (line 10) |
| C4 | `CompositionRoot/Program.cs` | One `builder.Services.AddX()` per project (lines 9-12); the stand-in's map call goes after `app.UseApi()` (line 16) |
| C5 | `CompositionRoot/appsettings.json` | The `RateLimits` entries (lines 35-52); a section with defaults that are not secret (`Session`, lines 16-20) |
| C6 | `CompositionRoot/appsettings.Development.json` | Local-only values (lines 5-18: `App`, `Mail`, `MailCatcher`) |
| C7 | `CompositionRoot/docs/README.md`, `IntegrationTests/docs/README.md`, and the `docs/README.md` of `API`, `API.Abstractions`, `Application`, `Application.Abstractions`, `DAL`, `DAL.Abstractions`, `Integration.Abstractions` | The sections Responsibility, Allowed dependencies, Rules of `Integration.MailCatcher/docs/README.md` |
| C8 | `IntegrationTests/ResumeConstructor.Core.IntegrationTests.csproj` | The reference to an implementation project that tests reach by internals |
| C9 | `API.Abstractions/ApiRoutes.cs` | One documented constant per route (lines 17-56) |
| C10 | `API.Abstractions/Problems/ProblemCode.cs` | A member with `[JsonStringEnumMemberName]` and the next number (lines 44-52); new ones start at 9 |
| C11 | `API/Account/AccountEndpoints.cs` | One `XEndpoint.Map(app: app);` per route (lines 24-32) and the summary sentence |
| C12 | `API/ApiRegistration.cs` | `ConfigureRateLimiter` (lines 215-224), `AddRequestLimits` (183-195), `AddSession` (197-208) for a new options class |
| C13 | `API/Protection/RateLimitOptions.cs`, `RateLimitOptionsValidator.cs` | One `RateLimitEntryOptions` property per limit (lines 14-30); one `AddUnlessPositive` call per limit (23-32) |
| C14 | `API/Protection/ClientAddressLimitPolicy.cs` | `OnRejected => Reject` (line 26, 87-90); the callback needs an answer of its own (see N27) |
| C15 | `API/Account/FieldErrorMapping.cs` | `MemberNameOf` (lines 38-52) only if a new field name is added |
| C16 | `Application/Account/AccountRegistration.cs` | One `AddScoped<IPort, Service>()` per use case (lines 32-37) |
| C17 | `Application/Account/SignUpService.cs` | `TellTheOwnerAsync` (lines 153-166): the branch for a known, unverified address |
| C18 | `Application/Account/EmailVerificationService.cs` | `VerifyAsync` (lines 44-62) with `AccountMailRequest.QueueAsync` |
| C19 | `Application/Mail/Texts/en.json`, `es.json` | The existing "account exists" text keys |
| C20 | `DAL.Abstractions/Account/IAccountStore.cs` (and `NewAccountDto.cs` if the password becomes optional) | The documented port methods (lines 28-97) |
| C21 | `DAL/Accounts/AccountStore.cs` | `CreateAsync` (lines 48-84): one transaction around the user manager's saves; the class comment (line 20) |
| C22 | `DAL/Accounts/AccountSignInStore.cs` | `Verify` with `NobodysHash` (lines 142-158): the work of one check for an account without a hash |
| C23 | `DAL/Accounts/AccountLinkStore.cs` | `ConfirmEmailAsync` (lines 38-52) if the "no way in" answer is decided in DAL |
| C24 | `DAL/DalRegistration.cs` | `AddAccounts` (lines 78-97): one `AddScoped` per store |
| C25 | `DAL/Migrations/ResumeDbContextModelSnapshot.cs` | Generated by the tool, never by hand (backend record 0004) |
| C26 | `IntegrationTests/Infrastructure/ResumeApiFactory.cs` | `UseTestSettings` (lines 124-138), `_rateLimits` (line 117) |
| C27 | `IntegrationTests/Health/HealthEndpointTests.cs` | The pinned list (lines 251-254) and the name constants (262-263) |
| C28 | `IntegrationTests/Hosting/HostSettingsTests.cs` | `_localOnlyKeys` (lines 181-188), `_rateLimits` (line 190) |
| C29 | `IntegrationTests/Persistence/HostProcessTests.cs` | `AddLocalOnlySettings` (lines 109-116) |
| C30 | `IntegrationTests/Account/SignUpKnownAddressTests.cs` | The test at line 145 is replaced; its neighbours at 70, 92, 119, 174 keep their shape |
| C31 | `IntegrationTests/OpenApi/ProblemDocumentTests.cs` | The pinned list of codes |
| C32 | `IntegrationTests/Account/SecretLogTests.cs` | `AccountFlow_FromSignUpToSignOut_LogsNoSecret` (line 43) |
| C33 | `contract/api.json`, `src/api/generated/**` | Regenerated by `pnpm run contract:write` and `pnpm run generate`, never edited |
| C34 | `src/api/account-calls.ts` (+ test) | `useSignIn` with `askSessionAgain` (lines 42-47, 103-110); `sentOnce` (line 29) |
| C35 | `src/api/account-mock-scenarios.ts` (+ test) | `accountOperationNames` (11-20), `defaultAccountMock` (127-139), `callHandlerFactories` (281-292), `sessionHandler` (334-344) |
| C36 | `src/api/index.ts` | The export lists (lines 1-44) |
| C37 | `src/api/generated-mocks.test.ts` | `schemaOfMock` (lines 11-14) |
| C38 | `src/app/router.tsx`, `src/app/return-path.test.ts` | `readSignInSearch` (lines 32-33), `SignUpPage` (42-46), `createRoute` (97-108), `routeTree` (134-144); `visitorOnlyPaths` (test line 8) |
| C39 | `src/features/account/sign-in-screen.tsx`, `sign-up-form.tsx`, `sign-up-screen.tsx` (+ tests) | The block under the form (`sign-in-screen.tsx:170-173`) |
| C40 | `src/features/account/account-screen.tsx`, `account-screen.module.css` (+ test) | `SessionStatus`, `AccountPair`, `useKeptFailure` (lines 55-125) |
| C41 | `src/features/account/form-texts.ts`, `use-form-request.ts`, `screen-harness.tsx`, `index.ts` | `AccountPage` (line 13), `problemKeys` (117-129), `pageFields` (150-157); `appPaths` (harness 17-27) |
| C42 | `src/shared/i18n/locales/{en,es}/account.json`, `legal.json`; `src/shared/legal/document-versions.ts`; `src/shared/ui/password-field.tsx`, `button.module.css` | The translation files in two languages; the constant at `document-versions.ts:7-10` |
| C43 | `vite.config.ts`, `playwright.config.ts`, `e2e/account.ts`, `e2e/fixtures.ts` (comment), the existing specs that take the one `status` of a page | `proxy` (vite 18-20); `accountSettings` (playwright 23-33); `texts` and the shared steps (`e2e/account.ts:32-44`, 182-245) |
| C44 | Docs: root `README.md`, `src/backend/AGENTS.md`, `src/backend/docs/code-architecture.md`, `testing.md`, `decisions/0005-…md`, `docs/architecture/decisions/0003-…md`, `0004-…md`, `src/frontend/AGENTS.md`, `src/frontend/user-app/docs/README.md`, `rules.md`, `rule-matrix.md`, `decisions/0002-…md`, `.planning/QUESTIONS.md` | The "Amended by" note of record 0003 (lines 5-6); the documentation rules of `docs/workflow/documentation.md` |

## Pattern Assignments

### Backend: the port (N1, N2)

**Analog:** `Integration.Abstractions/Mail/IMailSender.cs` (20 lines) and `Mail/MailMessageDto.cs` (46 lines).

The port names no vendor type, documents every member, and lives in a folder named for its subject. The project
file is empty (`Integration.Abstractions/…csproj` is two lines), so the port may use base-library types only.

**Port shape** (`IMailSender.cs:10-20`):
```csharp
public interface IMailSender
{
    /// <summary>…</summary>
    /// <param name="message">The e-mail to send.</param>
    /// <param name="cancellationToken">A token that cancels the call before the e-mail is sent.</param>
    /// <returns>A task that completes when the e-mail is sent.</returns>
    Task SendAsync(MailMessageDto message, CancellationToken cancellationToken);
}
```

**DTO shape** (`MailMessageDto.cs:4-30`): a `public sealed class` with the suffix `Dto`, one constructor that
takes every value by name, and properties with `{ get; private set; }`:
```csharp
public sealed class MailMessageDto
{
    public MailMessageDto(string recipient, string senderName, /* … */ string body)
    {
        Recipient = recipient;
        // …
    }

    /// <summary>Gets the e-mail address the e-mail goes to.</summary>
    public string Recipient { get; private set; }
}
```

### Backend: `Integration.Google` (N3 to N12)

**Analog:** the whole project `Integration.MailCatcher`.

**Project file** (`…MailCatcher.csproj:1-9`), to which the adapter adds one `PackageReference` without a version
(central versions):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\ResumeConstructor.Core.Integration.Abstractions\ResumeConstructor.Core.Integration.Abstractions.csproj" />
  </ItemGroup>
</Project>
```

**Registration: the one public type** (`MailCatcherRegistration.cs:9-48`). Copy the options binding with
`ValidateOnStart`, the validator as a singleton, the port as a singleton, the health check added by hand with a
name and a tag, and the private `BindPrivateSetters`:
```csharp
public static class MailCatcherRegistration
{
    public const string AdapterName = "LocalCatcher";

    public static IServiceCollection AddMailCatcher(this IServiceCollection services)
    {
        services.AddOptions<MailCatcherOptions>()
                .BindConfiguration(
                        configSectionPath: MailCatcherOptions.MailSection,
                        configureBinder: BindPrivateSetters)
                .BindConfiguration(
                        configSectionPath: MailCatcherOptions.CatcherSection,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MailCatcherOptions>, MailCatcherOptionsValidator>();
        services.AddSingleton<IMailSender, LocalMailCatcher>();
        services.AddHealthChecks().AddCheck<MailCatcherHealthCheck>(
                name: MailCatcherHealthCheck.Name,
                tags: [MailCatcherHealthCheck.Tag]);
        return services;
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }
}
```
New in this phase and without an analog in the registration: `services.AddHttpClient(name)` for the named client
(the name is an `internal const` the test host reaches) and `services.AddHostedService<…>()` for the warm-up
(the call form is at `DAL/DalRegistration.cs:59`).

**Options class** (`MailCatcherOptions.cs:7-32`): `internal sealed`, section names and full keys as
`internal const`, properties `internal … { get; private set; } = string.Empty;`. The full key constants are what
the validator's messages name:
```csharp
internal const string CatcherSection = "MailCatcher";
internal const string FolderKey = CatcherSection + ":" + nameof(Folder);
internal string Folder { get; private set; } = string.Empty;
```

**Validator** (`MailCatcherOptionsValidator.cs:12-41`): collect every failure in a list, each message a `const`
that names the setting and never its value:
```csharp
public ValidateOptionsResult Validate(string? name, MailCatcherOptions options)
{
    List<string> failures = [];
    if (!string.Equals(a: options.Adapter, b: MailCatcherRegistration.AdapterName, comparisonType: StringComparison.Ordinal))
    {
        failures.Add(item: AdapterNotNamed);
    }
    // …
    return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures: failures);
}

private const string FolderMissing = $"The setting {MailCatcherOptions.FolderKey} is missing or empty.";
```

**The environment branch of a start rule** (`Application/Mail/PublicAddressOptionsValidator.cs:19-40, 58-62`):
the validator takes `IHostEnvironment`, and "outside Development it must be `https`" is written this way:
```csharp
public PublicAddressOptionsValidator(IHostEnvironment environment)
{
    _environment = environment;
}

return _environment.IsDevelopment() || IsHttps(address: options.PublicAddress)
        ? ValidateOptionsResult.Success
        : ValidateOptionsResult.Fail(failureMessage: AddressMustBeHttps);

private static bool IsHttps(string address)
{
    return Uri.TryCreate(uriString: address, uriKind: UriKind.Absolute, result: out Uri? uri)
            && string.Equals(a: uri.Scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal);
}
```
The rules for `Google:Provider` = `StandIn`, a missing client id, a missing client secret and an authority that
is not `https` each get one message constant of this kind.

**Health check** (`MailCatcherHealthCheck.cs:18-45`): `internal sealed`, name and tag as `internal const`, a
result with no description, no exception and no data:
```csharp
public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
{
    HealthCheckResult result = CanUseTheFolder() ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    return Task.FromResult(result: result);
}

internal const string Name = "mail";
internal const string Tag = "non-critical";
```
The new check reads one flag of the cache and calls nothing. The tag text `non-critical` is the same.

**Log class** (`MailCatcherLog.cs:9-24`): source-generated, a fixed event id per message, a block of ids per
project (host 1000, DAL 2000, Application mail 3000, mail catcher 5000). The two new projects take free blocks;
the plan confirms them against `src/backend/docs/code-architecture.md`.
```csharp
internal static partial class MailCatcherLog
{
    internal const int MailWrittenEventId = 5000;

    [LoggerMessage(
            EventId = MailWrittenEventId,
            Level = LogLevel.Information,
            Message = "An e-mail was written to the file {FileName}")]
    internal static partial void MailWritten(ILogger logger, string fileName);
}
```
The warm-up's warning and the client's "failed" warning name the exception type only (RESEARCH.md, Pattern 2).

**The adapter class** (`LocalMailCatcher.cs:21-75`): `internal sealed`, implements the port, takes
`TimeProvider` by constructor (line 31) and never the system clock. The OpenID Connect logic itself has no
analog: use RESEARCH.md, Pattern 2 and its code examples.

**Warm-up** (`DAL/Persistence/DatabaseMigrator.cs:19, 36`): the only hosted service with a start hook is an
`IHostedService` with `StartAsync`. The warm-up is an `IHostedLifecycleService` and uses `StartedAsync`
(RESEARCH.md, Pattern 7); only the class shape and the registration call are copied.

**Project doc** (`Integration.MailCatcher/docs/README.md:1-66`): the headings `## Responsibility`,
`## Allowed dependencies`, `## Rules`; the first rule states "its only public type is …"; the last rule links
code style and code architecture. `ProjectDocumentationTests` compares the allowed dependencies with the project
file.

### Backend: `Integration.GoogleStandIn` (N13 to N17)

**Analog:** `Integration.MailCatcher` for the idea (a local stand-in that needs nothing installed and is used
only by name) and for the files N13, N15, N17.

- **Used only by name:** `MailCatcherRegistration.AdapterName` (line 15) with the validator's first rule (lines
  18-24). The stand-in's registration instead does nothing unless the environment is Development and
  `Google:Provider` names it.
- **Two sections in one options class:** `MailCatcherRegistration.cs:29-36` binds `Mail` and `MailCatcher` into
  one class. The stand-in binds `Google` (authority, client values) and `App` (public address) the same way.
- **Mapping routes from a registration class:** the only analog is `API/ApiRegistration.cs:107-132` (`UseApi`),
  an extension on `WebApplication` that returns it, with the environment check at lines 126-129:
  ```csharp
  if (app.Environment.IsDevelopment())
  {
      app.MapOpenApi();
  }
  ```
- **Route handlers:** static classes with `Map` and a handler method, as `API/Account/SessionEndpoint.cs:36-42`.
  Every stand-in route adds `.ExcludeFromDescription()` (RESEARCH.md, Pitfall 10).
- **State, signer, HTML page:** no analog. Use RESEARCH.md, Pattern 3. Times come from `TimeProvider`, as in
  `LocalMailCatcher.cs:31`.

### Backend: the HTTP contract (N18, N19, C9, C10)

**Request DTO** (`API.Abstractions/Account/SignUpRequestDto.cs:8-54`): the summary names the route, the
constructor documents each parameter, the properties are `{ get; private set; }`. The Google sign-up request is
this class without `Email` and `Password`:
```csharp
/// <summary>
/// The body of <c>POST /api/account/sign-up</c>: …
/// </summary>
public sealed class SignUpRequestDto
{
    public SignUpRequestDto(string email, string password, bool acceptsDocuments, string termsVersion, string privacyVersion, string language)
    // …
    public bool AcceptsDocuments { get; private set; }
    public string TermsVersion { get; private set; }
    public string PrivacyVersion { get; private set; }
    public string Language { get; private set; }
}
```

**Answer DTO with an optional member** (`SessionResponseDto.cs:8-39`): a nullable member is "left out of the
answer" when null. The pending sign-up answer ("the address, or none") follows it.

**Contract enum** (`SessionState.cs:12-27`, `ProblemCode.cs:12-53`): `Unknown = 0` first, every member with
`[JsonStringEnumMemberName("…")]` equal to its C# name. The purpose of the start request follows it. The new
problem codes continue the numbering:
```csharp
/// <summary>
/// A request that changes something came without the request header that every call of the app carries.
/// </summary>
[JsonStringEnumMemberName("RequestHeaderMissing")]
RequestHeaderMissing = 8,
```

**Route constants** (`ApiRoutes.cs:17-20`):
```csharp
/// <summary>
/// The route of the sign-up endpoint, which makes an account from an e-mail address and a password.
/// </summary>
public const string AccountSignUp = "/api/account/sign-up";
```
The callback's route and the result codes are constants here too, although the callback is not in the published
document (RESEARCH.md, Open Question 2).

### Backend: the endpoints (N20 to N24, C11)

Every endpoint is an `internal static class` with `OperationName`, `Map` and `HandleAsync`, added to
`AccountEndpoints.MapAccount` (`AccountEndpoints.cs:24-32`).

**A limited `POST` that issues the session cookie** — `API/Account/SignInEndpoint.cs`.

Map (lines 41-52):
```csharp
app.MapPost(pattern: ApiRoutes.AccountSignIn, handler: HandleAsync)
        .WithName(endpointName: OperationName)
        .WithTags(AccountEndpoints.Tag)
        .RequireRateLimiting(policyName: SignInLimitPolicy.Name)
        .ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
        .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
        .ProducesProblem(statusCode: StatusCodes.Status403Forbidden)
        .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests)
        .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
```

Issue the cookie (lines 82-93). This is the block the Google sign-up, the callback and every changed way in
copy; "the route issues the cookie of this browser again" is the same call with the new stamp:
```csharp
if (result is { Outcome: SignInOutcome.SignedIn, AccountId: Guid accountId, SecurityStamp: string stamp })
{
    ClaimsPrincipal principal = SessionAuthentication.CreatePrincipal(
            accountId: accountId,
            securityStamp: stamp);
    await authenticationService.SignInAsync(
            context: httpContext,
            scheme: SessionAuthentication.Scheme,
            principal: principal,
            properties: new AuthenticationProperties { IsPersistent = true });
    return TypedResults.NoContent();
}
```

Outcome to answer (lines 95-105):
```csharp
return result.Outcome switch
{
    SignInOutcome.Invalid => ProblemResults.Validation(
            errors: FieldErrorMapping.ToResponse(errors: result.Errors)),
    SignInOutcome.EmailNotVerified => ProblemResults.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            code: ProblemCode.EmailNotVerified),
    _ => ProblemResults.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            code: ProblemCode.InvalidCredentials),
};
```

**A route that needs a session** — `API/Account/LanguageEndpoint.cs`. `.RequireAuthorization()` (line 43), the
account id from the principal (line 72), and a session whose account is gone is ended with a `401` (lines
90-101). `GoogleUnlinkEndpoint`, `SetPasswordEndpoint`, `RemovePasswordEndpoint`, `SignInMethodsEndpoint` and the
connect branch of `GoogleStartEndpoint` copy this:
```csharp
if (!SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
{
    return await EndTheSessionAsync(authenticationService: authenticationService, httpContext: httpContext);
}

private static async Task<ProblemHttpResult> EndTheSessionAsync(
        IAuthenticationService authenticationService,
        HttpContext httpContext)
{
    await authenticationService.SignOutAsync(
            context: httpContext,
            scheme: SessionAuthentication.Scheme,
            properties: null);
    return ProblemResults.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            code: ProblemCode.NotSignedIn);
}
```
The start route takes a session only for the purpose "connect", so it cannot use `.RequireAuthorization()` on
the whole route: it calls `TryGetAccountId` in the handler and answers the same `401`.

**A `GET` with a JSON answer** — `API/Account/SessionEndpoint.cs:36-42, 58-64, 73-76`. The return type
`Task<Ok<T>>` declares the `200` answer in the published document; the answer carries `Cache-Control: no-store`:
```csharp
app.MapGet(pattern: ApiRoutes.AccountSession, handler: HandleAsync)
        .WithName(endpointName: OperationName)
        .WithTags(AccountEndpoints.Tag)
        .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);

internal static async Task<Ok<SessionResponseDto>> HandleAsync(/* … */)
{
    httpContext.Response.Headers.CacheControl = NoStore;
    // …
    return TypedResults.Ok(value: new SessionResponseDto(state: SessionState.SignedIn, email: account.Email, language: account.Language));
}
```
`GooglePendingSignUpEndpoint`, `SignInMethodsEndpoint` and the `200` of `GoogleStartEndpoint` follow it. A route
with a `200` and problem answers returns `Results<Ok<T>, ProblemHttpResult>`.

**A sign-up body to a command** — `API/Account/SignUpEndpoint.cs:57-82`: build the Application command from the
request with named arguments, map `Invalid` to `ProblemResults.Validation` and `DocumentsChanged` to `409`.
`GoogleSignUpEndpoint` reuses both codes ("the codes of Phase 2") and adds the new code for a missing or old
pending sign-up.

**The callback (N21)** has no analog for its answer: no existing endpoint redirects (`SignInEndpoint.cs:25`: "No
answer is a redirect"). Copy only the cookie issue above and the session read of `LanguageEndpoint.cs:72`; the
order, the redirects and `.ExcludeFromDescription()` come from RESEARCH.md, Pattern 5.

**Errors** — `API/Problems/ProblemResults.cs:27-52`: `Problem(statusCode, code)` and `Validation(errors)` are
the only two ways an endpoint writes an error.

### Backend: cookies, options and limits in API (N25, N26, N27, C12, C13, C14)

**Cookie attributes** (`API/Session/SessionCookieSetup.cs:33-38`), the source of `HttpOnly`, `SameSite=Lax` and
`Secure` "by the same setting as the session cookie":
```csharp
SessionOptions session = _sessionOptions.Value;
options.Cookie.Name = SessionAuthentication.CookieName;      // "rc_session"; the new ones: rc_google_flow, rc_google_sign_up
options.Cookie.HttpOnly = true;
options.Cookie.SameSite = SameSiteMode.Lax;
options.Cookie.Path = CookiePath;
options.Cookie.SecurePolicy = session.CookieSecure;
```
`SessionOptions.CookieSecure` is a `CookieSecurePolicy` (`SessionOptions.cs:18`); a hand-written cookie turns it
into the `Secure` flag from `Request.IsHttps`. The protect, unprotect and age check have no analog: RESEARCH.md,
Pattern 4. Data Protection is already registered (`DAL/DalRegistration.cs:99-104`); API asks for
`IDataProtectionProvider` and makes one protector per cookie purpose.

**Options in API** (`API/Session/SessionOptions.cs:11-33`, bound at `ApiRegistration.cs:199-202`): `internal
sealed`, public getters with private setters, `SectionName` as `internal const`, a validator registered beside
it. `RateLimitOptions` (lines 37-46) shows one class bound from two sections, which the redirect address needs
(`App:PublicAddress` plus the two lifetimes).

**A limit policy** (`API/Protection/SignUpLimitPolicy.cs:9-20`), copied three times:
```csharp
internal sealed class SignUpLimitPolicy : ClientAddressLimitPolicy
{
    public SignUpLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.SignUp)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "sign-up";
}
```
Each needs: a property in `RateLimitOptions` (lines 14-30), one `AddUnlessPositive` call in the validator (lines
23-32), one `options.AddPolicy<string, XLimitPolicy>(policyName: XLimitPolicy.Name)` in
`ApiRegistration.ConfigureRateLimiter` (lines 218-223), an entry in `appsettings.json` (lines 36-39), and its
name in the three test lists (C26, C28, `playwright.config.ts`). The summaries that say "four limits" and "six
named policies" change with it.

**The callback's refusal.** The UI contract asks that a limited callback redirects with the code for "failed"
instead of a bare `429`. Today the refusal is fixed in the base class (`ClientAddressLimitPolicy.cs:26, 87-90`):
```csharp
public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected => Reject;

private ValueTask Reject(OnRejectedContext context, CancellationToken cancellationToken)
{
    return RateLimitRejection.WriteAsync(context: context, window: Entry.Window);
}
```
The class already lets a derived policy choose another limiter through `protected virtual CreatePartition`
(lines 50-53); the refusal gets the same kind of `protected virtual` member, and the callback's policy overrides
it. RESEARCH.md (Pattern 5) accepted the bare `429`; the UI contract is the later and stricter input, so the
plan takes the redirect and records it in decision record 0007.

### Backend: Application (N28, N29, C16, C17, C18)

**Use-case port** (`Application.Abstractions/Account/ISignUpService.cs:7-23`): one interface per use case, the
summary of the method states every outcome in order.

**Outcome enum** (`SignUpOutcome.cs:4-22`): `Unknown = 0`, no JSON attribute (it is not a contract type).

**Result DTO** (`SetLanguageResultDto.cs:9-31`): an outcome plus `IReadOnlyList<FieldErrorDto> Errors`, empty
when not `Invalid`.

**Use case with rules, a port and options** (`Application/Account/SignUpService.cs:34-92`): `internal sealed`,
constructor injection of the DAL ports, `TimeProvider`, `IOptions<…>`; field checks first, then the document
versions, then the store. The Google sign-up reuses `NamesTheCurrentVersions` (lines 168-172) and the consent
rows (lines 78-82):
```csharp
if (!NamesTheCurrentVersions(command: command))
{
    return new SignUpResultDto(outcome: SignUpOutcome.DocumentsChanged, errors: []);
}

DateTimeOffset now = _timeProvider.GetUtcNow();
var account = new NewAccountDto(
        id: Guid.CreateVersion7(timestamp: now),
        // …
        consents:
        [
            new AccountConsentDto(kind: DocumentKind.Terms, version: command.TermsVersion),
            new AccountConsentDto(kind: DocumentKind.Privacy, version: command.PrivacyVersion),
        ]);
```

**The branch that changes (C17)** (`SignUpService.cs:153-166`): today a known, unverified address only gets the
verification e-mail again. The new store call (remove the hash, renew the stamp, replace consents and language,
queue the e-mail) takes the place of `QueueMailAsync` in the `VerifyEmail` arm; the `AccountExists` arm stays:
```csharp
private async Task<bool> TellTheOwnerAsync(string email, CancellationToken cancellationToken)
{
    AccountDto? known = await _accountStore.FindByEmailAsync(email: email, cancellationToken: cancellationToken);
    if (known is null)
    {
        return false;
    }

    return await _accountStore.QueueMailAsync(
            accountId: known.Id,
            kind: known.EmailVerified ? MailKind.AccountExists : MailKind.VerifyEmail,
            minimumInterval: _accountOptions.MailInterval,
            cancellationToken: cancellationToken);
}
```
The hash is computed once per request inside `AccountStore.CreateAsync` before the lookup (see C21); this branch
adds no second hash.

**A small rule-plus-store use case** (`Application/Account/SessionService.cs:38-57`): check with `AccountRules`,
return `Invalid` with one `FieldErrorDto`, else call the store and map its answer. Set-password follows it with
the password length rules of `AccountRules`.

**Queueing an e-mail from a use case (C18)** (`Application/Account/AccountMailRequest.cs:43-54`), already a
dependency of `EmailVerificationService` (line 36); "verified with no way in queues the reset e-mail" is one
call after `LinkOutcome.Done` in `VerifyAsync` (lines 54-61):
```csharp
internal async Task QueueAsync(Guid accountId, MailKind kind, CancellationToken cancellationToken)
```

**Registration (C16)** (`AccountRegistration.cs:32-37`): one `services.AddScoped<IXService, XService>();` per
use case.

### Backend: DAL (N30 to N33, C20 to C25)

**Port** (`DAL.Abstractions/Account/IAccountSignInStore.cs:11-43`): no Identity type in a signature; ids are
`Guid`, the stamp is a `string`; an outcome enum such as `LinkOutcome.cs:7-21` carries the result. The new port
methods return the new security stamp where the route must issue the cookie again.

**Mapping** (`DAL/Accounts/AccountConsentMapping.cs:11-34`): one `IEntityTypeConfiguration` per entity, picked
up by `ApplyConfigurationsFromAssembly` (`ResumeDbContext.cs:46`), snake_case table, key, constraint and column
names, named arguments:
```csharp
internal sealed class AccountConsentMapping : IEntityTypeConfiguration<AccountConsent>
{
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
        // …
    }

    private const int VersionMaxLength = 64;
}
```
The content of the new mapping is in RESEARCH.md, Pattern 6; rewrite it in this style (named arguments, length
constants).

**One transaction around the user manager** (`DAL/Accounts/AccountStore.cs:48-84`). The hash is made before the
transaction opens; the tracker is cleared when the work did not commit. "Delete the unverified account, create
the new one, add its consents and its login row" copies this frame:
```csharp
await ValidatePasswordAsync(entity: entity, password: account.Password);
entity.PasswordHash = _userManager.PasswordHasher.HashPassword(user: entity, password: account.Password);

await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(
        cancellationToken: cancellationToken);
bool committed = false;
try
{
    if (!await AddAccountAsync(entity: entity))
    {
        await transaction.RollbackAsync(cancellationToken: cancellationToken);
        return false;
    }

    AddConsents(account: account);
    AccountMailQueue.AddFirst(context: _context, message: VerificationMessage(account: account));
    await _context.SaveChangesAsync(cancellationToken: cancellationToken);
    await transaction.CommitAsync(cancellationToken: cancellationToken);
    committed = true;
    return true;
}
finally
{
    if (!committed)
    {
        _context.ChangeTracker.Clear();
    }
}
```
A Google sign-up queues no e-mail and sets no hash. The class comment at line 20 ("No claim, login, role or
user-token method of the user manager is called: the model has no table for them") becomes untrue and changes.

**Concurrency retries** (`DAL/Accounts/AccountLinkStore.cs:190-203` with `AccountStore.cs:216-230`). Every
change through the user manager (add or remove a login, add or remove a password, renew the stamp) goes through
this loop:
```csharp
private async Task<IdentityResult> StoreAsync(
        Account account,
        Func<Account, Task<IdentityResult>> change,
        CancellationToken cancellationToken)
{
    IdentityResult result = await change(account);
    for (int attempt = 1; attempt < StoreAttempts && WasBeaten(result: result); attempt++)
    {
        await _context.Entry(entity: account).ReloadAsync(cancellationToken: cancellationToken);
        result = await change(account);
    }

    return result;
}

private static bool WasBeaten(IdentityResult result)
{
    return !result.Succeeded && result.Errors.All(predicate: IsConcurrencyFailure);
}

private static InvalidOperationException Refused(string action, IdentityResult result)
{
    string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
    return new InvalidOperationException(message: $"Identity did not {action}: {codes}.");
}
```

**Identity errors to outcomes** (`AccountLinkStore.cs:122-136`, `AccountStore.cs:210-214, 272-286`): an expected
Identity error is matched by `nameof(IdentityErrorDescriber.X)` and becomes an outcome; any other error clears
the tracker and throws `Refused`. `LoginAlreadyAssociated` and `UserAlreadyHasPassword` (RESEARCH.md, M12) are
matched the same way:
```csharp
private static bool IsDuplicateAddress(IdentityError error)
{
    return error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
            or nameof(IdentityErrorDescriber.DuplicateUserName);
}
```
The `DbUpdateException` of the second unique index has no analog in the stores (no store catches a database
exception today): RESEARCH.md, Pitfall 7.

**An account without a hash costs one check (C22)** (`AccountSignInStore.cs:142-158`). The method already treats
a missing hash as failed after doing the work; a Google-only account reaches it with `account.PasswordHash ==
null` through lines 64-67, so the decision "the one code, the same time" is already in this shape and needs a
test more than code:
```csharp
private PasswordVerificationResult Verify(Account account, string? storedHash, string password)
{
    PasswordVerificationResult result = _userManager.PasswordHasher.VerifyHashedPassword(
            user: account,
            hashedPassword: storedHash ?? NobodysHash(),
            providedPassword: password);
    return storedHash is null ? PasswordVerificationResult.Failed : result;
}
```
A wrong password for such an account then counts against the lockout (lines 68-75); the decision "the lockout
does not block a Google sign-in" is kept because the Google path never asks `IsLockedOutAsync`.

**Registration (C24)** (`DalRegistration.cs:90-96`): Identity is already added with
`AddEntityFrameworkStores<ResumeDbContext>()`; a new store is one `services.AddScoped<IX, X>();` line.

**Migration (N33, C25)** (`DAL/Migrations/20261231011654_Accounts.cs:1-30`): scaffolded by `dotnet-ef 10.0.16`
and committed as generated (`#nullable disable`, block namespace, `migrationBuilder.CreateTable` with
snake_case). The expected output is printed in RESEARCH.md, M12. The mapping and the migration land in the same
commit, or `MigrateAsync` stops with `PendingModelChangesWarning`.

### Backend: tests (N34, C26 to C32)

**The test host** (`IntegrationTests/Infrastructure/ResumeApiFactory.cs`). Settings for every host (lines
124-138), to which the `Google` settings per environment and the three limits are added:
```csharp
private static readonly string[] _rateLimits = ["SignUp", "SignIn", "ResendVerification", "ForgotPassword"];

private void UseTestSettings(IWebHostBuilder builder)
{
    builder.UseSetting(key: "App:PublicAddress", value: PublicAddress);
    builder.UseSetting(key: "Mail:Adapter", value: MailAdapter);
    // …
    foreach (string limit in _rateLimits)
    {
        builder.UseSetting(key: $"RateLimits:{limit}:PermitLimit", value: PermitLimit);
    }
}
```
Test services (lines 67-78): `builder.ConfigureTestServices(servicesConfiguration: _testServices)` is where a
test swaps a service; the in-process handler for the adapter's named client is added in `ConfigureWebHost` for
every host. The class comment (lines 15-17) states that RS0030 bans `TestServer`; the one exemption is a
`[SuppressMessage]` with a `Justification` on the one method (RESEARCH.md, M3 and Pattern 8). Every client sends
the request header (lines 81-85).

**A scripted replacement of a port** (`Infrastructure/ScriptedMailSender.cs:17-58`): `internal sealed`,
implements the port, counts calls with `Interlocked`, records what it got, and is put in place through the
factory's `testServices`. A scripted identity provider or a scripted `HttpMessageHandler` for the client's
refusals copies this shape; the other choice, switches on the stand-in's state object, is reached through
`factory.Services`.

**Account helpers** (`Infrastructure/TestAccounts.cs:85-107, 117-125, 140-164`): static methods that take the
factory and the client, use `TestContext.Current.CancellationToken`, and assert with Shouldly inside the helper.
`CreateVerifiedAsync` shows how a test reaches the ports through a scope:
```csharp
await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
```
The new flow helper (start, the stand-in's authorize address with the query a form would send, the callback,
each `Location` read by hand) is a sibling of this class.

**A host with other settings and a start refusal** (`Mail/MailSettingsTests.cs:28-40`, also
`Hosting/SessionStartupTests.cs:28-38` and `Mail/LocalMailCatcherTests.cs:252-291`). The start rules of the
`Google` section copy this test, one per rule:
```csharp
[Fact]
public void CreateClient_ProductionWithoutPublicAddress_FailsAndNamesTheSetting()
{
    using var sharedFactory = new ResumeApiFactory(environment: Environments.Production);
    using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
            configuration: builder => builder.UseSetting(key: PublicAddressKey, value: string.Empty));

    OptionsValidationException exception = Should.Throw<OptionsValidationException>(
            actual: () => factory.CreateClient());

    exception.Message.ShouldContain(expected: PublicAddressKey, caseSensitivity: Case.Sensitive);
    exception.Message.ShouldNotContain(expected: SenderAddressKey, caseSensitivity: Case.Sensitive);
}
```

**The stamp and a second session** (`Session/SessionStampTests.cs:45-62`): a `TestClock`, a factory with the
clock, the cookie sent by hand, the clock advanced by the check interval. "A second browser is signed out after
the check interval, this browser is not" copies it with two cookies:
```csharp
var clock = new TestClock(now: _start);
var reads = new StampReads();
await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: reads);
using HttpClient client = CreateClient(factory: factory);
Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
await ChangeTheStampAsync(factory: factory, accountId: accountId);
clock.Advance(by: _interval);

Answer answer = await GetSessionAsync(client: client, cookie: cookie);

ShouldBeSignedOut(answer: answer);
ShouldDeleteTheSessionCookie(answer: answer);
```

**Other analogs by test class:**

| New tests | Analog | Lines |
|-----------|--------|-------|
| The three limits | `Protection/RateLimitTests.cs` | `LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode` (51), `CreateClient_PermitLimitZero_FailsAndNamesTheSetting` (148) |
| The login store and the replacement of an unverified account | `Account/AccountStoreTests.cs`, `AccountLinkStoreTests.cs` | `CreateAsync_NewAddress_WritesAccountConsentsQueueRowAndStamp` (41), `CreateAsync_ConsentRowsCannotBeWritten_LeavesNoAccount` (125), `CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount` (187) |
| The table, its keys, the cascade | `Persistence/MigrationChainTests.cs` | `Migrate_DownAndUpAgain_RoundTrips` (30), `CreateDbContext_AtDesignTime_HasNoPendingModelChanges` (64); both already cover a new migration with no edit |
| No secret in a log (C32) | `Account/SecretLogTests.cs` | `AccountFlow_FromSignUpToSignOut_LogsNoSecret` (43) |
| The stand-in itself | `Mail/LocalMailCatcherTests.cs` | 39-291 |

Test names are `Method_State_Expected`; every test has a summary.

**Changed pinned lists:**

- C27 `Health/HealthEndpointTests.cs:251-254, 262-263`: `expected: [DatabaseCheckName, MailCheckName]` gets the
  third name; the comment at 238-241 ("exactly two checks") changes.
- C28 `Hosting/HostSettingsTests.cs:181-190`: `_localOnlyKeys` gets `Google:ClientId` and
  `Google:ClientSecret`; `_rateLimits` gets the three names.
- C29 `Persistence/HostProcessTests.cs:109-116`: two more lines of the form
  `startInfo.Environment[XVariable] = "…";`.
- C30 `Account/SignUpKnownAddressTests.cs:145`: the test
  `PostSignUp_KnownAddressWithAnotherPassword_DoesNotChangeTheStoredHash` is replaced (RESEARCH.md, Change
  Inventory).

### Web app: the api module (N36, C33 to C37)

**A query of its own** — `src/api/session-query.ts:22-41`. The sign-in-methods query copies the options (no
refetch on focus, never stale by time) and the "mark stale" helper that the account page calls after a change:
```ts
export const sessionQueryOptions = () =>
  queryOptions({
    ...getGetSessionQueryOptions<SessionResponseDto, Error>(),
    queryKey: getGetSessionQueryKey(),
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    staleTime: Infinity,
  });

export const markSessionStale = (queryClient: QueryClient): Promise<void> =>
  queryClient.invalidateQueries({ queryKey: getGetSessionQueryKey(), exact: true });
```
The type is re-exported from the generated model (line 7), and the module is exported through `src/api/index.ts`
(lines 43-44). The pending sign-up of the consent page is asked once, so it is a plain query with the same
options.

**Calls** — `src/api/account-calls.ts`. A call that changes nothing the app caches (line 70):
```ts
export const useSignUp = () => useMutation({ ...getSignUpMutationOptions<Error>(), ...sentOnce });
```
A call after which the session is asked again (lines 42-47, 103-110); the Google sign-up follows it, and the
three changes of the ways in follow it with the sign-in-methods query in place of the session query:
```ts
const askSessionAgain = async (queryClient: QueryClient): Promise<void> => {
  const options = sessionQueryOptions();
  await queryClient.cancelQueries({ queryKey: options.queryKey, exact: true });
  await queryClient.invalidateQueries({ queryKey: options.queryKey, exact: true, refetchType: "none" });
  await queryClient.query(options);
};

export const useSignIn = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignInMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: () => askSessionAgain(queryClient),
  });
};
```
Request types are re-exported from the generated model (lines 16-22) and again from `index.ts` (lines 11-19).

**Mock scenarios** — `src/api/account-mock-scenarios.ts`. A new operation is added in four places: the name
list (lines 11-20), `defaultAccountMock.calls` (127-139), `callHandlerFactories` (281-292), and for a `GET` with
a JSON answer a handler like `sessionHandler` (334-344) with its own mock type like `AccountSessionMock` (line
37):
```ts
const sessionHandler = (tools: MockTools): HttpHandler =>
  tools.http.get(tools.generated.getGetSessionMockHandler().info.path, async () => {
    const session = sessionNow;
    if (session === "failed") {
      return problemResponse(tools, failedAccountProblem);
    }
    if (session === "loading") {
      await holdUntilReleased();
    }
    return tools.HttpResponse.json(session === "signed-in" ? signedInSession : signedOutSession, { status: 200 });
  });
```
`callHandler` (lines 306-324) chooses `tools.http.put` or `tools.http.post` by the generated method (line 319);
the start call is a `POST` with a JSON answer, so its "ok" answer needs a fixed body (the fixed address the
component tests expect) where today "ok" has none.

**The generated-mocks test (C37)** — `src/api/generated-mocks.test.ts:11-14`: one line per JSON answer, with the
import of its schema:
```ts
const schemaOfMock: Readonly<Record<string, ZodMiniType>> = {
  getGetServiceStatusResponseMock: ServiceStatusResponseDto,
  getGetSessionResponseMock: SessionResponseDto,
};
```

**The leave helper** (`src/api/leave-for-provider.ts`) has no analog: nothing in the app assigns
`window.location`. It is one exported function in a module of its own (RESEARCH.md, Pitfall 11), exported
through `index.ts`.

### Web app: the account feature (N37, C39 to C42)

**The request hook** — `src/features/account/use-form-request.ts:157-197`. One hook per button that sends: it
gives `send`, `isSending`, `message` (the props of `FormMessage`), `clear` and `submit`. The Google block, each
row of the section and the consent form each own one, which is how "a message sits under the control that
started its request" is built:
```ts
export const useFormRequest = (page: AccountPage): FormRequest => {
  // …
  const send: FormRequest["send"] = async (run, successText) => {
    if (isRunningRef.current) {
      return undefined;
    }
    isRunningRef.current = true;
    setState(({ alertKey }) => ({ ...atRest, isSending: true, alertKey }));
    try {
      const data = await run();
      setState(({ alertKey }) => ({ ...atRest, successText, alertKey }));
      return { kind: "ok", data };
    } catch (error: unknown) {
      const display = displayOf(error);
      setState(({ alertKey }) => ({ ...atRest, display, alertKey: alertKey + 1 }));
      return outcomeOf(display, page);
    } finally {
      isRunningRef.current = false;
    }
  };
```
Two points the new screens meet:
- The progress text is fixed to `form.sending` (line 134). "Opening Google…" (row 82) needs the hook to take a
  progress text, or a message built beside it as `useSessionMessage` does (`account-screen.tsx:74-83`).
- `outcomeOf` (lines 87-96) returns `{ kind: "problem", code }`, which is how a screen reacts to a code, as
  `sign-in-screen.tsx:58-63` does for `EmailNotVerified`.

**Problem texts by page** — `src/features/account/form-texts.ts`: `AccountPage` (line 13), `problemKeys`
(117-129, one entry per `ProblemCode`, so the four new codes must be added or the type fails), `pageFields`
(150-157), `toFormProblem` (238). The mapping of the six `google=<code>` values to rows 83 to 88 is a new small
module of the same kind (`google-result.ts`): a `Readonly<Record<Code, Key>>` and a function that answers
`undefined` for an unknown value.

**Field errors** — `src/features/account/use-error-lines.ts:88` (`useErrorLines(fields, inputs)`), used as in
`sign-in-screen.tsx:48, 65-76`:
```ts
const { show, showRefused, hide, lineOf } = useErrorLines(signInFields, inputs);
// …
request.submit(
  () => show({ email: checkEmail(values.email), password: checkSignInPassword(values.password) }),
  () => {
    void signInWith({ email: values.email.trim(), password: values.password });
  },
);
```
The consent form uses it with the one field `acceptsDocuments`, the add-password form with `password` or
`newPassword` (both are members of `AccountField`, `form-texts.ts:8`).

**The consent label, now shared** — `src/features/account/sign-up-form.tsx:128-134` moves to a file of its own
and is used by both forms:
```tsx
const ConsentLabel = () => (
  <RichText
    ns="account"
    i18nKey="signUp.consent"
    marks={{ terms: <TextLink href="/terms" newTab />, privacy: <TextLink href="/privacy" newTab /> }}
  />
);
```
The request values come from `documentVersions` (`sign-up-form.tsx:6, 107-113`).

**A second button under a form** — `src/features/account/sign-in-resend.tsx` (53 lines), placed at
`sign-in-screen.tsx:170-173`:
```tsx
<div className={styles["links"]}>
  <SignInResend address={form.unverified} send={form.send} isSending={form.isSending} />
  <SignInLinks />
</div>
```
The Google block goes between the two, with a request hook of its own and the waiting state shared both ways
(`aria-disabled={form.isSending}` at line 165 is the existing waiting pattern).

**A page that asks once and shows a status block** — `src/features/account/verify-email-screen.tsx`: ask once
also when the development build mounts twice (lines 77, 92-99: `hasStartedRef` with `useEffectEvent`), the
status message (122-131), "Try again" (169). The consent page's checking, ended and failed states follow it.

**The account page** — `src/features/account/account-screen.tsx`. The status block with "Try again" and the
kept failure (lines 55-63, 74-83, 96-106), the description list (116-125), and the retry that moves focus
(154-163) are the patterns of the section's checking and failed states and of the address on the consent page:
```tsx
const SessionStatus = ({ onTryAgain, ...ask }: SessionStatusProps) => {
  const message = useSessionMessage(ask);
  const hasFailed = ask.failure !== undefined;

  return (
    <div className={styles["status"]} aria-busy={ask.isAsking}>
      <FormMessage {...message} />
      {hasFailed ? <TryAgainButton className={styles["retry"]} isWaiting={ask.isAsking} onPress={onTryAgain} /> : null}
    </div>
  );
};

const AccountPair = ({ email }: AccountPairProps) => {
  const { t } = useTranslation("account");

  return (
    <dl className={styles["pair"]}>
      <dt className={styles["term"]}>{t("field.email")}</dt>
      <dd className={styles["value"]}>{email}</dd>
    </dl>
  );
};
```
The section is rendered where line 171 renders the pair, in the loaded state only.

**Component tests** — `src/features/account/screen-harness.tsx:17-27, 51-75` and `screen-cases.tsx`.
`renderScreen(element, { path })` builds a memory router with every app path; `appPaths` gets `/sign-up/google`.
`requestTests({ operation, start })` (`screen-cases.tsx:205-228`) runs the four request kinds and the running
state for one operation; every new call of a screen gets one call of it. A test sets the mock first
(`account-screen.test.tsx:51-56`):
```tsx
const renderAccount = async (session?: AccountSessionMock) => {
  if (session !== undefined) {
    await applyAccountMock({ session });
  }
  const { screen, queryClient } = await renderScreen(<AccountScreen />, { path: "/account" });
```
A new test-only file under `src` needs the two tsconfig entries (`tsconfig.app.json:31-32`,
`tsconfig.test.json:10-11`).

### Web app: the router and the guards (C38)

**Search values** — `src/app/router.tsx:19-33, 103-108`. The `google` value is read here, as one of the known
codes, on `/sign-in` and on `/account`:
```tsx
interface SignInSearch {
  readonly returnTo?: string;
}

const readSignInSearch = (search: Readonly<Record<string, unknown>>): SignInSearch =>
  typeof search["returnTo"] === "string" ? { returnTo: search["returnTo"] } : {};

const signInRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/sign-in",
  validateSearch: readSignInSearch,
  component: SignInPage,
});
```

**A page for visitors only** — `router.tsx:42-46` with `session-guards.tsx:64-68`. `/sign-up/google` is wrapped
the same way; without `returnTo`, `safeReturnPath` answers `/account`:
```tsx
const SignUpPage = () => (
  <VisitorOnly>
    <SignUpScreen />
  </VisitorOnly>
);

export const VisitorOnly = ({ returnTo, children }: VisitorOnlyProps) => {
  const { data: session } = useQuery(sessionQueryOptions());

  return session?.state === "SignedIn" ? <Navigate to={safeReturnPath(returnTo)} replace /> : children;
};
```
The route is added to `routeTree` (lines 134-144). `RequireSession` (guards line 50) navigates with `search={{
returnTo }}`, which drops a `google` value of a visitor on `/account`, as the UI contract asks.

**The agreement test** — `src/app/return-path.test.ts:8, 40-46`: `visitorOnlyPaths` becomes three paths and the
test name ("the two visitor pages") follows; `returnPaths` (`return-path.ts:6-14`) does not change.

### Web app: dev server and browser tests (N38, C43)

**The forward** — `vite.config.ts:18-20`, a second key with the same target and no other option:
```ts
proxy: {
  "/api/": { target: backendUrl },
},
```

**The test backend's settings** — `playwright.config.ts:23-33`: `Google__Authority` and three
`RateLimits__…__PermitLimit` lines beside the four:
```ts
const accountSettings = {
  App__PublicAddress: appUrl,
  // …
  RateLimits__SignUp__PermitLimit: "100000",
  RateLimits__ForgotPassword__PermitLimit: "100000",
};
```

**Shared steps** — `e2e/account.ts`. English texts are constants of the file (lines 32-44); a step finds
controls by role and label, and ends with its own assertions (lines 196-200, 223-229, 238-245):
```ts
export const submitSignInForm = async (page: Page, address: string, password: string): Promise<void> => {
  await page.getByLabel(texts.email, { exact: true }).fill(address);
  await page.getByLabel(texts.password, { exact: true }).fill(password);
  await page.getByRole("main").getByRole("button", { name: texts.signIn, exact: true }).click();
};

export const makeVerifiedAccount = async (page: Page): Promise<string> => {
  const address = newAddress();
  await signUp(page, address);
  await openMailLink(page, address, mailSubjects.verifyEmail);

  await expect(page.getByRole("main").getByRole("status")).toHaveText(texts.verified);
  return address;
};
```
The stand-in step is a sibling: wait for the stand-in's page, fill the address by its label, set the box and
the subject when asked, press continue or cancel. Two existing lines change with this phase:
`texts.verified` (line 43) is row 54, whose text changes, and `getByRole("main").getByRole("status")` (line 243)
takes "the one status of the page", which the UI contract ends for `/sign-in`, `/sign-up` and `/account`.
`sessionStateOf` (lines 273-279) is the proof for "the session answer is still signed out".

**Specs** — `e2e/sign-up.spec.ts:1-60`: imports from `./account.ts` and `./fixtures.ts` (the guarded `test`),
route and text constants at the top, an `english` and a `spanish` object. `e2e/session.spec.ts` is the analog
for sign-out and sign-in again, `e2e/keyboard.spec.ts` (with `focusedStop`, `e2e/account.ts:330`) for the
keyboard proofs of the UI contract. `e2e/fixtures.ts:36-51` aborts every request to another origin; the
stand-in's page is on the app's origin through the forward, so the guard needs no change, only its comment.

### Docs and records (N35, C44, C7)

- A backend decision record: `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md`
  (file name `NNNN-short-name.md`, a `Status:` line, the sections Context, Decision, Consequences). It is the
  closest in subject: a port, a local stand-in, start rules.
- An amendment note: `docs/architecture/decisions/0003-one-address-and-the-api-contract.md:5-6` ("Amended by"),
  the form for the notes on records 0003, 0004 (repository-wide), 0005 (backend) and 0002 (web app).
- A project doc: `Integration.MailCatcher/docs/README.md` (see N12).
- Every new doc is linked from the nearest `AGENTS.md` or from a doc linked there; relative links keep the
  casing of the file. The architecture tests check both on every run.

## Shared Patterns

### Options with a start rule
**Source:** `Integration.MailCatcher/MailCatcherRegistration.cs:29-37`, `MailCatcherOptions.cs`,
`MailCatcherOptionsValidator.cs`; in API `ApiRegistration.cs:185-193, 199-202`.
**Apply to:** `GoogleOptions`, the stand-in's options, the API options of the Google flow, the three new limits.
```csharp
services.AddOptions<XOptions>()
        .BindConfiguration(configSectionPath: XOptions.SectionName, configureBinder: BindPrivateSetters)
        .ValidateOnStart();
services.AddSingleton<IValidateOptions<XOptions>, XOptionsValidator>();
```
Private setters, a message that names the full key and never the value, every failure collected. Two failing
options classes at one start give an `AggregateException`, so tests that assert "names only this setting" depend
on the test host giving every other class valid values (C26).

### The error answer
**Source:** `API/Problems/ProblemResults.cs:27-52`; codes by status in `ApiRegistration.cs:162-176` (`401` gets
`NotSignedIn`, `429` gets `RateLimited`, no other status gets a code).
**Apply to:** every new endpoint except the callback, which only redirects.

### The session cookie after a sign-in or a changed way in
**Source:** `API/Account/SignInEndpoint.cs:84-91` with `API/Session/SessionAuthentication.cs:35-45`.
**Apply to:** the callback (sign-in and connect), `GoogleSignUpEndpoint`, `GoogleUnlinkEndpoint`,
`SetPasswordEndpoint`, `RemovePasswordEndpoint`. The store returns the new stamp; the route signs in again with
it. `ResetPasswordEndpoint.cs:78-84` signs out instead and is the pattern these routes do **not** copy.

### No Identity type outside DAL; retries on a concurrency failure
**Source:** `DAL/Accounts/AccountLinkStore.cs:190-203`, `AccountStore.cs:216-230`; ports in
`DAL.Abstractions/Account/`.
**Apply to:** every new store method.

### Named arguments, documented members, `Dto` suffix
**Source:** every backend excerpt above. Each call names its arguments (`key: …, value: …`), every type and
member has an XML summary, constants and fields come after the public members. The analyzers fail the build
otherwise.

### Logging without secrets
**Source:** `Integration.MailCatcher/MailCatcherLog.cs:9-24`; proof in `IntegrationTests/Account/SecretLogTests.cs:43`.
**Apply to:** the adapter, the warm-up, the stand-in, the callback. No code, token, state, nonce, verifier,
subject or address in a message; an account is named by its id.

### The clock port
**Source:** `Integration.MailCatcher/LocalMailCatcher.cs:31, 75`; `Application/Account/SignUpService.cs:71`;
tests with `IntegrationTests/Infrastructure/TestClock.cs`.
**Apply to:** the key cache, the lifetime check of the ID token, the stand-in's `iat`, `exp` and code age, the
issue time inside the two cookies.

### Contract changes travel together
**Source:** CONTEXT.md (Established Patterns), `src/api/generated-mocks.test.ts:11-14`.
**Apply to:** every plan that adds a route, a code or a declared answer: `pnpm run contract:write`,
`pnpm run generate`, the entry in `schemaOfMock` for a JSON answer, and the four places of
`account-mock-scenarios.ts`.

### Screen text
**Source:** `src/features/account/account-screen.tsx:75, 121` (`useTranslation("account")`, `t("field.email")`),
`sign-up-form.tsx:128-134` (`RichText` with marks).
**Apply to:** every new component. No literal text in a component; both languages in
`src/shared/i18n/locales/{en,es}/account.json` and `legal.json`; `pnpm run check:translations` holds them equal.

### Module boundaries of the web app
**Source:** `src/api/index.ts`, `src/features/account/index.ts`.
**Apply to:** every new file: features import `@/api`, `@/shared/i18n`, `@/shared/ui`, `@/shared/legal` through
their `index.ts`, never a file inside them, and never the generated client.

## No Analog Found

The planner uses RESEARCH.md for these (the pattern number is given).

| File | Role | Data flow | Reason | Use instead |
|------|------|-----------|--------|-------------|
| `Integration.Google/FactoryDocumentRetriever.cs`, `ProviderConfigurationCache.cs`, and the token validation inside the client (N7, N8) | utility | request-response over HTTP, cache | No production code calls another service over HTTP, uses `IHttpClientFactory` or validates a token | RESEARCH.md, Pattern 2 and Code Examples |
| `API/Account/` the protected-cookie helper and its payload records (N25); the redirect answers of the callback (N21) | utility / route | transform, redirect | The only cookie is written by the cookie authentication handler; no endpoint redirects; nothing uses a data protector directly | RESEARCH.md, Patterns 4 and 5 |
| `src/api/leave-for-provider.ts` (N36) | utility | navigation | Nothing in the app assigns `window.location` | RESEARCH.md, Pattern 9 and Pitfall 11 |

Parts with only a partial analog, named so the plan does not look for more: the stand-in's state object, RS256
signer and HTML page (N16, RESEARCH.md Pattern 3); the warm-up as an `IHostedLifecycleService` (N9, Pattern 7);
the `DbUpdateException` of the second unique index (N32, Pitfall 7); the handing of the in-process handler to a
named `HttpClient` in `ResumeApiFactory` (C26, Pattern 8).

## Metadata

**Analog search scope:** `src/backend/resume-constructor-core/` (the projects `API`, `API.Abstractions`,
`Application`, `Application.Abstractions`, `DAL`, `DAL.Abstractions`, `Integration.Abstractions`,
`Integration.MailCatcher`, `CompositionRoot`, `IntegrationTests`), `src/frontend/user-app/` (`src/api`,
`src/app`, `src/features/account`, `src/shared`, `e2e`, the config files), and the docs folders.
**Files scanned:** about 95 read in whole or by excerpt, out of the tracked file list of both applications.
**Tracked-source check:** every analog path comes from `git ls-files`; no generated mirror or ignored folder is
named.
**Pattern extraction date:** 2026-12-31
