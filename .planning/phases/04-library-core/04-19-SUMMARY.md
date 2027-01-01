---
phase: 04-library-core
plan: 19
subsystem: ui
tags: [react, tanstack-query, library, jobs, roles, bullets, formatted-text, accessibility, component-tests, e2e]

requires:
  - phase: 04-library-core
    provides: useItemSave, ItemForm and itemFormCases (04-17, 04-24), ItemActions, useItemOrder, MoveProblem and DeleteQuestion (04-18), FormattedTextField and FormattedText (04-07), the role and bullet routes (04-16)
provides:
  - jobs with their roles and bullets on the library page, added, edited, moved and deleted in place
  - the twelve calls of jobs, roles and bullets in the api module, and the same operations in the library mock
  - ItemView, HeadedItem, ItemHeading and AddItem, the frame of any kind of item and of its list
  - toTextRuns and toRunRequests, the runs of a bullet between the contract and the formatted text module
  - renderLibraryScreen, formCases, testJob, testRole and testBullet for the component tests of the next kinds
affects: [04-20, phase-5]

actuals:
  tokens: 46571
  tasks: 3
  commits: 6
plan_head_before: 965ae3c3f7eedccbbcb58e848d08e566f8a915ed
plan_head_after: fd3bd95f0de84fbec25778d35226fab120156bb8

tech-stack:
  added: []
  patterns:
    - "An item is an ItemView with its text, its form and its question; an item with a list of its own is a HeadedItem"
    - "Every list ends with AddItem, which is the add button or the form of the new item"
    - "The form of an item that belongs to another one gets the id of its parent in the name of the form"
    - "What only an open form or question needs is mounted with it, so a long list stays cheap"

key-files:
  created:
    - src/frontend/user-app/src/features/library/work-part.tsx
    - src/frontend/user-app/src/features/library/work-part.module.css
    - src/frontend/user-app/src/features/library/job-card.tsx
    - src/frontend/user-app/src/features/library/job-form.tsx
    - src/frontend/user-app/src/features/library/role-item.tsx
    - src/frontend/user-app/src/features/library/role-form.tsx
    - src/frontend/user-app/src/features/library/bullets-list.tsx
    - src/frontend/user-app/src/features/library/bullets-list.module.css
    - src/frontend/user-app/src/features/library/bullet-item.tsx
    - src/frontend/user-app/src/features/library/bullet-form.tsx
    - src/frontend/user-app/src/features/library/library-runs.ts
    - src/frontend/user-app/src/features/library/item-view.tsx
    - src/frontend/user-app/src/features/library/headed-item.tsx
    - src/frontend/user-app/src/features/library/item-heading.tsx
    - src/frontend/user-app/src/features/library/add-item.tsx
    - src/frontend/user-app/e2e/library-jobs.spec.ts
  modified:
    - src/frontend/user-app/src/api/library-calls.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.ts
    - src/frontend/user-app/src/features/library/item-form.tsx
    - src/frontend/user-app/src/features/library/item-values.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/library-test-page.tsx
    - src/frontend/user-app/src/shared/formatted-text/bare-editor.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A new job and a stored job have two forms, because only the new one holds a role"
  - "The name of a job or a role is its heading and names its buttons; a bullet is named by its number in a hidden text"
  - "The editor starts with its cursor at the end of the text, for every form that uses the field"
  - "ItemForm has one wide size of 560 px for a field with a paragraph"

patterns-established:
  - "A kind writes its text, its form, its question and its calls; the frame, the add button and the heading are shared"

requirements-completed: [LIB-03, LIB-04]

