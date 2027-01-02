# Phase 6: Resume selection - Pattern Map

**Mapped:** 2027-01-02, against the main checkout at `c0cd2d7` (branch `feature/05-library-sections`)
**Files analyzed:** 196 named files or groups of files: 111 new, 85 modified (a name with `*` or `**` counts once)
**Analogs found:** 110 of the 111 new ones have a model, many only in part; 15 parts of the work have none as a whole (see "No Analog Found")

Inputs: `.planning/phases/06-resume-selection/06-CONTEXT.md`, `06-RESEARCH.md`, `06-UI-SPEC.md`.

**How to read the paths.** `B` stands for `src/backend/resume-constructor-core/ResumeConstructor.Core.` and `F` for
`src/frontend/user-app/`. So `B Domain/Library/Profile.cs` is
`src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Profile.cs`. Names of new files are free
where RESEARCH says so; a name here is a proposal.

**Line numbers** are those of `c0cd2d7`. Plans 05-12 and 05-16 to 05-22 still change files under `F src/features/library/`,
`F src/api/library-*`, `F e2e/` and the docs. Find the symbol again before you copy.

**"(05-NN)"** marks a model that does not exist yet. It comes with `.planning/phases/05-library-sections/05-NN-PLAN.md`.
The model that exists today is named beside it.

---

## Read First: Where the Inputs and the Code Differ

| # | Input says | The code says | Do |
|---|------------|---------------|----|
| 1 | RESEARCH, Pattern 5: add `LibraryField.ResumeName` and its path | `LibraryField.Name` exists (`B Domain/Library/LibraryField.cs:46`) with the path `"name"` (`B Application/Library/LibraryFieldPaths.cs:58`). Two fields with one path fail `B IntegrationTests/Domain/ItemRuleTests.cs:407-415` | Use `LibraryField.Name`. Add no field |
| 2 | RESEARCH, Inventory: `CountedEntities` is 15 today | It is **24** (`B IntegrationTests/Account/AccountStoreTests.cs:669`), and `_noLibrary` at line 682 has 18 zeros | 28, and 22 zeros |
| 3 | RESEARCH, Pattern 2: three test files build a stamp by hand | **Four**: also `B IntegrationTests/Persistence/MigrationChainTests.cs:181-184`. The others: `Library/LibrarySaveTests.cs:652-658`, `Persistence/OwnedContextTests.cs:135`, `Persistence/OwnedSaveTests.cs:402` | The plan of the stamp owns all four |
| 4 | RESEARCH, Inventory: `MigrationChainTests` only gets a new test | The test of today `Migrate_LibraryStoredBeforeTheSections_KeepsEveryRowAndKey` (94-138) migrates to the **newest** migration. `ShouldOnlyHaveNewColumns` (311-325) then wants every other table unchanged, so four new tables fail it | Give its three steps up the target `20270102010609_LibrarySections`. `ShouldHoldAsync` (332-338) reads `StoredLibraryRows`, which then reads tables that do not exist at that target: compare by `ReadTheFirstKindsAsync` there |
| 5 | RESEARCH, Inventory: `LibraryOrderTests` needs entries for the two new orders or a stated exception | The test filters by `route.IsUnder(address: ApiRoutes.Library)` (`B IntegrationTests/Library/LibraryOrderTests.cs:46`). `/api/resumes/...` is never looked at. Nothing fails, and no exception can be stated there | Write own order tests. Nobody will remind you |
| 6 | RESEARCH, Inventory: in `ChangeLogRouteTests` the change is "which action each route records" | The walk reads **only** the `LibraryCounter` and expects `written.Number == revisionBefore + 1` (`B IntegrationTests/Library/ChangeLogRouteTests.cs:48-71`, `109-124`). Every row of a resume with an action fails there, because its number is the one of the resume | The walk has to read the counter of the scope. A created resume has number 1 and no counter before |
| 7 | RESEARCH, Inventory: the walks get rows and `resumeId` | `RouteSamples.IdsOf` takes only `LibraryFiller.Filled` (`B IntegrationTests/Protection/RouteSamples.cs:128`), and every walk fills with `LibraryFiller.SignInWithALibraryAsync` | The filled account has to hold a resume in all walks: make the filler of the walks store one too |
| 8 | RESEARCH, Pattern 5: the runner's check gets its bound as an argument | `CheckIds` also fixes the **path**, `LibraryFieldPaths.Ids` = `"ids"` (`B Application/Library/LibraryChangeRunner.cs:312-326`, `LibraryFieldPaths.cs:20`). The bodies of a resume name `itemIds` and `sections` | The path is an argument too. `sections` has two kinds of entries, so "none twice" needs its own code |
| 9 | RESEARCH, Inventory does not name it | `F src/api/user-data.test.ts:22` compares the list of queries with the prefix by name: `["libraryQueryOptions", "signInMethodsQueryOptions"]` | The two new query options join this list, in the plan of the api calls |
| 10 | RESEARCH, Inventory, page after sign-in, does not name it | `F e2e/google-sign-up.spec.ts:50`, `65`, `116` wait for the account page after a sign-up with Google | It belongs to the plan of the page after sign-in |
| 11 | RESEARCH, name of the limit: lists the files | Also the comments in `B API/ApiRegistration.cs:48-50` and the registration at line 207 | Same plan as the rename |
| 12 | `.local/gsd-run/notes/05.md` (05-13): compare `createdAt` as a time, not as text. RESEARCH, Pattern 4: as text | No conflict in fact: the server always writes `+00:00`, and `+` sorts before `.` and the digits. The ban of `Date` in the resolver needs the text form | Text. The mock value has the right form already: `F src/api/library-mock-scenarios.ts:104` |
| 13 | RESEARCH, Pattern 3: a `WeakMap` by `QueryClient` is new | There is a model for it and for "one after another": `F src/api/account-calls.ts:73-97` | See the queue below |
| 14 | `OwnedModelTests` needs only the two lists | It also pins `NotRecorded.Count` to 3 (`B IntegrationTests/Persistence/OwnedModelTests.cs:105`) | 4 |

UI-SPEC's list of shared components still fits (13 files, 12 exported; `SelectField`, `NarrowTextField` and
`FieldErrorLine` included). The router has 11 routes, as RESEARCH says. No change of the server is needed for the page
after sign-in: `B API/Account/GoogleRedirects.cs:24` uses `/account` only for a connect.

---

## File Classification

