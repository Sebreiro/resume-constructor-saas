---
phase: 05-library-sections
plan: 16
subsystem: frontend-api
tags: [react, react-query, msw, zod, library, component-tests]
status: complete

requires:
  - phase: 05-library-sections
    provides: The sixteen routes of groups, skills, own sections and items with the generated client (plan 15)
  - phase: 05-library-sections
    provides: The nine sections on the page and the shared start of a section test (plan 17)
provides:
  - 36 hooks, one for each new route of the library
  - A mocked library of thirteen kinds from one table, with the refusals and the bounds of the server
  - A filled library with an item of every kind
affects: [05-18, 05-19, 05-20, 05-21, 05-22, library, resume-editor]

# tokens: chars/4 over the diff of the two commits
actuals:
  tokens: 33778
  tasks: 2
  commits: 2
plan_head_before: 740ad8bc5a90851731d7d667c422141787ea6b4a
plan_head_after: a2712d2639aba01ba25e0d221bf237f7da0e0076

tech-stack:
  added: []
  patterns:
    - A kind is one description in the mock, and its four calls are made from it
    - The names of the operations follow from the two names of a kind, so a missing one does not compile

key-files:
  created:
    - src/frontend/user-app/src/api/library-call.ts
    - src/frontend/user-app/src/api/library-flat-calls.ts
    - src/frontend/user-app/src/api/library-grouped-calls.ts
    - src/frontend/user-app/src/api/library-item-calls.test.tsx
    - src/frontend/user-app/src/api/library-mock-fixtures.ts
    - src/frontend/user-app/src/api/library-mock-item-answers.ts
    - src/frontend/user-app/src/api/library-mock-kind.ts
    - src/frontend/user-app/src/api/library-mock-store.ts
    - src/frontend/user-app/src/api/library-mock-values.ts
  modified:
    - src/frontend/user-app/src/api/library-calls.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.test.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/src/features/library/kind-form.test.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The four older kinds stand in the same table of the mock as the nine new ones, so all thirteen refuse alike"
  - "The mock checks the values, the bounds, the parents and the orders, not only the version"
  - "The mock still deletes the only role of a job, because an older test of the mock expects it and had to stay"

patterns-established:
  - "A held call that the library of its arrival accepted stays accepted when the test puts another library in place"

# The plan's requirements, copied. They also need the pages of later plans, so this plan does not tick them.
requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The app has one call for each of the 36 new routes; an add, an edit and a delete read the library again, and a move sends only"
    verification:
      - kind: integration
        ref: "src/api/library-item-calls.test.tsx#$name: adds one at the end, edits it, sends the order and deletes one (nine rows)"
        status: pass
    human_judgment: false
  - id: D2
    description: "An older version of an item of any kind is refused, and the stored item stays"
    verification:
      - kind: integration
        ref: "src/api/library-item-calls.test.tsx#$name: an older version is refused (nine rows), src/api/library-mock-scenarios.test.ts (four older kinds)"
        status: pass
    human_judgment: false
  - id: D3
    description: "The mock keeps the children of an edited parent, deletes them with it, and keeps the bounds and the order lists of the server"
    verification:
      - kind: integration
        ref: "src/api/library-mock-scenarios.test.ts"
        status: pass
    human_judgment: false
  - id: D4
    description: "The filled library holds an item of every kind and passes the schema, and no section of its page says that it is empty"
    verification:
      - kind: integration
        ref: "src/api/library-mock-scenarios.test.ts, src/features/library/library-screen.test.tsx#an empty text leaves when its own list has an item"
        status: pass
    human_judgment: false
  - id: D5
    description: "No test library names a real person, company or address"
    verification: []
    human_judgment: true
    rationale: "A person reads the invented names and the addresses under example.test"

duration: 32min
completed: 2027-01-02
---

# Phase 5 Plan 16: The calls and the mocks of all new routes Summary

**The app has a hook for each of the 36 new routes, and the component tests have a library in memory whose thirteen
kinds come from one table and refuse what the server refuses.**

## Performance

- **Duration:** 32 min
- **Started:** 2027-01-02T04:11:19Z
- **Tasks:** 2
- **Files:** 16 (9 new)

## Task Commits

1. **Task 1: a language from a hook through the mock and back** - `1a8e5ca` (feat)
2. **Task 2: the other eight kinds and the filled library** - `a2712d2` (feat)