coverage:
  - id: D1
    description: "A user adds jobs with their first role, edits, moves and deletes them, and reads the same after a reload"
    requirement: LIB-03
    verification:
      - kind: e2e
        ref: "e2e/library-jobs.spec.ts#a user adds two jobs with the keyboard, moves one, and reads them after a reload"
        status: pass
      - kind: e2e
        ref: "e2e/library-jobs.spec.ts#a user deletes a job with its role with the keyboard, and it stays away after a reload"
        status: pass
      - kind: unit
        ref: "src/features/library/work-part.test.tsx"
        status: pass
      - kind: unit
        ref: "src/features/library/job-card.test.tsx"
        status: pass
    human_judgment: false
  - id: D2
    description: "A user adds, edits, moves and deletes the roles of a job, and the only role cannot be deleted"
    requirement: LIB-03
    verification:
      - kind: e2e
        ref: "e2e/library-jobs.spec.ts#a user keeps the roles of a job with the keyboard, and reads them after a reload"
        status: pass
      - kind: unit
        ref: "src/features/library/role-item.test.tsx"
        status: pass
      - kind: unit
        ref: "src/features/library/role-form.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "A user writes bullets with bold words and links, and reads the same text, bold word and link after a reload"
    requirement: LIB-04
    verification:
      - kind: e2e
        ref: "e2e/library-jobs.spec.ts#a user writes a bullet with a bold word and a link with the keyboard, and reads it after a reload"
        status: pass
      - kind: e2e
        ref: "e2e/library-jobs.spec.ts#a user moves a bullet twice with the keyboard and deletes one, and reads the rest after a reload"
        status: pass
      - kind: unit
        ref: "src/features/library/bullet-form.test.tsx"
        status: pass
      - kind: unit
        ref: "src/features/library/bullets-list.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A stored link with a scheme that is not allowed is plain text in the list, in the editor and beside a conflict"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/features/library/bullets-list.test.tsx#shows bold words bold and a safe link as a link, and a stored wrong scheme as plain text"
        status: pass
      - kind: unit
        ref: "src/features/library/bullet-form.test.tsx#shows the two texts of a conflict with their bold words and links"
        status: pass
      - kind: unit
        ref: "src/features/library/bullet-form.test.tsx#opens a stored address with a wrong scheme as plain text, and does not send it again"
        status: pass
    human_judgment: false

duration: 76min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 19: Jobs, roles and bullets Summary

**The work experience of the library: jobs with their roles and bullets, with bold words and links, built from one
frame that every later kind of item can use**

## Performance

- **Started:** about 2027-01-01T17:53Z
- **Tasks:** 3
- **Files:** 50

## What was built

- **Jobs.** One card for each job, a group named by the company. "Add a job" saves the job with its first role in one
  step; an error of the role stands on its field under "First role". The question before a delete counts the roles and
  the bullets with the plural forms of both languages.
- **Roles.** A role is a group named by its title, with its dates and its location. The only role of a job has no
  "Delete" and no move buttons. When another tab deleted the others, the open question says so and the red button waits;
  this is proved on the real page.
- **Bullets.** A list with bold words and links, and a form with the field of plan 7. "Save" sets a typed link address
  first, proved with the real editor. A stored address with a wrong scheme is plain text in the list, in the editor and
  in the block of a conflict.
- **The frame of a kind.** `ItemView`, `HeadedItem`, `ItemHeading` and `AddItem` hold what contacts, jobs, roles and
  bullets had in common. The contacts use them too.

## Task commits

1. **Task 1: a job with its first role (tracer)** - `dcdad3e` (feat), then `07d6731` (refactor, what the duplication
   check found)
2. **Task 2: the roles of a job** - `75d1104` (test), `a751a5a` (feat)
3. **Task 3: bullets with bold words and links** - `baecb68` (test), `fd3bd95` (feat)

### RED and GREEN

| Task | Failed first | Evidence |
|------|--------------|----------|
| 1 | all 42 tests of the two new files, before the page had the part | seen in the run, no record: the task is the tracer and not a TDD task |
| 2 | 30 of 56 tests in the three files | `RED_EVIDENCE_OK` for "has no Delete and no move buttons while it is the only one" |
| 3 | 50 of 74 tests in the four files | `RED_EVIDENCE_OK` for "the bullets stay under the form of their role" |

The run files of the tests were written with a short time limit, so a missing button failed after 4 to 6 seconds.

**Never seen failing first:**