### Backend, new

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|-------------------|------|-----------|----------------|---------------|
| `B Domain/Resumes/Resume.cs` | model | CRUD | `B Domain/Library/Profile.cs` | exact |
| `B Domain/Resumes/ResumeItem.cs`, `B Domain/Resumes/ResumeSection.cs` | model | CRUD | `B Domain/Library/LibraryItem.cs` (position, owner) | role-match |
| `B Domain/Resumes/UserResume.cs` | model (aggregate) | transform | `B Domain/Library/UserLibrary.cs`, `LibraryList.cs` | role-match |
| `B Domain/Resumes/ResumeNameValues.cs` | model (check) | transform | `B Domain/Library/SkillGroupValues.cs` | exact |
| `B Domain/Resumes/ResumeLimits.cs` | config | - | `B Domain/Library/LibraryLimits.cs` | exact |
| `B Domain/Resumes/FixedSection.cs` | model (enum) | - | `B Domain/Library/LibraryItemKind.cs` | exact |
| `B Domain/Resumes/ResumeChangeResult.cs`, `B Domain/Resumes/ResumeChangeOutcome.cs` | model | - | `LibraryChangeResult.cs`, `LibraryChangeOutcome.cs` in `B Domain/Library/` | exact |
| `B DAL/ChangeLog/IChangeCounter.cs` | model (interface) | - | `B Domain/Ownership/IOwnedEntity.cs` | partial |
| `B DAL/ChangeLog/BeatenSaves.cs` | utility | batch | `B DAL/Library/LibraryStore.cs:47-99` (moved out) | exact |
| `B DAL/Resumes/ResumeRevision.cs`, `B DAL/Resumes/ResumeRevisionMapping.cs` | model, mapping | CRUD | `B DAL/Library/LibraryCounter.cs`, `LibraryCounterMapping.cs` | exact |
| `B DAL/Resumes/ResumeMapping.cs`, `B DAL/Resumes/ResumeItemMapping.cs`, `B DAL/Resumes/ResumeSectionMapping.cs` | mapping | CRUD | `B DAL/Library/LibraryItemMapping.cs` | exact |
| `B DAL/Resumes/ResumeStateWriter.cs`, `B DAL/Resumes/ResumeItemStateWriter.cs`, `B DAL/Resumes/ResumeSectionStateWriter.cs` | utility | transform | `B DAL/ChangeLog/ProfileStateWriter.cs` | exact |
| `B DAL.Abstractions/Resumes/IResumeStore.cs` | port | CRUD | `B DAL.Abstractions/Library/ILibraryStore.cs` | exact |
| `B DAL/Resumes/ResumeStore.cs` | store | CRUD | `B DAL/Library/LibraryStore.cs` | role-match: several counters, rows of two owners of data |
| `B DAL/Migrations/<timestamp>_Resumes.cs` (with Designer and snapshot) | migration | - | `B DAL/Migrations/20270101110349_Library.cs` | exact |
| `B Application.Abstractions/Resumes/IResumeService.cs`, `B Application.Abstractions/Resumes/ResumeDto.cs`, `B Application.Abstractions/Resumes/ResumeItemDto.cs`, `B Application.Abstractions/Resumes/ResumeSectionDto.cs`, `B Application.Abstractions/Resumes/ResumeSummaryDto.cs` | service interface, DTO | request-response | `B Application.Abstractions/Library/ISkillGroupService.cs` and the DTOs beside it | exact |
| `B Application/Resumes/ResumeService.cs`, `B Application/Resumes/ResumeMapping.cs`, `B Application/Resumes/ResumeRegistration.cs` | service | CRUD | `SkillGroupService.cs`, `LibraryMapping.cs`, `LibraryRegistration.cs`, `LibraryChangeRunner.cs` in `B Application/Library/` | exact |
| `B API.Abstractions/Resumes/*RequestDto.cs` (create, edit, shown, item order, section order, section place), `B API.Abstractions/Resumes/*ResponseDto.cs` (resume, item, section, list entry, list), `B API.Abstractions/Resumes/FixedSectionDto.cs` | DTO | request-response | `AddSkillGroupRequestDto.cs`, `EditSkillGroupRequestDto.cs`, `OrderRequestDto.cs` in `B API.Abstractions/Library/` | exact |
| `B API/Resumes/ResumesEndpoints.cs`, `B API/Resumes/ResumeEndpoints.cs`, `B API/Resumes/ResumeOrderEndpoints.cs`, `B API/Resumes/ResumeResponses.cs` | route | request-response | `LibraryEndpoints.cs`, `SkillGroupEndpoints.cs`, `GetLibraryEndpoint.cs`, `GroupedItemResponses.cs` in `B API/Library/` | exact |
| `B IntegrationTests/Infrastructure/ResumeFiller.cs` | test | batch | `B IntegrationTests/Infrastructure/LibraryFiller.cs` | exact |
| `B IntegrationTests/Domain/ResumeRuleTests.cs` | test | transform | `B IntegrationTests/Domain/UserLibraryTests.cs` | exact |
| `B IntegrationTests/Resumes/ResumeTests.cs`, `B IntegrationTests/Resumes/ResumeItemTests.cs`, `B IntegrationTests/Resumes/ResumeOrderTests.cs` | test | request-response | `SkillTests.cs`, `LibraryOrderTests.cs` in `B IntegrationTests/Library/` | role-match |
| `B IntegrationTests/Resumes/ResumeSaveTests.cs` | test | batch | `B IntegrationTests/Library/LibrarySaveTests.cs` | exact |
| `B IntegrationTests/Resumes/ResumeUseCaseTests.cs`, `B IntegrationTests/Resumes/InMemoryResumeStore.cs` | test | CRUD | `LibraryUseCaseTests.cs`, `InMemoryLibraryStore.cs` in `B IntegrationTests/Library/` | exact |
| `src/backend/docs/decisions/0011-<name>.md` | docs | - | `src/backend/docs/decisions/0009-library-items-and-the-change-log.md` | exact |

### Backend, modified

| New/Modified File | Role | What changes | Checks that notice |
|-------------------|------|--------------|--------------------|
| `B DAL/ChangeLog/ChangeCapture.cs`, `ChangeScope.cs`, `ChangeStamp.cs`, `ChangedItemKind.cs`, `IStateWriter.cs`, `StateWriters.cs` | service | scope, scope id, kinds 101 to 103 | `LibrarySaveTests`, `ChangeLogTests`, `OwnedSaveTests` |
| `B DAL/Library/LibraryCounter.cs`, `B DAL/Library/LibraryStore.cs` | model, store | the interface; the repeat moves out | `LibrarySaveTests` |
| `B DAL/Persistence/DalLog.cs`, `B DAL/DalRegistration.cs` | config | line 2006; `IResumeStore` beside line 70 | host tests |
| `B Domain/Library/ChangeAction.cs` | model | 1010 to 1030, and the rule in the comment (lines 3-7) | `UserLibraryTests.cs:83-95` |
| `B Application/Library/LibraryChangeRunner.cs`, `LibraryFieldPaths.cs`, `B Application/ApplicationRegistration.cs` | service | the check of ids with bound and path | `LibraryUseCaseTests` |
| `B API.Abstractions/ApiRoutes.cs`, `B API/ApiRegistration.cs` | config | eight routes | `RouteSamples`, `WrongUserTests` |
| `B API/Protection/{LibraryChangeCount,LibraryChangeLimit,RateLimitOptions,RateLimitOptionsValidator}.cs`, `B CompositionRoot/appsettings.json` | middleware, config | new name for both | `HostSettingsTests`, `LibraryChangeLimitTests` |
| `B IntegrationTests/Infrastructure/{StoredLibraryRows,LibraryFiller,ResumeApiFactory,TestAccounts}.cs` | test | tables, a resume in the filled account, settings, versions | about 200 tests |
| `B IntegrationTests/Persistence/{OwnedModelTests,OwnedModelCheck,TimeConventionTests,MigrationChainTests,OwnedContextTests,OwnedSaveTests}.cs` | test | lists, counts, stamps | themselves; `TimeConventionTests` is silent |
| `B IntegrationTests/Account/AccountStoreTests.cs`, `B IntegrationTests/Hosting/HostSettingsTests.cs`, `B IntegrationTests/OpenApi/ApiContractTests.cs`, `B IntegrationTests/Domain/UserLibraryTests.cs` | test | counts, names | themselves |
| `B IntegrationTests/Library/{ChangeLogTests,ChangeLogRouteTests,LibrarySaveTests,LibrarySecretLogTests}.cs` | test | two scopes | partly silent, see "Walks" |
| `B IntegrationTests/Protection/{RouteSamples,RouteSample,WrongUserTests,LibraryChangeLimitTests}.cs` | test | rows, deletions, one limit for both | partly silent |
| `src/backend/AGENTS.md`, `src/backend/docs/{user-data,testing,code-architecture}.md`, the README of each changed project | docs | scope 2 and the new tables | `AgentIndexTests`, `MarkdownLinkTests`, `ProjectDocumentationTests` |

