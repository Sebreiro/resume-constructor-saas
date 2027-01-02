---
phase: 06-resume-selection
plan: 15
subsystem: api
tags: [rate-limit, settings, rename, protection]

requires:
  - phase: 05-library-sections
    provides: The change limit per account, its endpoint filter and its one count for the host
  - phase: 06-resume-selection
    provides: The settings file and `HostSettingsTests` as plan 04 left them
provides:
  - "`ContentChangeLimit`, the filter for every route that changes what the user wrote or chose"
  - "`ContentChangeCount`, its one count for the host, by account"
  - "The setting `RateLimits:ContentChange`, in the code, the settings, the tests, the documents and the browser tests"
affects: [06-18, 06-19]

actuals:
  tokens: 11211
  tasks: 2
  commits: 2
plan_head_before: ac894fc45c4768c12ebd0e7869603fd62025fe97
plan_head_after: 544c47bcee7fad1c2e7511c36daa1646e94e504a

tech-stack:
  added: []
  patterns: []

key-files:
  created: []
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ContentChangeLimit.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/ContentChangeCount.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/Protection/RateLimitOptions.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Protection/ContentChangeLimitTests.cs
    - src/frontend/user-app/playwright.config.ts
    - src/backend/docs/code-architecture.md

key-decisions:
  - "The change limit is called ContentChange: it counts the changes of everything the user wrote or chose, in one count per account"
  - "No code reads the old name of the setting: the check at the start refuses the missing entry and names the new key"

patterns-established:
  - "A group of routes that changes what the user wrote or chose takes ContentChangeLimit once, for the whole group"

requirements-completed: [RES-01]

coverage:
  - id: D1
    description: "The limit works as before under its new name: a change over it answers 429 and stores nothing, accounts count apart, and two routes share one count"
    requirement: "RES-01"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/ContentChangeLimitTests.cs#PutProfile_OverTheLimit_Answers429WithTheCodeAndRetryAfter"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/ContentChangeLimitTests.cs#LimitedRoutes_TwoRoutesOfOneAccount_ShareOneCount"
        status: pass
    human_judgment: false
  - id: D2
    description: "The settings file holds 600 changes in ten minutes for RateLimits:ContentChange in every environment"
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Hosting/HostSettingsTests.cs#CreateBuilder_AnyEnvironment_HoldsTheLimitOfContentChanges"
        status: pass
    human_judgment: false
  - id: D3
    description: "A settings file with the old name makes the host refuse to start with a text that names the new one"
    verification:
      - kind: manual_procedural
        ref: "The built host was started once on a copy of the settings with the old name: it ended with 'The setting RateLimits:ContentChange:PermitLimit must be greater than zero.' and the same for Window"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Protection/ContentChangeLimitTests.cs#CreateClient_ContentChangePermitZero_FailsAndNamesTheSetting"
        status: pass
    human_judgment: false
  - id: D4
    description: "No code, setting or document of the backend and no setting of the browser tests holds the old name"
    verification:
      - kind: other
        ref: "git grep for LibraryChangeLimit, LibraryChangeCount, LibraryChange__ and the word LibraryChange over src/backend and playwright.config.ts: no line"
        status: pass
    human_judgment: false

duration: 5min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 15: The Name of the Change Limit Summary

**The limit of 600 changes in ten minutes per account is now `ContentChangeLimit` with the setting
`RateLimits:ContentChange`, in the code, the settings, the tests, six documents and the browser tests**

## Performance

- **Duration:** 5 min
- **Started:** 2027-01-02T11:01:51Z
- **Completed:** 2027-01-02T11:06:30Z
- **Tasks:** 2
- **Files modified:** 18 (three of them moved)

## Accomplishments

- The filter, its count, the member of the options, the setting and the class of the tests have the new name. No number,
  no window and nothing of what the limit counts changed.
- `playwright.config.ts` sets `RateLimits__ContentChange__PermitLimit` to `100000`. The name was compared with the
  member `RateLimitOptions.ContentChange` and the section name `RateLimits`: they are the same.
- The documents say that the limit counts the changes of everything the user wrote or chose, and that a later route of
  this kind stands in a group with the filter. None says that resumes have routes.

## Task Commits

1. **Task 1: The limit under its new name: setting, filter, tests** - `baf070f9` (refactor)
2. **Task 2: The same name in every document** - `544c47bc` (docs)

## Files Created/Modified

- `API/Protection/ContentChangeLimit.cs`, `ContentChangeCount.cs` - moved with `git mv`; the comments name both kinds
- `API/Protection/RateLimitOptions.cs`, `RateLimitOptionsValidator.cs`, `RateLimitRejection.cs` - the member, its key and
  a reference
- `API/Library/LibraryEndpoints.cs`, `API/ApiRegistration.cs` - the filter of the group and the one count
- `CompositionRoot/appsettings.json` - the entry, still 600 in `00:10:00`
- `IntegrationTests/Protection/ContentChangeLimitTests.cs`, `Hosting/HostSettingsTests.cs`,
  `Infrastructure/ResumeApiFactory.cs` - the names as texts
- `src/frontend/user-app/playwright.config.ts` - the environment variable
- The documents of the API, the host and the integration tests, `code-architecture.md`, `testing.md`, `user-data.md`

## Checks

| Check | Result |
|-------|--------|
| Build of the solution, after each task | 0 warnings, 0 errors |
| `ContentChangeLimitTests`, `HostSettingsTests`, `RateLimitTests` | 56 passed |
| `ArchitectureTests`, after the last edit | 36 passed |
| Type check of the app, `prettier --check playwright.config.ts` | passed |
| `pnpm run duplication` | 0 clones |
| Search for `LibraryChangeLimit`, `LibraryChangeCount`, `LibraryChange__` in the repository without the planning folder | no line |
| Search for the word `LibraryChange` in `src/backend` and `playwright.config.ts` | no line |
| The host on a copy of the settings with the old name | does not start, names both new keys |

The browser tests were not run: another plan owns their ports. Plan 18 runs them with the new variable.

## Decisions Made

- In running text the limit is called "the limit of content changes".
- The sentence about `ChangeLogRouteTests` says that they fail for a changing route of the library, as they do today.

## Deviations from Plan

None - plan executed exactly as written.

## Issues Encountered

- One comment outside the list of the plan still says "the limit of library changes":
  `API/Library/GetLibraryEndpoint.cs:30`. It names no class and no setting, so it was left. A later plan that changes
  the file can write "the limit of content changes".
- `docs/architecture/decisions/0004-error-codes-and-request-protection.md` says "The changes of the library have the one
  such limit". It is true until the resumes have routes, and then needs a word about them.

## For the owner

Nothing. Who has a settings file of their own for development renames the entry once; the host says so.

## Next Phase Readiness

- Plan 19 adds `ContentChangeLimit` to the group of the resumes with its `429` and changes no name. It can extend the
  documents by the resumes and prove that changes of both kinds add up in the one count.

## Self-Check: PASSED

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