## What plans 18, 19 and 20 find in `@/api`

None of them has to change the api module.

| Kind | Hooks | Argument of add / edit / delete / order | Answer type |
|------|-------|------------------------------------------|-------------|
| Summary | `useAddSummary`, `useEditSummary`, `useDeleteSummary`, `useOrderSummaries` | `{ data }` / `{ summaryId, data }` / `{ summaryId, params }` / `{ data }` | `SummaryResponseDto` |
| Education | `useAddEducation`, `useEditEducation`, `useDeleteEducation`, `useOrderEducation` | the same with `educationId` | `EducationResponseDto` |
| Language | `useAddSpokenLanguage`, `useEditSpokenLanguage`, `useDeleteSpokenLanguage`, `useOrderSpokenLanguages` | the same with `spokenLanguageId` | `SpokenLanguageResponseDto` |
| Project | `useAddProject`, `useEditProject`, `useDeleteProject`, `useOrderProjects` | the same with `projectId` | `ProjectResponseDto` |
| Certification | `useAddCertification`, `useEditCertification`, `useDeleteCertification`, `useOrderCertifications` | the same with `certificationId` | `CertificationResponseDto` |
| Skill group | `useAddSkillGroup`, `useEditSkillGroup`, `useDeleteSkillGroup`, `useOrderSkillGroups` | the same with `skillGroupId` | `SkillGroupResponseDto` |
| Skill | `useAddSkill`, `useEditSkill`, `useDeleteSkill`, `useOrderSkills` | `{ skillGroupId, data }` / `{ skillId, data }` / `{ skillId, params }` / `{ skillGroupId, data }` | `SkillResponseDto` |
| Own section | `useAddCustomSection`, `useEditCustomSection`, `useDeleteCustomSection`, `useOrderCustomSections` | as a summary, with `customSectionId` | `CustomSectionResponseDto` |
| Item of an own section | `useAddCustomItem`, `useEditCustomItem`, `useDeleteCustomItem`, `useOrderCustomItems` | `{ customSectionId, data }` / `{ customItemId, data }` / `{ customItemId, params }` / `{ customSectionId, data }` | `CustomItemResponseDto` |

- The `data` of an add under no parent holds `libraryId`. The `data` of an edit holds `version`, `params` is
  `{ version }`, and the `data` of an order is `{ ids }`.
- `LanguageLevel` is exported as the schema and as the type; `LanguageLevel.options` lists the seven levels.
- The names of the operations for `calls` and for `sentLibraryRequests` are the names of the hooks without `use`:
  `addSummary`, `orderSkills`. All 53 calls of the thirteen kinds and the profile are mocked.

### The items of `mockFilledLibrary`

The ids begin with `01980000-0000-7000-8000-0000000000`.

| List | Item | Id ends with |
|------|------|--------------|
| `summaries` | label "For platform teams", text "Keeps large systems **calm**" | `51` |
| `summaries` | no label, text "Explains hard things in plain words" | `52` |
| `education` | "Diploma in Measuring", "Example Academy", Porto, 2012-09 to 2016, "Wrote about slow clocks" | `61` |
| `skillGroups` | "Workshop tools" with "Soldering" and "Woodcarving" | `a1`, `b1`, `b2` |
| `spokenLanguages` | "Portuguese", B2 | `71` |
| `projects` | "Garden planner", `https://garden.example.test/plan`, from 2020, "Tells when to sow" | `81` |
| `certifications` | "Certificate of Care", "Example Board", 2022-05 to 2025-05, `https://board.example.test/check` | `91` |
| `customSections` | "Community work" with "Repair evening", "Example Hall", 2018-04 to 2019, "Mended forty lamps" | `c1`, `d1` |

The contacts, the job, the role and the bullet are the ones of before.

## What the mock does like the server

| Rule | Answer |
|------|--------|
| A required value is missing, a value is too long, a date is no date, an end lies before its start, a level is missing | 400 `ValidationFailed` with the field, the code and the limit, in the order of the server |
| Lengths: 200 for a line, 300 for a description, 50 for a phone number, 1,000 for an address, 2,000 and 4,000 for a text, 80 parts | as above, `TooLong` with the limit |
| The parent or the item is gone, or an add names another library | 404 `NotFound` |
| An older version | 409 `ItemChanged` |
| An order with an id that is not in the list / one that leaves an id out / an empty one or one with an id twice | 404 `NotFound` / 409 `OrderChanged` / 400 `Invalid` at `ids` |
| The 201st item of a list, the 2,001st of a library of all kinds together | 409 `ListFull`, `LibraryFull` |
| An edit that changes nothing | the stored item with its old version |
| Blanks in a line | cleaned as on the server |