### Frontend, new

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|-------------------|------|-----------|----------------|---------------|
| `F src/shared/resume/index.ts`, `F src/shared/resume/resume-types.ts`, `F src/shared/resume/resolve-resume.ts`, `F src/shared/resume/resume-choices.ts`, `F src/shared/resume/resume-changes.ts`, `F src/shared/resume/library-index.ts` | utility (pure) | transform | `F src/shared/formatted-text/canonical-runs.ts`, `F src/features/library/library-kinds.ts` | partial |
| `F src/shared/resume/resume-fixture.ts` | test | transform | `mockFilledLibrary` in `F src/api/library-mock-scenarios.ts:104-189` | partial |
| `F src/shared/resume/resolve-resume.test.ts`, `F src/shared/resume/resume-choices.test.ts`, `F src/shared/resume/resume-changes.test.ts` | test | transform | `F src/shared/formatted-text/canonical-runs.test.ts`, `F src/app/return-path.test.ts` (`test.for`) | role-match |
| `F src/shared/library-view/index.ts` and the moved parts (see "What moves") | component, utility | transform | the files themselves in `F src/features/library/` | exact |
| `F src/api/resume-changes.ts`, `F src/api/resume-changes.test.ts` | service (queue) | event-driven | `F src/api/account-calls.ts:73-97`; `F src/features/library/use-list-moves.ts` | partial |
| `F src/api/resume-query.ts`, `F src/api/resume-calls.ts`, `F src/api/resume-calls.test.tsx` | hook | request-response | `F src/api/library-query.ts`, `F src/api/library-calls.ts` | exact |
| `F src/api/resume-mock-scenarios.ts`, `F src/api/resume-mock-store.ts`, `F src/api/resume-mock-fixtures.ts`, `F src/api/resume-mock-scenarios.test.ts` | test | request-response | `F src/api/library-mock-scenarios.ts`; `library-mock-store.ts`, `library-mock-fixtures.ts` (05-16) | exact |
| `F src/app/unsaved-changes.ts`, `F src/app/unsaved-changes.test.tsx` | hook | event-driven | `F src/app/fresh-after-return.ts` | role-match |
| `F src/features/resumes/index.ts` | config | - | `F src/features/library/index.ts` | exact |
| `F src/features/resumes/resumes-screen.tsx`, `F src/features/resumes/use-resumes-load.ts` | component, hook | request-response | `F src/features/library/library-screen.tsx` | exact |
| `F src/features/resumes/resume-row.tsx`, `F src/features/resumes/resume-name-form.tsx`, `F src/features/resumes/resume-delete.tsx`, `F src/features/resumes/resume-moment.ts` | component | CRUD | `item-view.tsx`, `item-form.tsx`, `delete-question.tsx`, `date-texts.ts` in `F src/features/library/` | role-match |
| `F src/features/resumes/composer-screen.tsx`, `F src/features/resumes/use-composer-load.ts`, `F src/features/resumes/gone-page.tsx` | component, hook | request-response | `F src/features/library/library-screen.tsx:175-259`; `NotFoundScreen` of `F src/app/fallback-screens.tsx` | role-match |
| `F src/features/resumes/use-resume-changes.ts` | hook | event-driven | none | none |
| `F src/features/resumes/save-bar.tsx`, `F src/features/resumes/use-bar-in-place.ts` | component, hook | event-driven | `F src/shared/ui/form-message.tsx` (dot, text, trace id), `F src/features/library/keep-form-in-place.ts` | partial |
| `F src/features/resumes/choice-row.tsx`, `F src/features/resumes/choice-actions.tsx` | component | event-driven | `F src/shared/ui/checkbox-field.tsx`, `F src/features/library/item-actions.tsx` | role-match |
| `F src/features/resumes/choice-section.tsx`, `F src/features/resumes/choices-part.tsx`, `F src/features/resumes/choice-texts.ts`, `F src/features/resumes/new-items-line.tsx` | component, utility | transform | `F src/features/library/item-section.tsx`, `contact-kinds.ts` | role-match |
| `F src/features/resumes/resume-content.tsx`, `F src/features/resumes/content-item.tsx` | component | transform | `DatedTextLines` in `F src/features/library/dated-text.tsx:161-176`; `<kind>-view.tsx` (05-18 to 05-20) | role-match |
| `F src/features/resumes/use-joined-announcements.ts` | hook | event-driven | `F src/features/library/announcement-region.tsx` | partial |
| `F src/features/resumes/*.module.css` | config | - | `library-screen.module.css`, `item-card.module.css` in `F src/features/library/` | role-match |
| `F src/features/resumes/*.test.tsx`, `F src/features/resumes/resumes-test-page.tsx`, `F src/features/resumes/large-resume.test.tsx` | test | request-response | `F src/features/library/library-test-page.tsx`, `library-screen.test.tsx`; `large-library.test.tsx` (05-17) | exact |
| `F src/shared/i18n/locales/en/resumes.json`, `F src/shared/i18n/locales/es/resumes.json`, `F src/shared/i18n/locales-resumes.test.ts` | config, test | - | `library.json`; `F src/shared/i18n/locales.test.ts:447-462` | exact |
| `F tooling/proofs/resume-module-imports.test.ts`, `F proofs/resume-module-imports/known-bad/**`, `F proofs/resume-module-imports/clean/**` | test | batch | `F tooling/proofs/formatted-text-rules.test.ts`, `F proofs/editor-import/**` | exact |
| `F e2e/resume.ts`, `F e2e/resume-list.spec.ts`, `F e2e/resume-selection.spec.ts`, `F e2e/resume-new-items.spec.ts`, `F e2e/resume-content.spec.ts`, `F e2e/resume-keyboard.spec.ts`, `F e2e/resume-narrow.spec.ts`, `F e2e/resume-two-tabs.spec.ts`, `F e2e/resume-isolation.spec.ts` | test | request-response | `F e2e/library.ts`, `F e2e/library-*.spec.ts` | exact |
| `F docs/resume-resolver.md` (table of cases), `F docs/decisions/0005-<name>.md` | docs | - | `F docs/rules.md`, `F docs/decisions/0004-formatted-text.md` | role-match |

### Frontend, modified

| New/Modified File | Role | What changes | Checks that notice |
|-------------------|------|--------------|--------------------|
| `F src/app/router.tsx`, `F src/app/return-path.ts`, `F src/app/session-guards.tsx`, `F src/app/account-nav.tsx` | route | two routes, target of a return, header | `return-path.test.ts:41-47`, type check |
| `F src/app/query-client.ts` or `F src/app/main.tsx` | config | starts the question before the tab closes | own test |
| `F src/api/user-data.ts`, `F src/api/index.ts`, `F src/api/mock-worker.ts`, `F src/api/mock-scenarios.ts` | service | the queue leaves with the data; exports; mocks | `user-data.test.ts:16-29` |
| `F contract/api.json`, `F src/api/generated/**` | config | written by a command, never by hand | `check-generated`, `generated-mocks.test.ts:76-78` |
| `F src/shared/testing/screen-harness.tsx` | test | two paths in `appPaths` (22-34) | silent |
| `F src/shared/ui/checkbox-field.tsx` | component | joins a description from outside, if it is used for a choice | `checkbox-field.test.tsx` |
| `F src/shared/i18n/resources.ts`, `F src/shared/i18n/locales/{en,es}/{common,library,legal}.json`, `F src/shared/i18n/locales.test.ts`, `F src/shared/legal/document-versions.ts` | config | texts, version `2027-01-draft-3` | type check, `locales.test.ts`, `document-versions.test.ts` of `tooling/` |
| `F src/features/library/delete-question.tsx` and every file that imports a moved part | component | the sentence on resumes; imports | its tests |
| `F eslint.config.ts`, `F docs/rules.md`, `F docs/rule-matrix.md`, `F docs/README.md` | config, docs | F-42 | `check:matrix` |
| `F vitest.config.ts`, `F tsconfig.app.json`, `F tsconfig.test.json` | config | every shared test file without `.test.` | coverage and type check; partly silent |
| `F playwright.config.ts` | config | line 33 | silent: the limit of 600 is hit by chance |
| `F src/app/*.test.tsx`, `F src/features/account/*.test.tsx`, `F e2e/*.spec.ts`, `F e2e/account.ts`, `F e2e/library.ts` (list in RESEARCH, Inventory, plus `e2e/google-sign-up.spec.ts`) | test | the page after sign-in | themselves |

---

## Pattern Assignments: Backend

Checks for **every** backend file: the build (every rule is an error: each argument is named, one type per file, XML
docs, 120 characters a line, no primary constructor, at most 20 methods, 15 fields and 500 lines a type and 60 lines a
member), `SourceFileTests`, and `ProjectDocumentationTests` when a project reference changes. Test methods follow
`Method_State_Expected` (`TestNameTests`).

### `B Domain/Resumes/Resume.cs` (model, CRUD)

**Analog:** `B Domain/Library/Profile.cs` (11-67). An owned row with a version, an edit that answers whether something
changed, and the constructor for EF Core:

```csharp
internal bool Edit(ProfileValues values)          // lines 46-60
{
    if (string.Equals(a: FullName, b: values.FullName, comparisonType: StringComparison.Ordinal)
            && string.Equals(a: Location, b: values.Location, comparisonType: StringComparison.Ordinal))
    {
        return false;
    }

    FullName = values.FullName;
    Location = values.Location;
    Version++;
    return true;
}

[Obsolete(message: "For EF Core only.")]          // lines 62-66
private Profile()
{
    FullName = string.Empty;
}
```

Take `CreatedAt`, `DeletedAt` and `MarkDeleted(deletedAt:)` from `B Domain/Library/LibraryItem.cs`. "The same name keeps
the version" is the `return false` above.

**Checks:** `TimeConventionTests` `_timeColumns` (`B IntegrationTests/Persistence/TimeConventionTests.cs:160-172`) is a
list by hand and silent. Add `resume.created_at` and `resume.deleted_at`.

### `B Domain/Resumes/ResumeNameValues.cs` (check)

**Analog:** `B Domain/Library/SkillGroupValues.cs:14-22`

```csharp
public static Checked<SkillGroupValues> Check(string? name)
{
    var reader = new ValueReader();
    var values = new SkillGroupValues(name: reader.ReadRequired(
            field: LibraryField.Name,
            value: name,
            limit: LibraryLimits.MaxNameLength));
    return reader.Answer(values: values);
}
```

Use the same field: it gives the path `name` in the answer. Do not derive from `RootValues<T>`: that is for items of the
library. `ValueReader` is internal to the domain, so the new folder can use it.

### `B Domain/Resumes/UserResume.cs` (aggregate, transform)

**Analog:** `B Domain/Library/UserLibrary.cs`

- Constructor that refuses rows of another owner or a deleted row: 21-41.
- Edit, in the order not found, then version: 158-169. Delete: 180-200.
- The order of a whole list, which is the rule CONTEXT wants, 212-226:

```csharp
if (isParentMissing || !ids.All(predicate: listed.Contains))
{
    return Refuse(outcome: LibraryChangeOutcome.NotFound);
}

return ids.Count == list.Count && listed.SetEquals(other: ids)
        ? Done(hasChanged: LibraryList.Arrange(list: list, ids: ids), item: null)
        : Refuse(outcome: LibraryChangeOutcome.OrderChanged);
```

- `Done` and `Refuse`: 246-258.

**What differs, and has no model:**

- `LibraryList.Arrange` (`B Domain/Library/LibraryList.cs:118-132`) keeps the positions that exist. A row of a resume may
  not exist yet, and its position may be empty. Write the positions from 1 on and make the missing rows.
- The library is given as an outline (`id`, `kind`, `parent_id`), so "a whole list" is asked of the outline and not of the
  rows of the resume.
- The order of the sections spans two tables: fixed sections have a row in `resume_section`, own sections take
  `position` of their `resume_item`.
- A change that changes nothing answers `Done` with `hasChanged: false`. Nothing is saved and no number is raised.

**Checks:** `ResumeRuleTests` after the model of `B IntegrationTests/Domain/UserLibraryTests.cs`. New numbers of actions
fail `KindAndActions_All_AreThePinnedOnes` there (83-95) until they are pinned.

### `B DAL/ChangeLog/ChangeCapture.cs` and its parts (service)

The places that know only the library today:

| Lines | Today |
|-------|-------|
| 71 | `changes.Entries<LibraryCounter>().Any(predicate: IsChangedByHand)` |
| 82-87 | `EntityEntry<LibraryCounter>`, `counter.Property(propertyExpression: row => row.Revision)` |
| 107-117 | `CounterOf` finds the first counter of the owner |
| 125 | `scopeId: counter.AccountId` |
| 160 | `row is LibraryItem { DeletedAt: not null }` |

To read a property through an interface, copy `OwnerCheck` (`B DAL/Persistence/OwnerCheck.cs:42-46`):

```csharp
PropertyEntry<IOwnedEntity, Guid> owner = row.Property<Guid>(propertyName: nameof(IOwnedEntity.AccountId));
return owner.CurrentValue == ownerId && owner.OriginalValue == ownerId;
```

`ChangeStamp` (constructor with `scope`, `action`, `changedAt`) gets `scopeId`. Its callers: `LibraryStore.cs:188` and
the four test files of row 3 above.

`StateWriters` writes the shared fields only for a `LibraryItem` (45-48), and the list `_writers` (57-73) gets three
lines. Keep `Format = 1` (24).

**Checks:** `ChangeLogTests` walks `Enum.GetValues<ChangedItemKind>()` twice (279-305, 314-329) and expects that
`LibraryFiller` fills every kind: split both walks by scope. `LibrarySaveTests`, `OwnedSaveTests` and `OwnedContextTests`
prove that the library behaves as before.

### `B DAL/ChangeLog/BeatenSaves.cs` (utility, batch)

**Analog:** the loop of `B DAL/Library/LibraryStore.cs:53-76`, `Tries` (83) and `IsBeaten` (94-99), moved and not copied:

```csharp
for (int attempt = 1; ; attempt++)
{
    try
    {
        return await TryAsync(...);
    }
    catch (DbUpdateException error) when (attempt < Tries && IsBeaten(error: error))
    {
        DalLog.LibrarySaveBeaten(logger: _logger, attempt: attempt);
    }
    catch (DbUpdateException error) when (DatabaseProvider.IsNamedRowMissing(error: error))
    {
        if (await IsStoredAsync(accountId: accountId, cancellationToken: cancellationToken))
        {
            throw;
        }

        return null;
    }
}
```

`IsNamedRowMissing` means "the account is gone" for the library. A resume has foreign keys to `resume` and `library_item`
too. Items and resumes are only marked as deleted, so the reading stays right: a missing row is a missing account. Keep
the check `IsStoredAsync`, which throws for any other cause.

The line of the log is an argument: `LibrarySaveBeaten` has the event 2005 and its text is read by a test. The resume
gets its own line with 2006 in `B DAL/Persistence/DalLog.cs` (model: 41-50).

### `B DAL/Resumes/ResumeRevision.cs` and its mapping

**Analog:** `B DAL/Library/LibraryCounter.cs:11-38`, `LibraryCounterMapping.cs:14-29`

```csharp
builder.Property(propertyExpression: counter => counter.Revision)
        .HasColumnName(name: "revision")
        .IsConcurrencyToken();
```

The key has two columns (`account_id`, `resume_id`), so take `HasKey` and the second foreign key from the mapping below.

### The mappings of `resume`, `resume_item`, `resume_section`

**Analog:** `B DAL/Library/LibraryItemMapping.cs:19-72`

```csharp
builder.HasKey(keyExpression: item => new { item.AccountId, item.Id }).HasName(name: "pk_library_item");
builder.HasQueryFilter(filterKey: DeletedFilterName, filter: item => item.DeletedAt == null);
builder.HasOne<Account>()
        .WithMany()
        .HasForeignKey(foreignKeyExpression: item => item.AccountId)
        .HasConstraintName(name: "fk_library_item_account_account_id")
        .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
builder.HasOne<LibraryItem>()
        .WithMany()
        .HasForeignKey(foreignKeyExpression: item => new { item.AccountId, item.ParentId })
        .HasConstraintName(name: "fk_library_item_library_item_account_id_parent_id")
        .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
builder.HasIndex(indexExpression: item => new { item.AccountId, item.ParentId })
        .HasDatabaseName(name: "ix_library_item_account_id_parent_id");
```

The recipe is `src/backend/docs/user-data.md`, "Adding a table", steps 1 to 9. Foreign keys between two different owned
classes do not exist yet; the form is the same.

**Checks:** `OwnedModelTests` (owner, key, cascade, `NoAction`, recorded or listed), `OwnedModelCheck.NotRecorded`
(35-41, one more line, count 4), `AccountStoreTests` (28 entities, zeros, `CountRowsAsync` at 830-863),
`StoredLibraryRows._tables` (62) and `ReadAsync` (41-48), `MigrationChainTests`, `FreshHostLogTests`.

### The three state writers

**Analog:** `B DAL/ChangeLog/ProfileStateWriter.cs:8-31`. Each field stands under the name of its column, also when it is
empty. Model for a missing number: a writer of an item with an empty value; a missing flag is written as JSON null.
Write `created_at` in UTC as `StateWriters.WriteSharedFields` does (line 86).