- the three new tests of `library-calls.test.tsx`, which were written after the calls;
- the eight cases of "shows each form of the dates" in `role-item.test.tsx`, because Task 1 already drew the dates;
- "shows 200 bullets on the page, in their order and with no paging", added after the list was there;
- the five browser tests of `library-jobs.spec.ts`, which ran first against finished code.

## Checks

Run in `src/frontend/user-app`, after the last change of the code:

| Check | Result |
|-------|--------|
| `vitest run --project component`, the whole suite once | 2,584 passed in 110 files, no `http proxy error` line |
| `typecheck`, `duplication` | passed, no clone |
| `check:translations`, `check:matrix`, `check:suppressions`, `check:file-names` | passed |
| ESLint over the whole app with `--max-warnings 0` | passed |
| `format:check` over the whole app | passed |
| `playwright test --project=chromium --project=webkit e2e/library-jobs.spec.ts` | 10 passed; only tests and documents changed after it |

### How long a job with 200 bullets takes

Measured three times in the component tests: Chromium without a window, the development build of React, one role with
200 bullets of about 70 characters. No limit was set.

| What | Time |
|------|------|
| From the library in the cache to the next frame with all 200 bullets | 146, 124 and 102 ms |
| One key press in the open form of bullet 100, to the next frame | 17 ms in the middle, 18 ms at most: one frame |
| "Cancel", which draws the whole page again | 182, 111 and 141 ms |

A key press draws only the form. Opening, closing and moving draw the page with all its items.

## How a further kind of item is added

The server side and its contract come first. Then, in `src/frontend/user-app`:

1. **Client.** Generate it again. `src/api/generated/` gets the DTOs and the four operations.
2. **Calls.** `src/api/library-calls.ts`: three hooks with `libraryCall` (add, edit, delete), one with `sentCall` (order)
   and the type of the stored item. Export them in `src/api/index.ts`.
3. **Mock.** `src/api/library-mock-scenarios.ts`: four names in `LibraryOperationName`, four lines in
   `defaultCallAnswers`, four functions in `acceptedCalls`, and four handlers, the one of the order before the one of the
   item. Add the list to `mockEmptyLibrary` and `mockFilledLibrary`.
4. **The name of the kind.** `use-library-focus.ts`: one member of `LibraryItemKind`.
5. **Where it stands.** `library-rows.ts`: its rows with the headings around them, and its parent in `parentKinds` when it
   belongs to another item. Without this its form and its question close by themselves.
6. **Texts.** `library.json` in both languages: the heading, the empty text, the add button, the two form titles, the
   question and its red button, the labels, the errors.
7. **Values.** `item-values.ts`: the list of fields, the values of the form, the function from a stored item and the one
   to a request.
8. **Checks.** `library-limits.ts`, `library-field-checks.ts`, and the texts of the errors in `library-texts.ts`.
9. **Fields.** `<kind>-fields.tsx`: the group of inputs. `LocationField` and the date fields of `role-fields.tsx` are there
   already; the date fields have to be exported for a second user.
10. **Form.** `<kind>-form.tsx`: the refs, `useItemSave` and `ItemForm`, with `isWide` for a paragraph. An item of another
    item takes `OwnedItemProps`.
11. **Item.** `<kind>-item.tsx`: `ItemView`, or `HeadedItem` when a list stands under it, with its text, its form and a
    `DeleteQuestion`.
12. **List.** `<kind>s-part.tsx`: `useItemOrder`, the items, and `AddItem` last. A list inside a card gives `AddItem` the
    `ownerNameId`.
13. **Page.** `library-screen.tsx`: one `LibraryPart` with its heading and its empty text.
14. **Component tests.** `formCases` once for the edit and once for the add, and the cases that only this kind has.
    `library-test-page.tsx` gets a function that makes a stored item.
15. **Browser.** One step in `e2e/library.ts`, one spec that adds, edits, moves, deletes and reloads.
16. **Document.** `docs/README.md`: the part of the page and the spec.

