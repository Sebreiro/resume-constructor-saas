---
phase: 04-library-core
plan: 05
subsystem: domain
tags: [dotnet, domain, library, versions, ordering, validation, port]

requires:
  - phase: 04-library-core
    provides: the text, link, e-mail and date rules of plan 01
provides:
  - IOwnedEntity, the interface by which a stored row names its owner
  - LibraryItem with Contact, Job, Role and Bullet, and the Profile
  - The checks ProfileValues, ContactValues, JobValues, RoleValues and BulletRules, which answer Checked<T>
  - UserLibrary, the one class that decides every change of a library
  - ILibraryStore, the port that reads and changes a library for a named owner
  - The pinned numbers of LibraryItemKind, ContactType and ChangeAction
affects: [04-09, 04-10, 04-12, 04-13, 04-14, library, resumes, history]

actuals:
  tokens: 35500
  tasks: 3
  commits: 4
plan_head_before: 9e47b3bef6e6aae55ab8b4effbdaa76d3edf31a7
plan_head_after: d9a42ee03e65f81108468d3bf6f966fb81bf965d

tech-stack:
  added: []
  patterns:
    - An item is made and changed only through UserLibrary; its constructors and changing methods are internal
    - A refusal is an outcome that changed nothing, and HasChanged tells a change from a save of the same values
    - A form is read by ValueReader, which collects every broken rule

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Ownership/IOwnedEntity.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LibraryItem.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/UserLibrary.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LibraryList.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ValueReader.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ChangeAction.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/Library/ILibraryStore.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/ItemRuleTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md

key-decisions:
  - "The result of a change holds the library, so a use case reads the roles of a job and the saved profile from it"
  - "An e-mail contact with a control character is InvalidEmail, because the rule of a sign-up lets it through"
  - "A new order gives two different positions to two items that shared one"

patterns-established:
  - "Every rule of a value has a test at its border in ItemRuleTests, and every refusal of a change one in UserLibraryTests"

requirements-completed: [LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A job with its first role is added, edited, moved and deleted; ids stay, versions follow the own fields only, and each refusal changes nothing"
    requirement: LIB-03
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs#UserLibraryTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "The first save of a profile makes it and never writes over one that exists"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs#SaveProfile_WithoutAVersionWhenOneExists_AnswersVersionChanged"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every value of a profile, contact, job, role and bullet is checked, and each broken rule names its field and limit"
    requirement: LIB-01
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Domain/ItemRuleTests.cs#ItemRuleTests"
        status: pass
    human_judgment: false
  - id: D4
    description: "A bullet stands under a role only and a role under a job only"
    requirement: LIB-04
    verification:
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs#AddBullet_UnderAJob_AnswersNotFound"
        status: pass
      - kind: integration
        ref: "ResumeConstructor.Core.IntegrationTests/Domain/UserLibraryTests.cs#AddRole_UnderARole_AnswersNotFound"
        status: pass
    human_judgment: false
  - id: D5
    description: "The port ILibraryStore and the documents of both projects"
    verification:
      - kind: other
        ref: "dotnet build ResumeConstructor.Core.slnx -c Release; dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release"
        status: pass
    human_judgment: false

duration: 15min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 05: The library in the domain Summary

**One class, `UserLibrary`, decides every change of a library of contacts, jobs, roles, bullets and a profile, with an
outcome for each refusal, and the port `ILibraryStore` hands it to a change function for a named owner**

## Performance

- **Duration:** about 15 min
- **Started:** 2027-01-01T10:11:26Z
- **Completed:** 2027-01-01T10:26Z
- **Tasks:** 3
- **Files:** 31 (29 new, 2 changed)

## Accomplishments

- The four kinds of items share one class with the id, owner, kind, parent, position, version, creation time, deletion
  time and the empty language slot. The id, the owner and the parent have no method that changes them.
- Every value has its rule in Domain. A refusal lists every broken field with its rule and its limit.
- `UserLibrary` holds the rules of the changes: versions, orders, the last role of a job, the parents and the bounds.
- `ILibraryStore` has two members, each with the account id first. It names nothing of the database.

## Task Commits

1. **Task 1: a job with its first role** - `98df21e` (feat)
2. **Task 2: the profile, contacts and bullets** - `8e1fdcb` (test), `ff429df` (feat)
3. **Task 3: the port, the action numbers and the documents** - `d9a42ee` (feat)

RED evidence of Task 2: the checks and the new changes held only their shape, so the tests compiled and 61 of 109
failed on their own assertions. The evidence check answered `RED_EVIDENCE_OK` for one target in each of the two test
classes. The entities were complete in that commit, because a stub of their edit methods does not build; no change
reached them.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution | Pass, no warning |
| `UserLibraryTests` after Task 1, the re-run of the tracer | 25 passed |
| `ItemRuleTests`, `UserLibraryTests` | 109 passed |
| ArchitectureTests, whole project, after the last edit | 35 passed |
| Project files and lock files | Unchanged: Domain references no package and no project |

Not run: every other test of the solution. No existing production code changed.

## Decisions Made

- **The result carries the library.** `LibraryChangeResult` has `Outcome`, `HasChanged`, `Item` and `Library`. The
  answer for a job needs its roles, and the change function may have no effect outside the library, so the result is
  the way to them. The saved profile is `result.Library.Profile`; the result has no member of its own for it.
- **`HasChanged`** is how a save of the same values says that nothing changed. The outcome is `Done` all the same.
- **The order of two checks:** an edit or a deletion with a wrong version answers `VersionChanged`, also for the last
  role of a job. An order with an unknown id answers `NotFound`, also when it leaves out an item as well.
- **An unknown contact type** is told together with a missing value; nothing else of that contact is judged.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] One file outside the plan's list: `Library/ValueReader.cs`**
- **Found during:** Task 1
- **Issue:** the four checks read one-line texts and dates in the same way, and no listed file could hold that code
- **Fix:** an internal class that reads the values of one form and collects the broken rules
- **Committed in:** `98df21e`