**Checks:** `ChangeLogTests` compares the members of a state with the columns of the table.

### `B DAL.Abstractions/Resumes/IResumeStore.cs` and `B DAL/Resumes/ResumeStore.cs`

**Analogs:** `B DAL.Abstractions/Library/ILibraryStore.cs:12-43` (the comment says what the change function may not do:
copy that promise), `B DAL/Library/LibraryStore.cs`.

- Read without tracking: 35-44.
- One try: 161-191. The order is account, counter, rows, change, save:

```csharp
await HoldCounterAsync(context: context, accountId: accountId, cancellationToken: cancellationToken);
UserLibrary library = await LoadAsync(...);
DateTimeOffset now = _clock.GetUtcNow();
LibraryChangeResult result = change(library, now);
if (!result.HasChanged)
{
    return result;
}

AddNewRows(context: context, library: library);
context.BeginChange(stamp: new ChangeStamp(scope: ChangeScope.Library, action: action, changedAt: now));
await context.SaveChangesAsync(cancellationToken: cancellationToken);
```

- `HoldCounterAsync` (116-127) **makes** a missing counter. Do not copy that: only the creation of a resume makes its
  counter, and a resume without one is a fault.

**No model:** the store reads two kinds of roots in one context (the resume and the outline of the library). Project the
outline with `Select`, so no item of the library is tracked and the save cannot record one. The list of resumes is a read
over many roots without their rows.

**Checks:** `IsolationBanTests` and `RawSqlBanTests` (no `IgnoreQueryFilters`, no raw SQL, no bulk write in DAL),
`BulkWriteExemptionTests`.

### `B DAL/Migrations/<timestamp>_Resumes.cs`

**Analog:** `B DAL/Migrations/20270101110349_Library.cs`. Scaffold it with the command of RESEARCH, Pattern 1, and change
nothing by hand. Accept it only with four `CreateTable`, three `CreateIndex` and four `DropTable`.

**Checks:** `MigrationChainTests` (see row 4 of the differences), `SourceFileTests.MigrationsFolder_InTheDalProject_HoldsOnlyScaffoldedFiles`.

### `B Application/Resumes/*` and `B Application.Abstractions/Resumes/*`

**Analogs:** `B Application/Library/SkillGroupService.cs:1-84`, `LibraryChangeRunner.cs`, `LibraryRegistration.cs:16-34`.

- The seed comes **before** the change function, so a repeat makes no second id (`NewSeed`, 56-60; used at 97-103):

```csharp
if (libraryId != accountId)
{
    return Ended<TDto>(outcome: LibraryOutcome.NotFound);
}

ItemSeed seed = NewSeed();
```

- From a result to an outcome: `ChangeAsync` 279-300, `OutcomeOf` 328-342.
- The check of ids: 312-326 (bound and path become arguments).

The outcomes of today are enough: `NotFound`, `ItemChanged`, `OrderChanged`, `ListFull`, `Invalid`, `AccountGone`.
Decide once whether the resume uses `LibraryOutcome` and `LibraryResultDto<T>` or gets its own. Using them keeps
`LibraryAnswers` usable as it is.

**Checks:** use cases are tested on a store in memory that runs each change twice
(`B IntegrationTests/Library/InMemoryLibraryStore.cs:38-64`, `IsBeatenOnce`), so an id made inside the function is found.
The test project does not reference the application layer; the use cases are reached by name there.

### `B API.Abstractions/Resumes/*`

**Analogs:** `AddSkillGroupRequestDto.cs`, `EditSkillGroupRequestDto.cs`, `OrderRequestDto.cs` (the last one in full):

```csharp
public sealed class OrderRequestDto
{
    public OrderRequestDto(IReadOnlyList<Guid> ids)
    {
        Ids = ids;
    }

    public IReadOnlyList<Guid> Ids { get; private set; }
}
```

**Checks:** `ContractTypeTests` (names end in `Dto`, one constructor with every property, no public setter, an enum starts
with `Unknown = 0` and pins every name with `JsonStringEnumMemberName`), `ApiContractTests`, and `F contract/api.json`.
An entry of the section order has two members of which exactly one is set. No DTO does that yet: make both nullable and
check it in the use case.

### `B API/Resumes/*`

**Analogs:** the group in `B API/Library/LibraryEndpoints.cs:25-63`, one endpoint in `SkillGroupEndpoints.cs:68-84`, a read
in `GetLibraryEndpoint.cs:33-69`.

```csharp
RouteGroupBuilder library = app.MapGroup(prefix: string.Empty);
library.WithTags(Tag)
        .RequireAuthorization()
        .AddEndpointFilter(routeHandlerFilter: ForbidStoring)
        .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
        .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
...
changes.AddEndpointFilter<LibraryChangeLimit>()
        .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests);
```

Answers: `LibraryAnswers.AnswerWithItemAsync` (63-83), `AnswerWithoutItemAsync` (95-118) for the delete, `RefuseAsync`
(124-149). `KindRoutes.Map` (55-65) shows the declared 400, 404 and 409. It fits no resume, because every change answers
the whole resume and there are two orders. Share `ForbidStoring` instead of copying it.

Map the group in `B API/ApiRegistration.cs` beside `MapLibrary` (138).

**Checks (walks over all routes):** see "Walks" under Shared Patterns.

### The name of the limit

`B API/Protection/LibraryChangeCount.cs` holds one count for the host, by account (13-57). So routes of resumes that use
the same filter count together with those of the library at once. Only names change: `RateLimitOptions.cs:49`,
`RateLimitOptionsValidator.cs:45-48` (the key in the message comes from `nameof`), `appsettings.json`,
`LibraryChangeLimitTests.cs:419-420`, `HostSettingsTests`, `ResumeApiFactory`, `F playwright.config.ts:33`.

---

## Pattern Assignments: Frontend

Checks for **every** file under `F src/`: type check, ESLint with zero warnings (TSDoc on exports, bodies of at most 60
lines and without comments, at most 3 optional props, kebab-case names, no literal text on a page, named exports only),
Prettier, jscpd (`F .jscpd.json`: 6 lines or 20 tokens, tests included, threshold 0), coverage of 90 and 80 percent, and
the boundaries (`F eslint.config.ts:409-431`): shared may import shared and api by their index, api only the generated
client.

### `F src/shared/resume/*` (pure, transform)

**Closest analogs, both only in form:**

1. `F src/shared/formatted-text/canonical-runs.ts` (1-73): small functions over readonly values, composed at the end,
   nothing but a type imported from beside it.

```ts
export const toCanonicalRuns = (runs: readonly TextRun[]): TextRun[] =>
  join(withoutBoldEdges(withSingleBlanks(toSigns(runs))));
```

2. `F src/features/library/library-kinds.ts` (39-57): a table of the kinds with the parent and the lists of each, which
   does not compile without an entry. Plan 05-17 fills it with all 13 kinds. Build `library-index.ts` in this shape, over the module's own types.

```ts
export const libraryKinds = {
  role: {
    parent: "job",
    listsOf: ({ jobs }) => jobs.map(({ id, roles }) => ({ parentId: id, items: roles })),
  },
  ...
} as const satisfies Readonly<Record<ListedKind, KindPlace>>;
```

The module may not import that file. Two tables of the same kinds stand side by side then; jscpd compares tokens, so
give this one another form (name of the member instead of a function) or expect a clone.

**Exports:** one `index.ts` with named exports and types apart, as `F src/shared/formatted-text/index.ts:1-9`.

**Null and missing:** the model for turning null into missing is `F src/features/library/library-runs.ts:11-12`:
`link: link ?? undefined`.

**Checks:** the new rule F-42, plus every check above. The first ban block has to ignore the folder, see "Lint rule".

### The tests of the resolver

**Analog:** `test.for` with a table of named cases, `F src/app/return-path.test.ts:16-39`

```ts
test.for([
  { name: "a missing value", value: undefined },
  ...
])("everything else gives /account: $name", ({ value }) => {
  expect(safeReturnPath(value)).toBe("/account");
});
```

The names of the cases are the rows of the table in the doc. Nothing compares a doc with tests today: give both the same
short id (`R-01`) and let a tooling test compare them, or say that it is a review item.