A kind with bullets needs more than these steps: `BulletsList` takes a role, and its calls name a role.

### What is written once per kind although it is the same each time

- the four hooks with their comments, where only the name of the operation differs;
- the four functions of the mock: append, replace, remove and sort in a list. The helpers `replacedBy`, `without` and
  `inOrderOf` are shared, the functions around them are not;
- one `useRef` for each field and the object that joins them to the names of the fields;
- the call of `useItemSave`: `find` by id, `savedPlace`, and `save` that chooses between add and edit;
- the props of `DeleteQuestion`: the part, the version and the `remove` that passes the version on;
- the call of `useItemOrder`: `send` with the ids, and the announcement with name, place and number;
- the rows in `library-rows.ts`.

With nine more kinds the mock and the hooks are the best places for one function that takes the operation or the list.

## Decisions made

- **Two forms for a job.** The form of a new job holds a role and the form of a stored one does not, so they share their
  fields and not their values.
- **The cursor of the editor starts at the end of its text** in the shared field, not in the form, because focus by the
  error lines and by the save goes through the same element.
- **An end that is not shown does not count as a change.** What was typed in the end fields stays while "I work here now"
  is ticked, and it neither holds the form nor sends a request.
- **The hooks of a deletion and of a save live in the open question and the open form** of a bullet, not in each of its
  200 items.

## Deviations from plan

### Fixed on the way

**1. [Rule 1 - Bug] The editor started with its cursor in front of the text**
- **Found in:** Task 3. The design contract asks for the end of the text.
- **Fix:** `bare-editor.tsx` sets the cursor to the end when the editor is made. A new test of the field failed first.
- **An existing test was changed for it:** "tells on the Bold button whether the words are bold" expected a start in plain
  text. Its text now begins with the bold words and the two places it selects are swapped; what it expects is the same.
- **Commit:** `fd3bd95`

**2. [Rule 1 - Bug] A test of the contacts waited 1,000 ms for something that takes 900 ms**
- **Found in:** Task 3. "a move shows nothing when the read after a good move fails" failed in one full run. The transport
  repeats a failed read after 300 and after 600 ms.
- **Fix:** that one wait has 5 seconds. The assertion is the same.
- **Commit:** `fd3bd95`

### Other than the plan says

- **More shared parts than the plan names.** `item-view.tsx`, `headed-item.tsx`, `item-heading.tsx` (with its CSS) and
  `add-item.tsx` are new, because the duplication check found the same frame in contacts, jobs, roles and bullets.
  `ItemForm` got `isWide`, `use-item-save.ts` and `use-item-order.ts` got types for props, and `use-library-focus.ts`
  got `isSamePlace`. The contacts use the new parts.
- **All twelve calls and mock operations came with Task 1** and not one kind per task.
- **`use-item-delete.ts` needed no change.** The case of the only role is proved on the real page in `role-item.test.tsx`.
- **Tests of earlier plans look only at their own part of the page now** (`contacts-part`, `delete-question`,
  `item-actions`, `library-screen`, `library-load`). They counted every heading or list item of a page that showed no job
  then. What they expect did not change.
- **Three test names are shorter than in the plan**, because a line has at most 120 characters.

## Known limits

- While the form of a job is open its company is no heading, so "Add a role" under it is named without the company. The
  same holds for "Add a bullet" under the open form of a role.
- The disc of a bullet stays beside the title of its open form.
- Firefox does not start on this machine, so the browser tests ran on Chromium and WebKit. CI has to prove Firefox.
- The component tests ran on Chromium only.
- One run of the browser tests failed once on WebKit in the step that signs in: the page still said "Sending…" when the
  30 seconds of the test were over. It was before any code of the library. Three repeats and every later run passed. The
  cause was not found.
- While tests of the page were failing, one component run did not end and wrote `http proxy error` lines for the session
  until it was stopped. No run with passing tests did so. The cause was not looked for.

## For the owner

Nothing to do.

## Self-Check: PASSED

Every file of `key-files` exists and every commit named above is in the branch.