**2. [Rule 2 - Missing critical] An e-mail contact could hold a control character**
- **Found during:** Task 2
- **Issue:** the rule of a sign-up allows every sign, also U+0000, which the context file forbids in any text
- **Fix:** such an address is `InvalidEmail`; a row of a theory proves it
- **Files modified:** `ContactValues.cs`, `ItemRuleTests.cs`
- **Committed in:** `ff429df`

**3. [Rule 2 - Missing critical] Guards on what a library is made from**
- **Found during:** Task 1
- **Issue:** a row of another account or a deleted row in a loaded library would be treated as an own one, and an id
  could be used twice
- **Fix:** the constructor and the adding of an item throw `ArgumentException`; three tests
- **Files modified:** `UserLibrary.cs`, `LibraryList.cs`, `UserLibraryTests.cs`
- **Committed in:** `98df21e`, `ff429df`

**4. [Rule 2 - Missing critical] Two items with one position could not be put into another order**
- **Found during:** Task 1
- **Issue:** a new item takes the highest position of the list that is left, so an item whose deletion is undone later
  can meet one with its position. Handing out the old positions would leave such a pair as it was
- **Fix:** each position is at least one above the one before; a list without such a pair is ordered as the plan says
- **Files modified:** `LibraryList.cs`, `UserLibraryTests.cs`
- **Committed in:** `98df21e`

---

**Total deviations:** 4 auto-fixed (3 missing critical, 1 blocking). **Impact on plan:** one more file in the same
folder; no change of a choice the plan made.

## Issues Encountered

None.

## Notes for later plans

- **Plan 09, mapping:** `Kind` is a stored property with a private setter, so it can be the discriminator
  (`HasDiscriminator(item => item.Kind)`); it is set in the constructor of each kind. Every kind and the profile have a
  private constructor without parameters. Required texts are empty there until EF Core sets them, and `Role.Start` is
  the year 1900. That EF Core fills these classes is not proved yet.
- **Plan 09, tests:** the constructors of the items and of the profile are internal; the integration tests and DAL
  reach them. `UserLibrary` with its public constructor is the shorter way to make rows.
- **Plan 10:** make both `ItemSeed`s of a new job before the call. The same id twice in an order is answered
  `OrderChanged` by the domain, so the use case refuses it first. An order of an empty list under a parent that exists
  is `Done`.
- **Plan 10:** a null run has to be caught before `BulletRules.Check`.
- **Plan 12:** `AddedItems` holds the new items, a parent before what stands under it. A new profile is not in it:
  compare `library.Profile` with the one that was loaded. A deletion removes the items from the library but only marks
  the objects, so the tracked rows carry `DeletedAt`.
- **Plan 12:** `HasChanged` is false exactly when nothing has to be stored.
- **Outside the file list, not changed:** `src/backend/docs/testing.md` still does not name the test folder `Domain/`
  (noted by plan 01).

## For the owner

The bounds (200 items in a list, 2,000 in a library) and the other defaults of the library are in
`.planning/QUESTIONS.md`. There is nothing new to decide.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plans 09, 10 and 12 can start from these classes and the port. The three requirements stay open in
`REQUIREMENTS.md`: other plans of the phase build their tables, routes and screens.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*

## Self-Check: PASSED