`F src/shared/resume/resume-fixture.ts` is no `.test.` file. It then needs a line in **five** places: `testOnlyFiles`
(`F eslint.config.ts:78-85`), `coverage.exclude` (`F vitest.config.ts:50-59`), `exclude` of `F tsconfig.app.json:28-36`,
`include` of `F tsconfig.test.json:6-17`, and a row FX-40 or later in `F docs/rule-matrix.md` (last one: FX-39, line 137).
Put the fixture under `F src/shared/testing/` instead and all five have it already; then only tests can import it, which
is what F-41 wants.

### `F src/shared/library-view/*` (what moves)

Checked by the imports of today:

| File in `F src/features/library/` | What it imports | Before the move |
|-----------------------------------|-----------------|-----------------|
| `partial-date.ts` | `libraryLimits` (line 1; used at 54) | take `firstYear` and `lastYear` along. `F e2e/library-narrow.spec.ts:2` imports `library-limits.ts` by its path: leave that file where it is |
| `date-texts.ts` | `partial-date` | none |
| `contact-kinds.ts` | `contactValueKinds`, `ContactKind` from `item-values` (4-5) | move these two along and let `item-values` import them |
| `library-runs.ts` | api types, `formatted-text` | `toRunRequests` (20-21) belongs to forms and stays |
| `dated-text.tsx` | fields, forms, `text-part` | only `DatedTextLines` (161-176) and `StoredDatedText` (34-37) move. The file holds the fields too |
| `web-link.tsx` | `TextField` | only `StoredLink` (44-51) moves |
| `announcement-region.tsx` | shared modules only | "when to empty" (42-53) becomes an argument |
| `library-load.tsx` | its text by `t("load.savedNotShown")`, `styles` of `library-screen.module.css` | texts from outside; the classes `.load` and `.retry` go along |
| `answer-in-sight.ts` | shared modules only | 05-12 changes it: it then asks `use-library-focus.ts`. Look again |
| `conflict-block.tsx` | shared modules only | none |
| `use-open-part.ts`, `use-leaving-guard.ts` | `LibraryPlace` as a type | a type parameter for the place |
| `section-links.tsx`, `use-section-address.ts` (05-12) | `librarySections` of `library-sections.ts` (05-12) | the list becomes a prop |
| `keep-form-in-place.ts` | nothing | the composer needs the same measure for a moved button |

All of these read the namespace `library` by `useTranslation("library")`. That works in shared. Tests move with their
file. The index of the new module has to be the only way in.

**Checks:** boundaries, `check-file-names`, test placement (a test stands beside its file), `F docs/README.md` by hand.

### `F src/api/resume-query.ts` (hook, request-response)

**Analog:** `F src/api/library-query.ts:25-35`

```ts
export const libraryQueryOptions = () =>
  queryOptions({
    queryKey: [...userDataKey, "library"] as const,
    queryFn: () => getLibrary(),
    staleTime: 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    retry: false,
    structuralSharing: false,
  });
```

- The key of one resume ends with its id. The key must start with `userDataKey`, or the data outlives its user.
- The composer asks both again when the browser shows the tab: override `refetchOnWindowFocus` **at the composer's**
  `useQuery`, as `{ ...libraryQueryOptions(), ... }` in `F src/features/library/library-screen.tsx:181` does with
  `enabled`. `/library` keeps the setting of the options.
- `gcTime: 0` drops the answer with the page. The queue then has no base for its changes: "store the answer if it is not
  older than the cache" finds no cache. Keep the last answer in the queue, or give the resume a longer `gcTime`.

**Checks:** `F src/api/user-data.test.ts:16-29` lists every `*QueryOptions` export by name.

### `F src/api/resume-calls.ts` (hook)

**Analog:** `F src/api/library-calls.ts`: `sentCall` (101-112) and `libraryCall` (124-137); both move to
`F src/api/library-call.ts` with 05-16. Create, rename and delete of a resume fit them. `sentOnce`
(`F src/api/sent-once.ts:6`) is `{ retry: false, gcTime: 0 }`.

### `F src/api/resume-changes.ts` (queue, event-driven)

**No model for the whole.** Parts to copy:

1. State by query client, and "one after another", `F src/api/account-calls.ts:77-97`:

```ts
const lastCookieCalls = new WeakMap<QueryClient, Promise<unknown>>();

const sendInTurn = (queryClient: QueryClient, send: () => Promise<void>): Promise<void> => {
  const turn = lastCookieCalls.get(queryClient) ?? Promise.resolve();
  const sent = turn.then(send);
  lastCookieCalls.set(
    queryClient,
    sent.catch(() => undefined),
  );
  return sent;
};
```

   It sends the next call after a failure too. That is the one thing the queue must not do.

2. Waiting for the session after an error that says it is lost, `F src/api/library-calls.ts:85-90`. In the app shell the
   401 rule hangs on the caches of the query client (`F src/app/query-client.ts:19-23`, `36-46`), so it does not see a call
   of the queue. The queue calls `markSessionStale` itself when `isSessionLostError(error)`.

3. A read that gives way to another one that came between, `readStoredLibrary`, `F src/api/library-calls.ts:318-345`.

4. What is held over the stored state, `F src/features/library/use-list-moves.ts:129-137` and `170-199`: an immutable state
   that is replaced as a whole, and a pure function that brings it up to date. This is the style for the steps of the queue.

5. The place where it ends, `F src/api/user-data.ts:22-25`:

```ts
export const dropUserData = (queryClient: QueryClient): void => {
  void queryClient.cancelQueries({ queryKey: userDataKey });
  queryClient.removeQueries({ queryKey: userDataKey });
};
```

   `dropAll` goes in here. Every way to another account passes this function: `F src/app/user-data-rule.ts:50` and
   `F src/features/library/library-screen.tsx:194`.

`useSyncExternalStore` is used nowhere yet. Its snapshot has to be the same object until something changed.

**Checks:** boundaries: this file may import only the generated client and its neighbours in `src/api/`, so the type of a
change is declared here. `F src/app/user-data-rule.test.tsx` gets a case: waiting changes leave with the account.

### `F src/api/resume-mock-*.ts` (test)

**Analog:** `F src/api/library-mock-scenarios.ts`: recorded requests (75, 242), held ones (249-259), the 401 for a
signed-out session, the handlers (615-643). "The first handler whose path fits takes a request, so the order of a list
comes before an item of it": the same holds for `/items/order` and `/{resumeId}`. Wire them in
`F src/api/mock-worker.ts:73-91` (start), `133-136` (apply), `166-171` (reset), `180-187` (stop). A held request that is
not released keeps the stop waiting for ever.

The file has 643 lines and is split by 05-16 into `library-mock-fixtures.ts`, `library-mock-store.ts` and
`library-mock-item-answers.ts`. Start with that split. MSW is loaded only by `import()`.

**Checks:** `F src/api/generated-mocks.test.ts:30-78`: a line in `schemaOfMock` for each new mock, and the new module in
`mockModules`; "no mock code in the production build".

### `F src/app/router.tsx`, `return-path.ts`, `session-guards.tsx`

**Analog:** `F src/app/router.tsx:212-216` for a page behind the guard:

```ts
const libraryRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/library",
  ...behindSession(LibraryScreen),
});
```

Add the route to `addChildren` (218-230) and to the comment (232-257: it counts pages and names every route). A route with
a parameter does not exist yet. A small page component reads it with `getRouteApi("/resumes/$resumeId").useParams()`, as
`AccountPage` reads its search value (135-144), and gives the screen `key={resumeId}`.

`F src/app/return-path.ts:37` compares by equality and gives a path. It becomes a target with params (RESEARCH, Pattern
9). `F src/app/session-guards.tsx:102` uses it in `<Navigate to=...>`. `RequireSession` (54) takes the path of the match,
which is the concrete one: nothing to change.

**Checks:** `F src/app/return-path.test.ts:41-47` compares the list with `router.routesByPath`, and its bad cases (16-37)
need the ones for the pattern: another site, a climbing path, a search value, a fragment, a slash at the end, upper-case
letters. `F src/shared/testing/screen-harness.tsx:22-34` keeps its own list of paths and is silent.

### `F src/app/account-nav.tsx`