### Rules of the server the mock leaves out

- The form of an e-mail address and of a web address, and the signs a text may not hold.
- The server joins parts of a text with the same marks and cleans their blanks. The mock stores the parts as they are
  sent, and counts them as they are sent.
- The only role of a job can be deleted in the mock. A test names `LastRole` itself.
- A body the schema of the contract refuses, such as a level that is no level, answers 500 and not 400.
- The limit of requests, the size of a body and the header check.

## What was seen failing first

| Test | State | Result |
|------|-------|--------|
| `library-item-calls.test.tsx`, language | Hooks without the handlers of the mock | both cases failed |
| The same, the other eight kinds | Hooks without the handlers of the mock | 16 failed |
| `library-screen.test.tsx`, "an empty text leaves …" | The filled library had its items, the test its old expectation | failed |
| The row of the skills | Fault on purpose: the skills taken out of what finds the items of a kind | both its cases and two cases of the mock failed |
| The case "an older version is refused" of all nine, and the four older kinds | Fault on purpose: no comparison of versions | 13 failed |

Every fault was taken back. The cases of the further refusals in `library-mock-scenarios.test.ts` were written after the
code they test. The red runs were read by hand; no record was written for the evidence tool.

## Checks, after the last edit

| Check | Result |
|-------|--------|
| Whole component suite, port 63427, 4 workers | 3080 passed in 125 files |
| Type check, lint of the whole app, format | pass |
| Duplication | 0 clones |
| Suppressions, file names, translations, no backend calls, rule matrix | pass |
| Production build | holds no item and no id of the mocked library |
| By hand: the seven sections drew every item of the filled library with its buttons for one run | 1270 tests of the library and the shell passed; the files were put back |

## Deviations from Plan

**1. Two more files, `library-mock-kind.ts` and `library-mock-values.ts`.** The way from one description to four calls
and the reader of the values would have taken `library-mock-item-answers.ts` over its 500 lines.

**2. There is no `rowsNow` any more.** The list was a second place to keep. Each kind finds its items through the same
function that changes them, so a kind cannot be missing in the comparison of versions. The fault for the acceptance
criterion was made in that function.

**3. The older four kinds moved into the table too.** The plan asks for it only for the new ones. Two mechanisms would
have refused differently.

**4. The mock refuses more than the plan asked,** as the dispatch of this plan wanted: the table above.

**5. One line in `kind-form.test.tsx`, which is outside the plan's list.** The test saved a contact without a value, which
the mock accepted and the server never does. It types an address now.

**6. The test of the filled library reads the lists from the parsed answer and does not name them.** The plan wanted a
missing list not to compile. Now a list that comes into the contract is in the test by itself, and fails while it is
empty. The three inner lists are named.

**7. `readPageLibrary` and `LibraryChange` moved to `library-call.ts`.** `index.ts` exports them as before.

**8. [Rule 1] An object of the mocked library stood in the production build before this plan,** kept by a spread. The
fixtures have none now, and the build is free of them.

**Files outside the plan's list:** `library-mock-kind.ts`, `library-mock-values.ts`, `kind-form.test.tsx`.

## Issues Encountered

- A first version judged a held call only by the library at its release. Two older tests put another library in place
  while a call is held, as another tab does after the change was stored. A call its own library accepted at its arrival
  stays accepted now, and it changes nothing of the library of the test.

## For the plans that follow

- **Plans 18, 19, 20:** the mock refuses a save with a missing or too long value, so a test fills the required fields
  before it saves. Two dates and a text that are left out come back as `null`. To see a refusal in a form, name it in
  `calls`. A test that deletes or edits an item has to have it in its library, or it gets `NotFound`.
- **Plan 21:** a library of 2,000 items is full, so an add in it answers `LibraryFull`.
- **Plan 22:** the README of the app describes the calls and the mock already, also in "Adding a kind of library item".

## Known Stubs

None.

## For the owner

Nothing.

## Self-Check: PASSED

The nine new files exist, the commits `1a8e5ca` and `a2712d2` are on this branch, all 36 hooks and the nine answer types
are exported by `index.ts`, and no started program is left.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