**Analog:** itself, 109-118. A router link marks itself with `aria-current` on `/resumes` and on `/resumes/{id}`, because
it also matches longer addresses; `exact` (44) is only for "Sign up". 05-12 changes the link "Library" here. Comment
59-60 names the items in order.

### `F src/app/unsaved-changes.ts`

**Analog:** `F src/app/fresh-after-return.ts:17-28`: a function that starts a rule with a listener on `window` and answers
the function that ends it. Started where the query client is made (`F src/app/query-client.ts:48`).

Use a plain `beforeunload` listener that is on the window only while `hasUnsaved()` is true. `useBlocker`
(`F src/features/library/use-leaving-guard.ts:20-23`) is for a page and holds links too, which the composer must not do.
Test model: `asksBeforeUnload` in `F src/features/library/use-leaving-guard.test.tsx:188-192`.

### `F src/features/resumes/resumes-screen.tsx` and its parts

**Analog:** `F src/features/library/library-screen.tsx`

- Session first, then the data, and the account check by `libraryId`: `useOwnLibrary` 175-200.
- One load with one failure, "Try again" asks only what failed, focus on the title: `useLibraryLoad` 215-259.
- "Saved but not read again": 226, 252-257.
- The frame, title first and the announcement region directly after it: 272-288.

```tsx
<section>
  <PageTitle>{t("page.title")}</PageTitle>
  <AnnouncementRegion announceRef={announceRef} />
  <p className={styles["sentence"]}>{t("page.sentence")}</p>
  ...
</section>
```

Both new pages need this load with other queries. Make the hook general (a list of requests and what is shown) and let
the library use it too, or jscpd finds three copies. The list of resumes carries `libraryId` by CONTEXT, so the check of
another account works on it in the same way, and `POST /api/resumes` takes the id from there.

**The name form:** `useFormRequest` of `@/shared/forms` with `TextField` and `FormMessage`
(`F src/shared/forms/use-form-request.ts:45-83`), not `item-form.tsx`, which is tied to `LibraryPage`. The conflict:
`ConflictBlock` (`F src/features/library/conflict-block.tsx:40-60`). Problem codes: a table over `ProblemCode` that does
not compile without an entry, as `F src/features/library/library-texts.ts:95-114`.

**The question:** look and roles of `F src/features/library/delete-question.tsx:89-123`: `role="group"`, named by its
text, `tabIndex={-1}`, the red button, then "Keep it". The component itself needs a `LibraryPage`. Take out its drawing as
a shared part (texts, state and two functions as props) and use it in both places.

**The date with a time:** nothing in `F src/` formats a moment today; there is no `Intl.DateTimeFormat` at all. Take the
month from `monthNames` (`F src/features/library/partial-date.ts:6-19`) and `t("month.<name>")` as
`F src/features/library/date-texts.ts:34-40` does, and read day, hour and minute from a `Date` in local time.

### `F src/features/resumes/composer-screen.tsx`

Same load as above, over session, library and resume. Differences without a model: the page asks again when the tab is
shown, keeps what it shows when that read fails, and a `404` of the resume is a state of the page (`gone-page.tsx`) and no
failure. Only the first load uses the load block.

Layout: `F src/features/library/item-card.module.css:48-55` shows the grid at 960 px. There is no sticky element in the
app yet.

### `F src/features/resumes/save-bar.tsx`

**Analog for the look only:** `F src/shared/ui/form-message.tsx:67-79`: text with `data-tone`, an `alert` that is a new
element for each `alertKey`, and the trace id line outside of it.

```tsx
<p key={problem.alertKey} className={styles["line"]} role="alert" data-tone="problem">
  {problem.text}
</p>
```

The bar has no `role="status"`. The reason of a failure comes from `toRequestDisplayState` with `toFormProblem` and
`useProblemProps`, as in `F src/features/library/move-problem.tsx:26-44`. "Try again" is `TryAgainButton`
(`F src/shared/forms/try-again-button.tsx:25-33`), which waits with `aria-disabled` and keeps focus.

**Scrolling:** `F src/features/library/keep-form-in-place.ts:9-17` is the measure and the correction:

```ts
const before = element?.getBoundingClientRect().top;
return () => {
  if (element?.isConnected === true && before !== undefined) {
    window.scrollBy({ top: element.getBoundingClientRect().top - before, behavior: "instant" });
  }
};
```

It is called before the change and its answer in `useLayoutEffect` (`use-list-moves.ts:323-325`). Scroll anchoring is not
switched off on the library page; the composer does it on the root and takes it back when it leaves.

### `F src/features/resumes/choice-row.tsx`

**Analog:** `F src/shared/ui/checkbox-field.tsx:36-59`, and its look in `checkbox-field.module.css` (16 px box, 8 px gap,
4 px above). The part overwrites `aria-describedby` with the id of its error line (51). Either join both ids there, with a
test, or write the row beside it. With a row of its own the same look stands twice: share the CSS classes by
`composes` or expect nothing from jscpd, which does not read CSS.

The row is a `memo` (none in the app yet) and gets plain values and one stable function. So no `useTranslation` in it.
`Button` with `variant="outlined"` and `size="compact"` is used in `F src/features/library/item-actions.tsx`.

Names of buttons: the visible text first, then the item, as in `item-actions.tsx`. Texts of a user get `dir="auto"`
(`F src/features/library/contact-form.tsx:40-43`).

### `F src/features/resumes/resume-content.tsx`

**Analog:** `DatedTextLines`, `F src/features/library/dated-text.tsx:161-176`: each line only when it is given. Runs by
`FormattedText` (`F src/shared/formatted-text/formatted-text.tsx:67`), links by `StoredLink`
(`F src/features/library/web-link.tsx:44-51`), contacts by `contactLookOf` and `useContactName`
(`F src/features/library/contact-kinds.ts:57-80`). `<kind>-view.tsx` (05-18, 05-19, 05-20) hold what an item shows; they
have heading levels of the library, so check each one before it is used.

### `F src/features/resumes/use-joined-announcements.ts`

**Analog:** `F src/features/library/announcement-region.tsx:37-70`: a region that keeps its text itself, and a stable
function by a ref. New: half a second of waiting, joining of at most three texts, replacement by the same item or list.
The one timer of a hook today is in `F src/features/account/use-google-trip.ts:38`; clear this one when
the page leaves.

### Texts

**Analog:** `F src/shared/i18n/resources.ts:1-49`: two imports and a name in three places. `F src/shared/i18n/locales.test.ts`
has 462 lines; its model for a namespace is 447-462 (keys compared with a list, a fixed count, and no tag in a text). The
count of the library becomes 250.

`F src/shared/legal/document-versions.ts:9` and `B CompositionRoot/appsettings.json` change together
(`F tooling/document-versions.test.ts`).

**Checks:** `check:translations`, type check (a key that is missing in Spanish), `locales.test.ts:420-424` (link marks).

### Lint rule F-42

**Analog:** `F eslint.config.ts`: `SourceBan` (97-101), `banRules` (134-140), `sourceBlocks` (151-166), the three blocks
(436-445):

```ts
sourceBlocks(
  "user-app/i18n-imports",
  { files: "src/**/*.{ts,tsx}", ignores: ["src/shared/i18n/**", "src/shared/formatted-text/**"] },
  [translationLibraryBan, editorPackagesBan, rawHtmlBan],
),
```

Later blocks replace `no-restricted-imports` and `no-restricted-syntax` of earlier ones as a whole, so the new folder joins
the `ignores` of the first block and repeats all bans. `patterns` knows only `group` (99). `sourceBlocks` gives the tests
of a folder every ban but the one on the test helpers (158-164): the new ban has to be left out for tests in the same way.

**Proof:** `F tooling/proofs/formatted-text-rules.test.ts:19-58`: `codesIn(rule, file)` compares the rule ids in the order
of the lines, and the clean sample has to end with exit code 0. Samples: `F proofs/editor-import/known-bad/src/...`, with
the folders of the real app, because the blocks match by path.

**Matrix:** last row F-41 in `F docs/rule-matrix.md:86`; a section in `F docs/rules.md` after line 192 (model 175-183).
`check:matrix` compares both and the proof.

### Browser tests

**Analogs:**

| New | Model |
|-----|-------|
| `F e2e/resume.ts` | `F e2e/library.ts`: `openFilledLibrary` (418-461) sends the items by `fetch` from the page with the header `X-RC-Request: 1`. Make a resume the same way. 05-21 moves the content of the library to `library-content.ts` |
| `F e2e/resume-two-tabs.spec.ts` | `F e2e/library-two-tabs.spec.ts:87-93` (`openInTwoTabs`), 554-577 (`beforeunload`) |
| `F e2e/resume-isolation.spec.ts` | `F e2e/library-isolation.spec.ts:40-54` (`watchForFirstUser`: no word of the first user is shown even for a moment), 67-95 |
| `F e2e/resume-narrow.spec.ts` | `F e2e/library-narrow.spec.ts:87-112` (`readMisfits`) |
| `F e2e/resume-keyboard.spec.ts` | `F e2e/library-keyboard.spec.ts:89-143` (`expectSeenFocusOn`, `walk`), with `focusedStop`, `tabThrough` of `F e2e/account.ts:568-660` |

Steps that two specs need go into `F e2e/resume.ts`. Every spec imports `test` and `expect` from `F e2e/fixtures.ts`, which
fails on a request to a foreign origin.

**The page after sign-in:** `submitSignInForm` and `expectAccountPage` of `F e2e/account.ts:311`, `338`;
`signInNewAccount` of `F e2e/library.ts:108-115`. `F e2e/session.spec.ts:51` has an `expectAccountPage` of its own.

### The guard with 2,000 items

**Model:** `F src/features/library/large-library.test.tsx` (05-17): the real page with the mock library, one press, and the
result within 2 seconds. "It was seen failing once with a smaller limit" is a part of its acceptance; take it over. Today
there is only `F src/features/library/library-test-page.tsx` (makers of items, 62-152), which shows how a page for tests is
opened. A file like that needs the five places named above.

---

## Shared Patterns

### Walks over all routes (backend)

**Source:** `B IntegrationTests/Protection/RouteSamples.cs`. **Apply to:** all eight routes.

| Walk | Finds a forgotten resume route? |
|------|--------------------------------|
| `RoutesWithoutARow` (165-173), used by `WrongUserTests` | **Yes**: every route that needs a session has a row |
| `ContractIds` (`Find`): every `uuid` in a body of the contract is named by the row, also in lists and inner objects | **Yes**: `itemIds[]` and `sections[].itemId` |
| `WrongUserTests._deletions` (439-464) | **Yes**, for each new name of an id |
| `ChangesWithoutAnAction` (178-187) | **No, silent**: only under `ApiRoutes.Library` |
| `LibrarySecretLogTests.ShouldCoverEveryChangingRoute` (222-231) | **No, silent**: the same filter |
| `LibraryOrderTests.EveryOrderRoute_OfTheHost_HasAnEntryInTheTable` (35-57) | **No, silent** |
| `WrongUserTests.EveryLibraryRoute` (110-117) | **No, silent** |
| `ChangeLogRouteTests` (48-71) | Runs for each row with an action, and **fails** until it reads the counter of the scope |
| `LibraryChangeLimitTests` (348-375) | Runs for each row with an action; fits as it is |

`RowsOfAList` (454-495) gives five rows for a list of the library and does not fit. Write the rows of resumes one by one,
each with its body, its query (`version=1`) and its action. Widen the three filters to both prefixes in the same plan and
prove each with a forgotten route, as `ChangeLogRouteTests.Table_ChangingRouteWithoutAnAction_IsFound` does.

### The account is an argument

**Source:** `B API/Library/LibraryAnswers.cs:71-76`. **Apply to:** every endpoint and use case.

```csharp
if (!SessionAuthentication.TryGetAccountId(principal: httpContext.User, accountId: out Guid accountId))
{
    return await WayInAnswers.EndTheSessionAsync(
            authenticationService: authenticationService,
            httpContext: httpContext);
}
```

A resume or an item of another account is answered as one that does not exist.

### Data of a user in the browser

**Source:** `F src/api/user-data.ts`, `F src/app/user-data-rule.ts:40-52`, `F src/app/session-guards.tsx:60`. **Apply to:**
queries, the queue, both pages. A key starts with `userDataKey`; what is kept elsewhere ends in `dropUserData`; a page
behind `behindSession` starts anew with another account.

### Errors of a request

**Source:** `F src/shared/forms/`, `F src/features/library/move-problem.tsx:30-34`. **Apply to:** name form, question, load
blocks, bar. An error goes through `toRequestDisplayState`; no code of the server and no title of an answer is shown. A
result of a request that arrives after the page left is ignored by `useIsOnPage`.

### A button that waits

`aria-disabled` and not `disabled`, and the handler does nothing (`delete-question.tsx:82-87`, `103-115`). Focus stays.

### Tests of a page

`renderScreen` (`F src/shared/testing/screen-harness.tsx:58-82`) for a feature, `openAppAt` of `F src/app/app-harness.tsx` for
the app shell, `applyAccountMock` with `applyLibraryMock` for the state. Each call has its own query client, which is why a
`WeakMap` by client needs no reset. Notes of Phase 5: in WebKit a press with the pointer gives a button no focus, so a test
of focus uses the keyboard; the mock `offline` reads as a failed server there.

### Docs

`MarkdownLinkTests` and `AgentIndexTests`: every link exists with the same letters, and every doc is reached from the root
`AGENTS.md`. `DecisionRecordTests`: `NNNN-short-name.md`, a `Status:` line, Context, Decision, Consequences, and no number
twice in one folder. Backend 0010 comes with 05-22, so 0011; frontend 0005. Write "v1", "v2" for versions.

---

## No Analog Found

Plan more room for these, and take the patterns of RESEARCH.

| File | Role | Data Flow | Why there is no model |
|------|------|-----------|------------------------|
| `F src/shared/resume/*` | utility | transform | No module of the app is pure, shared by later phases and free of every import. Its output is a contract (`format: 1`) that Phases 7 and later read. The nearest file normalizes one text |
| Table of cases that is a doc and a test | docs, test | transform | Nothing keeps a doc and tests together but the rule matrix |
| A fixture of the full library with its written result | test | transform | The filled mock library holds single items, and until 05-16 no nine new kinds |
| `F src/api/resume-changes.ts` | service | event-driven | No change outlives its page today. No state lives outside React and the query cache; `useSyncExternalStore` is not used |
| `F src/features/resumes/use-resume-changes.ts` | hook | event-driven | Saving while the user goes on. In the library a move locks its list until it was read again (`use-list-moves.ts`), which is the opposite |
| `F src/features/resumes/save-bar.tsx`, `use-bar-in-place.ts` | component, hook | event-driven | No sticky element, no `scroll-padding-top`, no `overflow-anchor`, no `ResizeObserver` in the app |
| The content that scrolls in itself beside the choices, and finds the first difference of two values | component | transform | No area of the app scrolls in itself |
| `F src/features/resumes/use-joined-announcements.ts` | hook | event-driven | Announcements are said at once and replaced; none waits |
| `memo` rows and `replaceEqualDeep` over 2,000 choices | component | transform | `memo` is used nowhere |
| A date with a time of day in the zone of the browser | utility | transform | Only years and months are shown today |
| A route with a parameter, and a return address by a pattern | route | request-response | All 11 routes are fixed paths |
| A ban by `regex`, `no-restricted-globals`, `no-restricted-properties` | config | - | Not used in `eslint.config.ts` |
| `B DAL/Resumes/ResumeStore.cs`: many counters, and an outline of another aggregate | store | CRUD | One counter per account and one aggregate per store today |
| The order of the sections over two tables | model | transform | Every order of today is one list of one kind |
| A body entry with exactly one of two members | DTO | request-response | No request has such a choice |

---

## Metadata

**Analog search scope:** `src/backend/resume-constructor-core/` (all projects), `src/backend/docs/`, `src/frontend/user-app/`
(`src`, `tooling`, `proofs`, `e2e`, `docs`), `.planning/phases/05-library-sections/05-12`, `05-16` to `05-22` plans
**Not searched:** working copies outside the main checkout
**Analogs:** tracked files of git only
**Checked by:** reading and searching. No build, no test, no lint and no server was run for this document
**Pattern extraction date:** 2027-01-02
